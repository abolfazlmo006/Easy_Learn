using Easy_Learn.Application.Contracts.Queries;
using Easy_Learn.Application.Mapping_Profile;
using Easy_Learn.Application.Services;
using Easy_Learn.Infrastructure.Persistence;
using Easy_Learn.Infrastructure.Services;
using Easy_Learn.Infrastructure.Services.Auditing;
using Easy_learn.WebApi;
using Easy_learn.WebApi.Filters;
using Easy_learn.WebApi.Middleware;
using Easy_learn.WebApi.RateLimiting;
using Easy_learn.WebApi.Services;
using Easy_Learn.Infrastructure.Repositories.Queries;
using FluentValidation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using PersianTranslation;
using System.Text;

using Serilog;

var builder = WebApplication.CreateBuilder(args);

// === Serilog: technical logging (console + daily file) - configured in the Serilog section of appsettings.json ===
builder.Host.UseSerilog((context, configuration) =>
    configuration.ReadFrom.Configuration(context.Configuration));

// Add services to the container.

builder.Services.AddControllers(options => options.Filters.Add<ValidationFilter>());

// Global exception handling: the handler writes ProblemDetails and hands the audit
// record to a background queue, so the response never waits on (or fails with) the DB.
builder.Services.AddExceptionHandler<AuditExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddSingleton<IAuditQueue, AuditQueue>();
builder.Services.AddHostedService<AuditQueueWorker>();
builder.Services.AddSingleton(TimeProvider.System);
// Process-wide memory cache for shared reference data (categories, ...). Never used
// for per-user or per-request values.
builder.Services.AddMemoryCache();

// Register all FluentValidation validators from the Application assembly automatically
builder.Services.AddValidatorsFromAssembly(typeof(AutoMapperProfile).Assembly);

builder.Services.AddDbContextPool<Easy_LearnDbContext>(options =>
{
    options.UseSqlServer(
            builder.Configuration.GetConnectionString("DefaultConnection"),
            sql =>
            {
                // Transient SQL Server failures are retried. There are no user-initiated
                // transactions today; any added later must run through the execution strategy.
                sql.EnableRetryOnFailure();
                // Multiple collection Includes execute as separate queries instead of one
                // cartesian-product join (avoids row explosion on nested graphs).
                sql.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery);
            });
});
// AddIdentityCore, not AddIdentity: the API authenticates with JWT bearer tokens, so it
// must not register Identity's cookie schemes (Identity.Application/Identity.External).
// Roles, the EF stores, SignInManager (lockout-aware password checks) and the token
// providers (email confirmation, password reset) are still needed.
builder.Services.AddIdentityCore<UserEntity>(options =>
{
    // Password settings.
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireNonAlphanumeric = true;
    options.Password.RequireUppercase = true;
    options.Password.RequiredLength = 8;
    options.Password.RequiredUniqueChars = 1;

    // Lockout settings: five wrong passwords lock the account for five minutes.
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.AllowedForNewUsers = true;

    // User settings.
    options.User.AllowedUserNameCharacters =
    "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-._@";
    options.User.RequireUniqueEmail = true;

    // A user must confirm the email address before signing in.
    options.SignIn.RequireConfirmedEmail = true;
    options.SignIn.RequireConfirmedAccount = true;
})
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<Easy_LearnDbContext>()
    .AddSignInManager()
    .AddDefaultTokenProviders()
    .AddErrorDescriber<PersianIdentityErrorDescriber>();

// Application-facing seam over Identity: use cases depend on IUserAccountManager,
// Infrastructure owns UserManager and the EF stores.
builder.Services.AddScoped<IUserAccountManager, UserAccountManager>();
builder.Services.AddScoped<ITokenFactory, JwtTokenProvider>();
builder.Services.AddScoped<ITokenService, AuthTokenService>();

// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();

builder.Services.AddAutoMapper(cfg => { }, typeof(AutoMapperProfile).Assembly);

builder.Services.AddScoped<ICourseService, CourseService>();
builder.Services.AddScoped<ITeacherService, TeacherService>();
builder.Services.AddScoped<IVideoService, VideoService>();
builder.Services.AddScoped<ICommentService, CommentService>();
builder.Services.AddScoped<ICommentQueryService, CommentQueryService>();
builder.Services.AddScoped<ICommentCommandService, CommentCommandService>();
builder.Services.AddScoped<ICommentModerationService, CommentModerationService>();
builder.Services.AddScoped<ICommentReactionService, CommentReactionService>();
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IOrderDetailService, OrderDetailService>();
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddSingleton<IMessageSender, MessageSender>();
builder.Services.AddSingleton<IEmailSender, SmtpEmailSender>();
builder.Services.AddScoped<ICategoryService, CategoryService>();
builder.Services.AddScoped<IQuestionCourseService, QuestionCourseService>();
builder.Services.AddScoped<IAnswerQuestionService, AnswerQuestionService>();
builder.Services.AddScoped<IFavoriteService, FavoriteService>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<IAuditService, AuditService>();
builder.Services.AddScoped<IAdminDashboardService, AdminDashboardService>();
builder.Services.AddScoped<IAdminOrderService, AdminOrderService>();
builder.Services.AddScoped<IAdminCourseService, AdminCourseService>();
builder.Services.AddScoped<IAdminQuestionService, AdminQuestionService>();
builder.Services.AddScoped<ITeacherDashboardService, TeacherDashboardService>();
builder.Services.AddScoped<IUserManagementService, UserManagementService>();
builder.Services.AddScoped<IUserQueryService, UserQueryService>();
builder.Services.AddScoped<IUserCommandService, UserCommandService>();
builder.Services.AddScoped<IAdminDashboardQuery, AdminDashboardQuery>();
builder.Services.AddScoped<ITeacherDashboardQuery, TeacherDashboardQuery>();
builder.Services.AddScoped<IUserManagementQuery, UserManagementQuery>();
builder.Services.AddScoped<IDataSeeder, EasyLearnSeeder>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();
builder.Services.AddEasyLearnAuthorization();
// Strict window on the auth endpoints, token bucket for the rest; limits live in RateLimiting:*.
builder.Services.AddEasyLearnRateLimiting(builder.Configuration);


builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        In = ParameterLocation.Header,
        Description = "Please enter 'Bearer [jwt]'",
        Name = "Authorization",
        Type = SecuritySchemeType.ApiKey
    });

    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = []
    });
});

// Read the JWT settings lazily: the test host adds its configuration after this
// code runs, and StartupConfigurationValidator rejects a missing secret at startup.
string SigningKey() => builder.Configuration["JWT:Secret"]
    ?? throw new InvalidOperationException(
        "JWT:Secret is not configured. Set it with " +
        "`dotnet user-secrets set \"JWT:Secret\" \"<value>\" --project Easy_learn.WebApi` in development " +
        "or the JWT__Secret environment variable in production. See README.md.");

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.SaveToken = true;
    // Shared with the tests: issuer, audience, lifetime and signing key are all
    // validated. Configuration is read lazily so the test host's values are seen.
    options.TokenValidationParameters = JwtValidationParameters.Create(builder.Configuration);
});
// CORS: only the UI origins listed in Cors:AllowedOrigins may call the API from a
// browser. Development falls back to the UI's launchSettings URLs; outside
// Development an empty list is a startup error (StartupConfigurationValidator).
var allowedOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>()?
    .Where(origin => !string.IsNullOrWhiteSpace(origin))
    .Select(origin => origin.Trim().TrimEnd('/'))
    .Distinct(StringComparer.OrdinalIgnoreCase)
    .ToArray() ?? [];

if (allowedOrigins.Length == 0 && builder.Environment.IsDevelopment())
{
    allowedOrigins =
    [
        "https://localhost:7224",
        "http://localhost:5126",
    ];
}

builder.Services.AddCors(o =>
{
    o.AddPolicy("CorsPolicy", b =>
    {
        // No origins means no cross-origin access at all: the browser request is
        // rejected because the response carries no Access-Control-Allow-Origin.
        if (allowedOrigins.Length == 0)
        {
            return;
        }

        // The UI authenticates with a Bearer header, not cookies, so credentials
        // are not allowed. Headers/methods are limited to what the UI sends.
        b.WithOrigins(allowedOrigins)
            .WithMethods("GET", "POST", "PUT", "DELETE", "PATCH", "OPTIONS")
            .WithHeaders("Authorization", "Content-Type", "Accept", "X-Requested-With");
    });
});

var app = builder.Build();

// Fail fast when a required secret is missing. Values are supplied by
// user-secrets in development and by the environment in production.
StartupConfigurationValidator.Validate(app.Configuration, app.Environment);

// Seed development data (idempotent) and validate the Production seed configuration.
using (var scope = app.Services.CreateScope())
{
    var seeder = scope.ServiceProvider.GetRequiredService<IDataSeeder>();
    await seeder.SeedAsync(app.Environment.EnvironmentName);
}

// Configure the HTTP request pipeline.
// Order matters: the exception handler must be outermost so it can turn any later
// failure (including one thrown by authentication or an endpoint) into a response.
app.UseExceptionHandler();

// Baseline security headers for every API response. The API only returns JSON,
// so the CSP can be locked down completely. Swagger UI is the one HTML page and
// loads CDN assets plus inline styles, so it is exempted (Development only).
const string ApiContentSecurityPolicy = "default-src 'none'; frame-ancestors 'none'";

app.Use(async (context, next) =>
{
    // OnStarting, not an eager assignment: the exception handler clears the
    // response before writing ProblemDetails, so eagerly set headers would be
    // lost on exactly the error responses a client most needs to see them on.
    context.Response.OnStarting(() =>
    {
        var headers = context.Response.Headers;
        headers["X-Content-Type-Options"] = "nosniff";
        headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
        headers["X-Frame-Options"] = "DENY";

        // The strict CSP blanks out Swagger UI; keep the other headers there too.
        if (!context.Request.Path.StartsWithSegments("/swagger"))
        {
            headers["Content-Security-Policy"] = ApiContentSecurityPolicy;
        }

        return Task.CompletedTask;
    });

    await next();
});

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// HSTS only in production: over HTTPS on a non-localhost Development host it
// would pin the browser for 30 days. (UseHsts already skips localhost.)
if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseCors("CorsPolicy");
app.UseAuthentication();
// After authentication so authenticated callers are partitioned by user id, and
// before authorization so an over-limit request never reaches endpoint code. The
// auth controller's stricter policy is selected from the endpoint metadata here.
app.UseRateLimiter();
app.UseAuthorization();
app.UseSerilogRequestLogging(); // لاگ هر درخواست HTTP با مدت‌زمان پاسخ

// Test-only endpoint: lets integration tests throw from inside the pipeline to verify
// that the exception middleware returns a ProblemDetails response. Never enabled outside tests.
if (app.Configuration.GetValue<bool>("Testing:EnableThrowEndpoint"))
{
    app.MapGet("/__test/throw", () => { throw new InvalidOperationException("Intentional test exception."); });
}

app.MapControllers();

app.Run();

// Required by WebApplicationFactory<Program> in the integration test project.
public partial class Program { }
