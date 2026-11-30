namespace CatholicConnect.Report.API.Common
{
    /// <summary>
    /// Creates the web application builder with the hosting environment taken from the "Environment" key of appsettings.json,
    /// so that appsettings.{Environment}.json is loaded.
    /// Precedence: ASPNETCORE_ENVIRONMENT / DOTNET_ENVIRONMENT / --environment (launch profiles, Docker), then appsettings.json, then Production.
    /// </summary>
    public static class AppEnvironment
    {
        private const string ConfigKey = "Environment";

        /// <summary>
        /// Creates the web application builder, choosing the environment name from appsettings.json when it is not overridden elsewhere.
        /// </summary>
        /// <param name="args">Command-line arguments passed to the application.</param>
        /// <returns>The web application builder.</returns>
        public static WebApplicationBuilder CreateBuilder(string[] args)
        {
            ArgumentNullException.ThrowIfNull(args);

            var options = new WebApplicationOptions { Args = args };

            if (!IsEnvironmentOverridden(args) && ReadFromAppSettings() is { Length: > 0 } environmentName)
            {
                options = new WebApplicationOptions { Args = args, EnvironmentName = environmentName };
            }

            return WebApplication.CreateBuilder(options);
        }

        private static bool IsEnvironmentOverridden(string[] args)
        {
            return !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT"))
                || !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT"))
                || args.Any(argument => argument.StartsWith("--environment", StringComparison.OrdinalIgnoreCase));
        }

        private static string? ReadFromAppSettings()
        {
            foreach (string directory in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
            {
                string path = Path.Combine(directory, "appsettings.json");
                if (!File.Exists(path))
                {
                    continue;
                }

                using var document = JsonDocument.Parse(File.ReadAllText(path), new JsonDocumentOptions
                {
                    CommentHandling = JsonCommentHandling.Skip,
                    AllowTrailingCommas = true
                });

                if (document.RootElement.ValueKind == JsonValueKind.Object
                    && document.RootElement.TryGetProperty(ConfigKey, out var value)
                    && value.ValueKind == JsonValueKind.String)
                {
                    return value.GetString()?.Trim();
                }

                return null;
            }

            return null;
        }
    }
}
