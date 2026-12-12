using Easy_Learn.UI.Contracts;
using Easy_Learn.UI.Hubs;
using Easy_Learn.UI.Services;
using Easy_Learn.UI.Services.Auth;
using Easy_Learn.UI.Services.ErrorReporting;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Serilog;
using System.Reflection;

var builder = WebApplication.CreateBuilder(args);

// Development runs over plain http://localhost, where a Secure-only cookie is
// never sent back and login would appear broken. Production stays Always.
var cookieSecurePolicy = builder.Environment.IsDevelopment()
    ? CookieSecurePolicy.SameAsRequest
    : CookieSecurePolicy.Always;

// === Serilog: technical logging (console + daily file) - configured in the Serilog section of appsettings.json ===
builder.Host.UseSerilog((context, configuration) =>
    configuration.ReadFrom.Configuration(context.Configuration));

// Add services to the container.
builder.Services.Configure<CookiePolicyOptions>(options =>
{
    // SameSite=None is only needed for cross-site embeds; the UI is same-origin.
    options.MinimumSameSitePolicy = SameSiteMode.Lax;
});

// The API access token lives server-side in the session, never in the auth ticket.
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromHours(8);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = cookieSecurePolicy;
});

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
                .AddCookie(option =>
                {
                    option.LoginPath = "/Authentication/Login";
                    option.LogoutPath = "/Authentication/Logout";
                    // Short-lived, sliding ticket; the API token has its own lifetime.
                    option.ExpireTimeSpan = TimeSpan.FromHours(8);
                    option.SlidingExpiration = true;
                    option.Cookie.HttpOnly = true;
                    option.Cookie.SameSite = SameSiteMode.Lax;
                    option.Cookie.SecurePolicy = cookieSecurePolicy;
                });

var ad = new Uri(builder.Configuration.GetSection("BaseAddress").Value);
builder.Services.AddSignalR();

// DelegatingHandlers are transient: one instance per outgoing request, created
// from the request scope, so it can safely depend on the scoped ITokenStore.
builder.Services.AddTransient<BearerTokenHandler>();
builder.Services.AddHttpClient<IClient, Client>(
    c =>
    {
        c.BaseAddress = ad;
        // Without this setting HttpClient waits up to 100 seconds and the user feels like "nothing comes back"
        c.Timeout = TimeSpan.FromSeconds(30);
    })
    .AddHttpMessageHandler<BearerTokenHandler>();

// Refresh runs on its own client: it must not go through the bearer handler that is
// asking for the refresh. The API endpoint is anonymous and takes the refresh token.
// The refresher is a singleton so every parallel call (even across requests of one
// session) shares a single in-flight refresh (see SingleFlightAuthTokenRefresher):
// rotating twice would make the API treat the second call as reuse and revoke the family.
builder.Services.AddHttpClient(Easy_Learn.UI.Services.Auth.ApiAuthTokenRefresher.HttpClientName, c =>
{
    c.BaseAddress = ad;
    c.Timeout = TimeSpan.FromSeconds(30);
});
builder.Services.AddSingleton<Easy_Learn.UI.Services.Auth.ApiAuthTokenRefresher>();
builder.Services.AddSingleton<Easy_Learn.UI.Services.Auth.IAuthTokenRefresher>(sp =>
    new Easy_Learn.UI.Services.Auth.SingleFlightAuthTokenRefresher(
        sp.GetRequiredService<Easy_Learn.UI.Services.Auth.ApiAuthTokenRefresher>()));

builder.Services.AddSingleton<Easy_Learn.UI.Services.FileUpload.FileUploadService>();
builder.Services.AddSingleton<ILocalStorageService, LocalStorageService>();
builder.Services.AddSingleton<IMessageSender, MessageSender>();
builder.Services.AddSingleton<IEmailSender, SmtpEmailSender>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<Easy_Learn.UI.Services.ITokenStore, Easy_Learn.UI.Services.SessionTokenStore>();
// Error reports leave the request path through a bounded queue and a background
// worker. The audit endpoint is anonymous, so this named client has no bearer
// handler; the short timeout keeps shutdown drain fast.
builder.Services.AddHttpClient(UiErrorReportWorker.ClientName, c =>
{
    c.BaseAddress = ad;
    c.Timeout = TimeSpan.FromSeconds(5);
});
builder.Services.AddSingleton<UiErrorReportQueue>();
builder.Services.AddHostedService<UiErrorReportWorker>();
builder.Services.AddSingleton<Easy_Learn.UI.Services.IUiErrorReporter, Easy_Learn.UI.Services.UiErrorReporter>();
builder.Services.AddScoped<Easy_Learn.UI.Services.INotificationBadgeService, Easy_Learn.UI.Services.NotificationBadgeService>();
builder.Services.AddScoped<Easy_Learn.UI.Services.IAuditApiClient, Easy_Learn.UI.Services.AuditApiClient>();


