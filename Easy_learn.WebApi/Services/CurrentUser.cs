using System.Security.Claims;
using Easy_Learn.Domain.Entities;

namespace Easy_learn.WebApi.Services;

/// <summary>
/// Reads the caller from the request principal. This is the single place that
/// knows how the user id and roles are represented in the token, so services
/// never parse claims themselves.
/// </summary>
public sealed class CurrentUser : ICurrentUser
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IUserAccountManager _userAccountManager;
    private readonly object _cacheGate = new();
    private Task<UserEntity?>? _cachedUser;

    public CurrentUser(IHttpContextAccessor httpContextAccessor, IUserAccountManager userAccountManager)
    {
        _httpContextAccessor = httpContextAccessor;
        _userAccountManager = userAccountManager;
    }

    private ClaimsPrincipal? Principal => _httpContextAccessor.HttpContext?.User;

    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated == true;

    public string? UserId =>
        Principal?.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? Principal?.FindFirstValue("sub");

    public string? UserName => Principal?.Identity?.Name;

    public bool IsInRole(string role) => Principal?.IsInRole(role) == true;

    /// <summary>
    /// Resolves the caller once per scope. The cached task lives on this scoped
    /// service, so it is shared by every service in one request and discarded with
    /// the scope; nothing is cached statically or across requests.
    /// </summary>
    public Task<UserEntity?> GetUserAsync(CancellationToken cancellationToken = default)
    {
        if (_cachedUser is not null)
        {
            return _cachedUser;
        }

        lock (_cacheGate)
        {
            _cachedUser ??= ResolveUserAsync(cancellationToken);
        }

        return _cachedUser;
    }

    private Task<UserEntity?> ResolveUserAsync(CancellationToken cancellationToken)
    {
        var userName = UserName;
        return string.IsNullOrEmpty(userName)
            ? Task.FromResult<UserEntity?>(null)
            : _userAccountManager.FindByNameAsync(userName, cancellationToken);
    }
}

internal static class ClaimsPrincipalExtensions
{
    public static string? FindFirstValue(this ClaimsPrincipal principal, string claimType)
        => principal.FindFirst(claimType)?.Value;
}
