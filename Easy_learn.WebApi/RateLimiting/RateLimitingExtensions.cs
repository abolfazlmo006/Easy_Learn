using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace Easy_learn.WebApi.RateLimiting;

/// <summary>
/// Rate limiting for the API: a strict fixed window on the authentication
/// endpoints and a token bucket for everything else. The limits come from
/// configuration (<c>RateLimiting:*</c>) so an operator can tune them per
/// environment instead of being stuck with constants baked into the policy.
/// Requests are partitioned by client IP; the limiter state is in-memory, so
/// each API instance enforces its own share of the limit (see README).
/// </summary>
public static class RateLimitingExtensions
{
    /// <summary>Policy applied to the authentication controller.</summary>
    public const string AuthPolicy = "auth";

    public const string AuthPermitLimitKey = "RateLimiting:Auth:PermitLimit";
    public const string AuthWindowSecondsKey = "RateLimiting:Auth:WindowSeconds";
    public const string GeneralTokenLimitKey = "RateLimiting:General:TokenLimit";
    public const string GeneralTokensPerPeriodKey = "RateLimiting:General:TokensPerPeriod";
    public const string GeneralReplenishmentSecondsKey = "RateLimiting:General:ReplenishmentSeconds";

    // Used only when a key is absent or invalid; appsettings.example.json documents them.
    private const int DefaultAuthPermitLimit = 5;
    private const int DefaultAuthWindowSeconds = 60;
    private const int DefaultGeneralTokenLimit = 60;
    private const int DefaultGeneralTokensPerPeriod = 30;
    private const int DefaultGeneralReplenishmentSeconds = 60;

    private const string UnknownPartition = "unknown";

    public static IServiceCollection AddEasyLearnRateLimiting(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var authPermitLimit = Positive(configuration, AuthPermitLimitKey, DefaultAuthPermitLimit);
        var authWindowSeconds = Positive(configuration, AuthWindowSecondsKey, DefaultAuthWindowSeconds);
        var generalTokenLimit = Positive(configuration, GeneralTokenLimitKey, DefaultGeneralTokenLimit);
        var generalTokensPerPeriod = Positive(configuration, GeneralTokensPerPeriodKey, DefaultGeneralTokensPerPeriod);
        var generalReplenishmentSeconds = Positive(configuration, GeneralReplenishmentSecondsKey, DefaultGeneralReplenishmentSeconds);

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            // Give the caller something readable (and in the UI's language) instead
            // of an empty 429 body. The status code was already set by the middleware.
            options.OnRejected = async (context, cancellationToken) =>
            {
                await context.HttpContext.Response.WriteAsJsonAsync(
                    new
                    {
                        StatusCode = StatusCodes.Status429TooManyRequests,
                        Message = "تعداد درخواست‌ها بیش از حد مجاز است. لطفاً کمی بعد دوباره تلاش کنید."
                    },
                    cancellationToken: cancellationToken);
            };

            // Authentication is the most attractive brute-force target: a tight
            // fixed window (5 requests per minute per IP by default) covers login,
            // register, refresh, revoke and confirm-email together.
            options.AddPolicy(AuthPolicy, httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    PartitionKey(httpContext),
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = authPermitLimit,
                        Window = TimeSpan.FromSeconds(authWindowSeconds),
                        QueueLimit = 0,
                        AutoReplenishment = true
                    }));

            // Every other endpoint shares a token bucket: bursts are allowed up to
            // the token limit, then the bucket refills at a steady rate.
            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
                RateLimitPartition.GetTokenBucketLimiter(
                    PartitionKey(httpContext),
                    _ => new TokenBucketRateLimiterOptions
                    {
                        TokenLimit = generalTokenLimit,
                        TokensPerPeriod = generalTokensPerPeriod,
                        ReplenishmentPeriod = TimeSpan.FromSeconds(generalReplenishmentSeconds),
                        QueueLimit = 0,
                        AutoReplenishment = true
                    }));
        });

        return services;
    }

    // TestServer (and some proxies) expose no remote address; a shared constant
    // partition keeps the limiter working instead of throwing.
    private static string PartitionKey(HttpContext context) =>
        context.Connection.RemoteIpAddress?.ToString() ?? UnknownPartition;

    private static int Positive(IConfiguration configuration, string key, int fallback)
    {
        var raw = configuration[key];
        return int.TryParse(raw, out var value) && value > 0 ? value : fallback;
    }
}
