using Easy_Learn.Domain.Entities;

namespace Easy_Learn.Application.Contracts;

/// <summary>
/// Issues the authentication token for a signed-in user. The concrete token shape
/// (claims, signing key, lifetime) is an infrastructure concern.
/// </summary>
public interface ITokenFactory
{
    string Create(UserEntity user, IEnumerable<string> roles);
}
