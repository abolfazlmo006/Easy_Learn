namespace Easy_Learn.Application.Authorization.Policies;

/// <summary>
/// Canonical authorization policy names, so controllers stop repeating role strings.
/// Policies are registered by <see cref="AuthorizationPolicyExtensions.AddEasyLearnAuthorization"/>.
/// </summary>
public static class PolicyNames
{
    /// <summary>Admin area and admin-only management endpoints.</summary>
    public const string AdminOnly = nameof(AdminOnly);

    /// <summary>Teacher endpoints that an admin may also moderate.</summary>
    public const string TeacherOrAdmin = nameof(TeacherOrAdmin);

    /// <summary>Teacher-only endpoints (dashboards, course authoring) - admins are not teachers.</summary>
    public const string TeacherOnly = nameof(TeacherOnly);

    /// <summary>Any signed-in user, with no role restriction.</summary>
    public const string AuthenticatedUser = nameof(AuthenticatedUser);

    /// <summary>Who may verify/moderate comments: an admin or a teacher.</summary>
    public const string CommentModerator = nameof(CommentModerator);
}
