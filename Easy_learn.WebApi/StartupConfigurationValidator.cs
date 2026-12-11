namespace Easy_learn.WebApi;

/// <summary>
/// Fails fast at startup when a configuration value the API cannot run without is
/// missing. Secrets come from user-secrets in development and from environment
/// variables (or a secret store) in production - never from a committed file.
/// </summary>
public static class StartupConfigurationValidator
{
    private static readonly string[] EmailSettingKeys =
    [
        "EmailSetting:Host",
        "EmailSetting:Port",
        "EmailSetting:Email",
        "EmailSetting:Email_Complete",
        "EmailSetting:Password",
    ];

    private const string SetupHint =
        "In development set them with `dotnet user-secrets set \"<key>\" \"<value>\" --project Easy_learn.WebApi`; " +
        "in production use environment variables such as JWT__Secret or a secret store. See README.md.";

    public static void Validate(IConfiguration configuration, IHostEnvironment environment)
    {
        // The integration-test host supplies in-memory values and has no real
        // infrastructure, so validating it would only test the test setup.
        if (environment.IsEnvironment("Testing"))
        {
            return;
        }

        var missing = new List<string>();
        Require(configuration, "ConnectionStrings:DefaultConnection", missing);
        Require(configuration, "JWT:Secret", missing);
        Require(configuration, "JWT:ValidIssuer", missing);
        Require(configuration, "JWT:ValidAudience", missing);

        if (missing.Count > 0)
        {
            throw new InvalidOperationException(
                $"Missing required configuration: {string.Join(", ", missing)}. {SetupHint}");
        }

        // Email is optional, but a partially configured SMTP block is a startup
        // error: it would otherwise fail much later, on the first email, with a
        // NullReferenceException. Configure all of it or none of it.
        var configuredEmailKeys = EmailSettingKeys
            .Where(key => !string.IsNullOrWhiteSpace(configuration[key]))
            .ToArray();

        if (configuredEmailKeys.Length > 0 && configuredEmailKeys.Length < EmailSettingKeys.Length)
        {
            var emailMissing = EmailSettingKeys.Except(configuredEmailKeys);
            throw new InvalidOperationException(
                $"EmailSetting is partially configured. Missing: {string.Join(", ", emailMissing)}. {SetupHint}");
        }

        if (configuredEmailKeys.Length == EmailSettingKeys.Length
            && !int.TryParse(configuration["EmailSetting:Port"], out _))
        {
            throw new InvalidOperationException(
                "EmailSetting:Port must be a number. " + SetupHint);
        }

        // CORS: Development falls back to the UI's local origins in Program.cs, but
        // outside Development there is no safe default - an empty list would
        // silently block (or, worse, later be "fixed" with a wildcard) the UI.
        if (!environment.IsDevelopment())
        {
            var allowedOrigins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>();
            if (allowedOrigins is null || allowedOrigins.All(string.IsNullOrWhiteSpace))
            {
                throw new InvalidOperationException(
                    "Cors:AllowedOrigins must list at least one UI origin outside Development " +
                    $"(for example Cors__AllowedOrigins__0=https://ui.example.com). {SetupHint}");
            }
        }
    }

    private static void Require(IConfiguration configuration, string key, List<string> missing)
    {
        if (string.IsNullOrWhiteSpace(configuration[key]))
        {
            missing.Add(key);
        }
    }
}
