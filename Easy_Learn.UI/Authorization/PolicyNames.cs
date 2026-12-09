namespace Easy_Learn.UI.Authorization;

/// <summary>
/// Policy names for the MVC front-end. The UI cannot reference the API's
/// Application project (see the architecture constraints), so the few names it
/// uses are declared locally and kept in sync with the API.
/// </summary>
public static class PolicyNames
{
    public const string AdminOnly = nameof(AdminOnly);
    public const string TeacherOnly = nameof(TeacherOnly);
    public const string TeacherOrAdmin = nameof(TeacherOrAdmin);
    public const string AuthenticatedUser = nameof(AuthenticatedUser);
    public const string CommentModerator = nameof(CommentModerator);
}
