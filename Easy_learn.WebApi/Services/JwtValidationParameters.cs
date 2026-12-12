using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace Easy_learn.WebApi.Services;

/// <summary>
/// The single definition of how the API validates a bearer token. Program.cs plugs it
/// into the JWT bearer handler, and the tests validate real tokens against exactly the
/// same parameters, so a missing issuer/audience/lifetime check fails a test.
/// </summary>
public static class JwtValidationParameters
{
    public static TokenValidationParameters Create(IConfiguration configuration)
    {
        var secret = configuration["JWT:Secret"]
            ?? throw new InvalidOperationException("JWT:Secret is not configured.");

        return new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = configuration["JWT:ValidIssuer"],
            ValidAudience = configuration["JWT:ValidAudience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret)),
            // The default 5 minutes would let an expired access token through; the UI
            // refreshes on 401, so a small skew is enough.
            ClockSkew = TimeSpan.FromSeconds(30)
        };
    }
}
