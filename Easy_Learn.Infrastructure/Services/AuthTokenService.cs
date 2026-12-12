using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace Easy_Learn.Infrastructure.Services;

/// <summary>
/// Owns the refresh-token lifecycle on top of the <see cref="RefreshTokenEntity"/> aggregate:
/// issue, single-use rotation and family revocation. Only the SHA-256 hash of the raw token
/// is persisted, and the raw value is never logged.
/// </summary>
public sealed class AuthTokenService : ITokenService
{
    /// <summary>Refresh tokens are 256 bits of CSPRNG output, base64url encoded.</summary>
    public const int RefreshTokenBytes = 32;

    public const string RefreshTokenDaysKey = "JWT:RefreshTokenDays";
    public const int DefaultRefreshTokenDays = 10;

    private readonly ITokenFactory _tokenFactory;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IUserAccountManager _userManager;
    private readonly IConfiguration _configuration;
    private readonly TimeProvider _timeProvider;

    public AuthTokenService(
        ITokenFactory tokenFactory,
        IUnitOfWork unitOfWork,
        IUserAccountManager userManager,
        IConfiguration configuration,
        TimeProvider timeProvider)
    {
        _tokenFactory = tokenFactory;
        _unitOfWork = unitOfWork;
        _userManager = userManager;
        _configuration = configuration;
        _timeProvider = timeProvider;
    }

    public async Task<AuthTokens> IssueAsync(UserEntity user, IEnumerable<string> roles, CancellationToken cancellationToken = default)
    {
        var accessToken = _tokenFactory.Create(user, roles);
        var (rawToken, tokenHash) = CreateRefreshToken();
        var now = Now();
        var expiresAt = now.AddDays(RefreshTokenDays());

        await _unitOfWork.RefreshToken.Add(new RefreshTokenEntity
        {
            UserId = user.Id,
            TokenHash = tokenHash,
            FamilyId = NewFamilyId(),
            CreatedAt = now,
            ExpiresAt = expiresAt
        }, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new AuthTokens(accessToken, rawToken, expiresAt);
    }

    public async Task<AuthTokens?> RefreshAsync(string refreshToken, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            return null;
        }

        var stored = await _unitOfWork.RefreshToken.GetByHash(Hash(refreshToken), cancellationToken);
        if (stored is null)
        {
            return null;
        }

        var now = Now();
        if (stored.RevokedAt is not null)
        {
            // A consumed token came back: assume it was stolen and kill every descendant.
            await _unitOfWork.RefreshToken.RevokeFamily(stored.FamilyId, now, cancellationToken);
            return null;
        }

        if (stored.ExpiresAt <= now)
        {
            return null;
        }

        var user = await _userManager.FindByIdAsync(stored.UserId, cancellationToken);
        if (user is null)
        {
            return null;
        }

        var roles = await _userManager.GetRolesAsync(user, cancellationToken);
        var (rawToken, tokenHash) = CreateRefreshToken();
        var expiresAt = now.AddDays(RefreshTokenDays());

        // Single use: the presented token is consumed and points at its successor.
        stored.RevokedAt = now;
        stored.ReplacedByTokenHash = tokenHash;
        await _unitOfWork.RefreshToken.Add(new RefreshTokenEntity
        {
            UserId = stored.UserId,
            TokenHash = tokenHash,
            FamilyId = stored.FamilyId,
            CreatedAt = now,
            ExpiresAt = expiresAt
        }, cancellationToken);

        try
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            // Two requests rotated the same token; the loser must not hand out a token
            // the winner does not know about.
            await _unitOfWork.RefreshToken.RevokeFamily(stored.FamilyId, now, cancellationToken);
            return null;
        }

        return new AuthTokens(_tokenFactory.Create(user, roles), rawToken, expiresAt);
    }

    public async Task RevokeAsync(string refreshToken, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            return;
        }

        var stored = await _unitOfWork.RefreshToken.GetByHash(Hash(refreshToken), cancellationToken);
        if (stored is null)
        {
            return;
        }

        // Logout ends the whole chain, not just the last token.
        await _unitOfWork.RefreshToken.RevokeFamily(stored.FamilyId, Now(), cancellationToken);
    }

    /// <summary>SHA-256 of the raw token, hex encoded: the only form ever stored or compared.</summary>
    public static string Hash(string rawToken) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(rawToken)));

    private static (string Raw, string Hash) CreateRefreshToken()
    {
        var raw = Base64UrlEncoder.Encode(RandomNumberGenerator.GetBytes(RefreshTokenBytes));
        return (raw, Hash(raw));
    }

    private static string NewFamilyId() => Guid.NewGuid().ToString("N");

    private int RefreshTokenDays() =>
        int.TryParse(_configuration[RefreshTokenDaysKey], out var days) ? days : DefaultRefreshTokenDays;

    private DateTime Now() => _timeProvider.GetUtcNow().UtcDateTime;
}
