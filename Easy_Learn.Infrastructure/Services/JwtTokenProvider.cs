using Easy_Learn.Application.Contracts;
using Easy_Learn.Domain.Entities;
using Microsoft.Extensions.Configuration;

namespace Easy_Learn.Infrastructure.Services;

/// <summary>
/// Adapts the static <see cref="JwtTokenFactory"/> to the application's
/// <see cref="ITokenFactory"/> seam, supplying the configuration it needs.
/// </summary>
public sealed class JwtTokenProvider : ITokenFactory
{
    private readonly IConfiguration _configuration;

    public JwtTokenProvider(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public string Create(UserEntity user, IEnumerable<string> roles) =>
        JwtTokenFactory.Create(user, roles, _configuration);
}
