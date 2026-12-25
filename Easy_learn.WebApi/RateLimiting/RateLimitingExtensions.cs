using System.Net;
using System.Net.Sockets;
using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace Easy_learn.WebApi.RateLimiting;

/// <summary>
/// Rate limiting for the API: a strict fixed window on the authentication
/// endpoints and a token bucket for everything else. The limits come from
/// configuration (<c>RateLimiting:*</c>) so an operator can tune them per
/// environment instead of being stuck with constants baked into the policy.
/// Requests are partitioned by authenticated user id, or by client IP for
/// anonymous callers; the limiter state is in-memory, so each API instance
/// enforces its own share of the limit (see README).
/// </summary>
public static class RateLimitingExtensions
{
    /// <summary>Policy applied to the authentication controller.</summary>
    public const string AuthPolicy = "auth";

    /// <summary>Policy applied to the public contact form submission endpoint.</summary>
    public const string ContactPolicy = "contact";

    public const string AuthPermitLimitKey = "RateLimiting:Auth:PermitLimit";
    public const string AuthWindowSecondsKey = "RateLimiting:Auth:WindowSeconds";
    public const string ContactPermitLimitKey = "RateLimiting:Contact:PermitLimit";
    public const string ContactWindowSecondsKey = "RateLimiting:Contact:WindowSeconds";
    public const string GeneralTokenLimitKey = "RateLimiting:General:TokenLimit";
    public const string GeneralTokensPerPeriodKey = "RateLimiting:General:TokensPerPeriod";
    public const string GeneralReplenishmentSecondsKey = "RateLimiting:General:ReplenishmentSeconds";

    // Used only when a key is absent or invalid; appsettings.example.json documents them.
    // The auth window is shared by every user behind the same IP (the UI server calls
    // the API on their behalf), so 30 per minute keeps a small site usable while still
    // slowing brute force - Identity's per-account lockout caps password guessing.
    private const int DefaultAuthPermitLimit = 30;
    private const int DefaultAuthWindowSeconds = 60;
    private const int DefaultContactPermitLimit = 5;
    private const int DefaultContactWindowSeconds = 60;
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
        var contactPermitLimit = Positive(configuration, ContactPermitLimitKey, DefaultContactPermitLimit);
        var contactWindowSeconds = Positive(configuration, ContactWindowSecondsKey, DefaultContactWindowSeconds);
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
            // fixed window covers login, register, refresh, revoke and confirm-email
            // together. These calls are anonymous, so the partition is the client IP.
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

            // Public contact form: stricter fixed window per caller to deter spam floods.
            options.AddPolicy(ContactPolicy, httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    PartitionKey(httpContext),
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = contactPermitLimit,
                        Window = TimeSpan.FromSeconds(contactWindowSeconds),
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

    /// <summary>
    /// Authenticated callers get one budget per user, so several users behind the
    /// same proxy IP do not share a bucket. Anonymous callers (including the auth
    /// endpoints) are partitioned by IP, with IPv6 reduced to its /64 prefix.
    /// </summary>
    private static string PartitionKey(HttpContext context)
    {
        var userId = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value
            ?? context.User.FindFirst("sub")?.Value;

        if (context.User.Identity?.IsAuthenticated == true && !string.IsNullOrWhiteSpace(userId))
        {
            return $"user:{userId}";
        }

        return $"ip:{NormalizeAddress(context.Connection.RemoteIpAddress)}";
    }

    /// <summary>
    /// A single IPv6 client normally owns a whole /64, so keying on the full address
    /// would let it create effectively unlimited partitions (one limiter + timer per
    /// address). Keeping only the /64 network prefix bounds that. IPv4 addresses (and
    /// IPv4-mapped IPv6) are used as-is.
    /// </summary>
    internal static string NormalizeAddress(IPAddress? address)
    {
        if (address is null)
        {
            return UnknownPartition;
        }

        if (address.IsIPv4MappedToIPv6)
        {
            address = address.MapToIPv4();
        }

        if (address.AddressFamily == AddressFamily.InterNetworkV6)
        {
            var bytes = address.GetAddressBytes();
            Array.Clear(bytes, 8, 8); // keep the first 64 bits, zero the interface/host part
            address = new IPAddress(bytes);
        }

        return address.ToString();
    }

    private static int Positive(IConfiguration configuration, string key, int fallback)
    {
        var raw = configuration[key];
        return int.TryParse(raw, out var value) && value > 0 ? value : fallback;
    }
}
