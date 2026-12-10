using Easy_Learn.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Easy_Learn.Infrastructure.Persistence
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
    /// Ensures the Identity roles in every environment and, when a seed password is
    /// configured, the admin user and its teacher profile. Credentials come from
    /// configuration (<c>SeedData:AdminEmail</c>, <c>SeedData:AdminPassword</c>) -
    /// user-secrets in development, environment variables elsewhere. Nothing is hardcoded.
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
            var isProduction = string.Equals(environmentName, "Production", StringComparison.OrdinalIgnoreCase);
            var configuredPassword = _configuration[AdminPasswordKey];

            // Hard fail only for the known legacy credential; a missing password just skips the user seed.
            ValidateProductionConfiguration(environmentName, configuredPassword);

            // Roles are structural data (authorization attributes depend on them), so they are
            // ensured in every environment. Idempotent: only missing roles are created.
            foreach (var roleName in SeedRoles)
            {
                if (await _roleManager.RoleExistsAsync(roleName))
                {
                    continue;
                }

                var roleResult = await _roleManager.CreateAsync(new IdentityRole(roleName));
                ThrowIfFailed(roleResult, $"create role '{roleName}'");
            }

            // The admin user and teacher profile are credentials-backed: only seed them when a
            // password is actually configured.
            if (string.IsNullOrWhiteSpace(configuredPassword))
            {
                if (isProduction)
                {
                    _logger.LogWarning(
                        "Admin user seed skipped: {PasswordKey} is not configured. Startup continues; " +
                        "roles were still ensured.",
                        AdminPasswordKey);
                }
                else
                {
                    _logger.LogWarning(
                        "Admin user seed skipped: {PasswordKey} is not configured. " +
                        "Use 'dotnet user-secrets' in development.",
                        AdminPasswordKey);
                }

                return;
            }

            var adminEmail = _configuration[AdminEmailKey];
            if (string.IsNullOrWhiteSpace(adminEmail))
            {
                _logger.LogWarning(
                    "Admin user seed skipped: {EmailKey} is not configured while a password is set.",
                    AdminEmailKey);
                return;
            }

            var adminUser = await _userManager.FindByEmailAsync(adminEmail);
            if (adminUser is null)
            {
                adminUser = CreateSeedUser(
                    adminEmail,
                    _configuration[AdminUserNameKey],
                    _configuration[AdminFullNameKey]);

                var createResult = await _userManager.CreateAsync(adminUser, configuredPassword);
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
        /// Fail fast in Production only when the legacy committed default password is configured.
        /// A missing password is not an error: the user seed is skipped and startup continues.
        /// </summary>
        public static void ValidateProductionConfiguration(string environmentName, string? configuredPassword)
        {
            if (!string.Equals(environmentName, "Production", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            if (string.Equals(configuredPassword, LegacyDefaultPassword, StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    $"{AdminPasswordKey} is set to the legacy default password. Rotate it before " +
                    "starting in Production.");
            }
        }

        /// <summary>
        /// Builds the seed user, treating empty or whitespace configuration values the same
        /// as missing ones (an empty string would otherwise produce an invalid user name).
        /// </summary>
        public static UserEntity CreateSeedUser(string email, string? configuredUserName, string? configuredFullName)
        {
            return new UserEntity
            {
                UserName = string.IsNullOrWhiteSpace(configuredUserName) ? email : configuredUserName,
                Email = email,
                EmailConfirmed = true,
                Full_Name = string.IsNullOrWhiteSpace(configuredFullName) ? "Administrator" : configuredFullName,
                Age = 18
            };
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
