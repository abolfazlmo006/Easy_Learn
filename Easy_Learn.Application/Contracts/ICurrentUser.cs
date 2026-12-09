namespace Easy_Learn.Application.Contracts;

/// <summary>
/// The authenticated caller, resolved once from the principal instead of every
/// service re-parsing claims or trusting a user name passed from the controller.
/// </summary>
public interface ICurrentUser
{
    bool IsAuthenticated { get; }

    /// <summary>Identity user id (the JWT <c>sub</c> / <see cref="System.Security.Claims.ClaimTypes.NameIdentifier"/>).</summary>
    string? UserId { get; }

    string? UserName { get; }

    bool IsInRole(string role);
}
