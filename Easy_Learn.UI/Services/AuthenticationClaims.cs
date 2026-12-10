using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace Easy_Learn.UI.Services;

/// <summary>
/// Builds the minimal claim set that is allowed to live in the authentication
/// cookie: user id, user name, roles, expiration and display name. The raw JWT is
/// deliberately never copied into the cookie.
/// </summary>
public static class AuthenticationClaims
{
    public static List<Claim> Build(JwtSecurityToken token, string? fullName)
    {
        var claims = new List<Claim>();

        var userId = Find(token, ClaimTypes.NameIdentifier) ?? Find(token, JwtRegisteredClaimNames.Sub);
        if (!string.IsNullOrEmpty(userId))
        {
            claims.Add(new Claim(ClaimTypes.NameIdentifier, userId));
        }

        var name = Find(token, ClaimTypes.Name)
                   ?? Find(token, JwtRegisteredClaimNames.UniqueName)
                   ?? Find(token, JwtRegisteredClaimNames.Name);
        if (!string.IsNullOrEmpty(name))
        {
            claims.Add(new Claim(ClaimTypes.Name, name));
        }

        claims.AddRange(token.Claims.Where(c => c.Type == ClaimTypes.Role));

        var expiration = Find(token, JwtRegisteredClaimNames.Exp);
        if (!string.IsNullOrEmpty(expiration))
        {
            claims.Add(new Claim(JwtRegisteredClaimNames.Exp, expiration));
        }

        if (!string.IsNullOrWhiteSpace(fullName))
        {
            claims.Add(new Claim(ClaimTypes.GivenName, fullName));
        }

        return claims;
    }

    private static string? Find(JwtSecurityToken token, string type) =>
        token.Claims.FirstOrDefault(c => c.Type == type)?.Value;
}