builder.Services.AddAutoMapper(cfg => { }, Assembly.GetExecutingAssembly());

builder.Services.AddControllersWithViews();

// Policy names mirror the API's policies; the UI is a separate BFF and cannot
// reference Easy_Learn.Application (architecture constraint).
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(PolicyNames.AdminOnly, policy => policy
        .RequireAuthenticatedUser()
        .RequireRole("Admin"));
    options.AddPolicy(PolicyNames.TeacherOnly, policy => policy
        .RequireAuthenticatedUser()
        .RequireRole("Teacher"));
    options.AddPolicy(PolicyNames.TeacherOrAdmin, policy => policy
        .RequireAuthenticatedUser()
        .RequireRole("Teacher", "Admin"));
    options.AddPolicy(PolicyNames.AuthenticatedUser, policy => policy
        .RequireAuthenticatedUser());
    options.AddPolicy(PolicyNames.CommentModerator, policy => policy
        .RequireAuthenticatedUser()
        .RequireRole("Admin", "Teacher"));
});



var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

// Starter CSP: the allowlist mirrors the CDN hosts the Razor views actually load
// (cdn.jsdelivr.net: Bootstrap/sweetalert2, cdnjs.cloudflare.com: Vazir font and
// Font Awesome, cdn.ckeditor.com: CKEditor 5). connect-src allows the SignalR
// hubs (same-origin negotiate plus WebSockets). 'unsafe-inline' is still needed
// because views embed inline <script>/<style> blocks, style attributes and inline
// event handlers; TODO: move them to files or nonces and drop it. 'unsafe-eval'
// is deliberately absent: CKEditor 5's classic build does not require it, and the
// SignalR client's new Function("return this") sits in a try/catch with a window
// fallback.
const string UiContentSecurityPolicy =
    "default-src 'self'; " +
    "script-src 'self' 'unsafe-inline' https://cdn.jsdelivr.net https://cdnjs.cloudflare.com https://cdn.ckeditor.com; " +
    "style-src 'self' 'unsafe-inline' https://cdn.jsdelivr.net https://cdnjs.cloudflare.com https://cdn.ckeditor.com; " +
    "img-src 'self' data:; " +
    "font-src 'self' data: https://cdnjs.cloudflare.com https://cdn.jsdelivr.net; " +
    "connect-src 'self' ws: wss:; " +
    "media-src 'self'; " +
    "object-src 'none'; " +
    "base-uri 'self'; " +
    "form-action 'self'; " +
    "frame-ancestors 'none'";

app.Use(async (context, next) =>
{
    // OnStarting so the headers also survive the production exception handler,
    // which clears the response before rendering the error page.
    context.Response.OnStarting(() =>
    {
        var headers = context.Response.Headers;
        headers["X-Content-Type-Options"] = "nosniff";
        headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
        headers["X-Frame-Options"] = "DENY";
        headers["Content-Security-Policy"] = UiContentSecurityPolicy;
        return Task.CompletedTask;
    });

    await next();
});

app.UseCookiePolicy();
app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseSerilogRequestLogging(); // لاگ هر درخواست HTTP با مدت‌زمان پاسخ

// Report every unhandled exception to the API (AuditLog), then redirect to the error page
app.UseMiddleware<Easy_Learn.UI.Middleware.UiErrorReportingMiddleware>();

app.UseRouting();

app.UseSession();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

// Dynamic sitemap.xml
app.MapGet("/sitemap.xml", async (HttpContext context) =>
{
    context.Response.ContentType = "application/xml";
    var host = $"{context.Request.Scheme}://{context.Request.Host}";
    var sb = new System.Text.StringBuilder();
    sb.AppendLine("<?xml version=\"1.0\" encoding=\"UTF-8\"?>");
    sb.AppendLine("<urlset xmlns=\"http://www.sitemaps.org/schemas/sitemap/0.9\">");
    sb.AppendLine($"  <url><loc>{host}/</loc><changefreq>daily</changefreq><priority>1.0</priority></url>");
    sb.AppendLine($"  <url><loc>{host}/Course</loc><changefreq>daily</changefreq><priority>0.9</priority></url>");
    sb.AppendLine($"  <url><loc>{host}/Home/RequestTeacher</loc><changefreq>monthly</changefreq><priority>0.6</priority></url>");
    sb.AppendLine($"  <url><loc>{host}/Authentication/Login</loc><changefreq>monthly</changefreq><priority>0.3</priority></url>");
    sb.AppendLine($"  <url><loc>{host}/Authentication/Register</loc><changefreq>monthly</changefreq><priority>0.3</priority></url>");
    sb.AppendLine("</urlset>");
    await context.Response.WriteAsync(sb.ToString());
});

app.MapHub<CommentHub>("/commentHub");
app.MapHub<AnswersHub>("/answersHub");
app.MapHub<CartHub>("/cartHub");



app.Run();

// Exposed so WebApplicationFactory<Program> in the test project can boot the UI host.
public partial class Program { }
