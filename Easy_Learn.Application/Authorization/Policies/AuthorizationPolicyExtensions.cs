using Easy_Learn.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;

namespace Easy_Learn.Application.Authorization.Policies;

/// <summary>
/// Registers the application's authorization policies. Keeping them next to the
/// policy names means the web hosts (API and UI) cannot drift from the definitions.
/// </summary>
public static class AuthorizationPolicyExtensions
{
    public static IServiceCollection AddEasyLearnAuthorization(this IServiceCollection services)
    {
        services.AddAuthorization(options =>
        {
            options.AddPolicy(PolicyNames.AdminOnly, policy => policy
                .RequireAuthenticatedUser()
                .RequireRole(RoleNames.Admin));

            options.AddPolicy(PolicyNames.TeacherOrAdmin, policy => policy
                .RequireAuthenticatedUser()
                .RequireRole(RoleNames.Teacher, RoleNames.Admin));

            options.AddPolicy(PolicyNames.TeacherOnly, policy => policy
                .RequireAuthenticatedUser()
                .RequireRole(RoleNames.Teacher));

            options.AddPolicy(PolicyNames.AuthenticatedUser, policy => policy
                .RequireAuthenticatedUser());

            options.AddPolicy(PolicyNames.CommentModerator, policy => policy
                .RequireAuthenticatedUser()
                .RequireRole(RoleNames.Admin, RoleNames.Teacher));
        });

        return services;
    }
}
