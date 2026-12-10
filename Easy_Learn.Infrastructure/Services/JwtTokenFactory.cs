using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace Easy_Learn.Infrastructure.Services;

/// <summary>
/// Builds the JWT the API issues. Kept separate from <see cref="UserService"/> so the
/// token shape (including the user id in <c>sub</c>) is produced by one method that
/// integration tests can call instead of fabricating claims.
/// </summary>
public static class JwtTokenFactory
{
    public static string Create(UserEntity user, IEnumerable<string> roles, IConfiguration configuration)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.Name, user.UserName!),
            // The user id is what ownership checks compare against. Without it
            // ICurrentUser.UserId would be null and every owner check would fail.
            new(JwtRegisteredClaimNames.Sub, user.Id),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };
        claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(
            configuration["JWT:Secret"] ?? throw new InvalidOperationException("Secret not configured")));

        var token = new JwtSecurityToken(
            issuer: configuration["JWT:ValidIssuer"],
            audience: configuration["JWT:ValidAudience"],
            expires: DateTime.UtcNow.AddDays(30),
            claims: claims,
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
