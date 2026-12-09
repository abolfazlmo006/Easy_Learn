using Easy_Learn.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Easy_Learn.Data.Persistence
{
    /// <summary>
    /// Runs at startup to create the development seed data that used to live in
    /// <c>Easy_LearnDbContext.OnModelCreating</c>. Implementations must be idempotent:
    /// they only create what is missing and never overwrite existing credentials,
    /// roles or security stamps.
    /// </summary>
    public interface IDataSeeder
    {
        /// <param name="environmentName">
        /// The hosting environment name (for example <c>Development</c>), passed by the
        /// composition root so this project does not depend on hosting abstractions.
        /// </param>
        Task SeedAsync(string environmentName, CancellationToken cancellationToken = default);
    }

    /// <summary>
    /// Development-only seeder for the admin user, teacher profile and Identity roles.
    /// Credentials come from configuration (<c>SeedData:AdminEmail</c>,
    /// <c>SeedData:AdminPassword</c>) - user-secrets in development, environment
    /// variables elsewhere. Nothing is hardcoded.
    /// </summary>
    public sealed class EasyLearnSeeder : IDataSeeder
    {
        /// <summary>The password that used to be committed in the model seed.</summary>
        public const string LegacyDefaultPassword = "Abolfazl@123";

        public const string AdminEmailKey = "SeedData:AdminEmail";
        public const string AdminPasswordKey = "SeedData:AdminPassword";
        public const string AdminUserNameKey = "SeedData:AdminUserName";
        public const string AdminFullNameKey = "SeedData:AdminFullName";

        private static readonly string[] SeedRoles = ["Admin", "User", "Teacher"];

        private readonly UserManager<UserEntity> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly Easy_LearnDbContext _dbContext;
        private readonly IConfiguration _configuration;
        private readonly ILogger<EasyLearnSeeder> _logger;

        public EasyLearnSeeder(
            UserManager<UserEntity> userManager,
            RoleManager<IdentityRole> roleManager,
            Easy_LearnDbContext dbContext,
            IConfiguration configuration,
            ILogger<EasyLearnSeeder> logger)
        {
            _userManager = userManager;
            _roleManager = roleManager;
            _dbContext = dbContext;
            _configuration = configuration;
            _logger = logger;
        }

        public async Task SeedAsync(string environmentName, CancellationToken cancellationToken = default)
        {
            ValidateProductionConfiguration(environmentName, _configuration[AdminPasswordKey]);

            if (!string.Equals(environmentName, "Development", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            var adminEmail = _configuration[AdminEmailKey];
            var adminPassword = _configuration[AdminPasswordKey];

            if (string.IsNullOrWhiteSpace(adminEmail) || string.IsNullOrWhiteSpace(adminPassword))
            {
                _logger.LogWarning(
                    "Seed data skipped: {EmailKey} and {PasswordKey} are not configured. " +
                    "Use 'dotnet user-secrets' in development.",
                    AdminEmailKey, AdminPasswordKey);
                return;
            }

            foreach (var roleName in SeedRoles)
            {
                if (await _roleManager.RoleExistsAsync(roleName))
                {
                    continue;
                }

                var roleResult = await _roleManager.CreateAsync(new IdentityRole(roleName));
                ThrowIfFailed(roleResult, $"create role '{roleName}'");
            }

            var adminUser = await _userManager.FindByEmailAsync(adminEmail);
            if (adminUser is null)
            {
                adminUser = new UserEntity
                {
                    UserName = _configuration[AdminUserNameKey] ?? adminEmail,
                    Email = adminEmail,
                    EmailConfirmed = true,
                    Full_Name = _configuration[AdminFullNameKey] ?? "Administrator",
                    Age = 18
                };

                var createResult = await _userManager.CreateAsync(adminUser, adminPassword);
                ThrowIfFailed(createResult, $"create seed user '{adminEmail}'");
                _logger.LogInformation("Seed user '{Email}' created.", adminEmail);
            }

            // Only add missing role memberships; never remove roles from an existing user.
            foreach (var roleName in SeedRoles)
            {
                if (await _userManager.IsInRoleAsync(adminUser, roleName))
                {
                    continue;
                }

                var addRoleResult = await _userManager.AddToRoleAsync(adminUser, roleName);
                ThrowIfFailed(addRoleResult, $"add seed user to role '{roleName}'");
            }

            // Keep the teacher profile that the old model seed created, but only if missing.
            var hasTeacherProfile = await _dbContext.Teachers
                .AnyAsync(t => t.UserId == adminUser.Id, cancellationToken);
            if (!hasTeacherProfile)
            {
                _dbContext.Teachers.Add(new TeacherEntity { UserId = adminUser.Id });
                await _dbContext.SaveChangesAsync(cancellationToken);
            }
        }

        /// <summary>
        /// Fail fast in Production when the seed password is missing or is the legacy
        /// committed default, so a known credential can never be used to start the app.
        /// </summary>
        public static void ValidateProductionConfiguration(string environmentName, string? configuredPassword)
        {
            if (!string.Equals(environmentName, "Production", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(configuredPassword))
            {
                throw new InvalidOperationException(
                    $"{AdminPasswordKey} must be configured in Production (environment variable " +
                    "'SeedData__AdminPassword'). Refusing to start.");
            }

            if (string.Equals(configuredPassword, LegacyDefaultPassword, StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    $"{AdminPasswordKey} is set to the legacy default password. Rotate it before " +
                    "starting in Production.");
            }
        }

        private static void ThrowIfFailed(IdentityResult result, string operation)
        {
            if (result.Succeeded)
            {
                return;
            }

            var errors = string.Join("; ", result.Errors.Select(e => $"{e.Code}: {e.Description}"));
            throw new InvalidOperationException($"Failed to {operation}. {errors}");
        }
    }
}
