namespace CatholicConnect.Gateway.Tests
{
    /// <summary>
    /// Tests of the committed gateway settings files (appsettings.{Development,Pilot,Staging,Live}.json of the gateway project): every environment routes the eight services,
    /// the Congregation service (Religious Congregations RC10) is reached at /congregation on port 5087 and the Report service at /report on port 5088.
    /// </summary>
    public class GatewaySettingsFilesTests
    {
        /// <summary>Gets the four environments whose settings file is committed.</summary>
        public static TheoryData<string> Environments { get; } = new() { "Development", "Pilot", "Staging", "Live" };

        private static IConfiguration Load(string environment)
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);
            string? gateway = null;
            while (directory is not null && gateway is null)
            {
                string candidate = Path.Combine(directory.FullName, "src", "Gateway", "CatholicConnect.Gateway");
                gateway = Directory.Exists(candidate) ? candidate : null;
                directory = directory.Parent;
            }

            Assert.NotNull(gateway);
            return new ConfigurationBuilder().AddJsonFile(Path.Combine(gateway, "appsettings." + environment + ".json"), optional: false).Build();
        }

        [Theory]
        [MemberData(nameof(Environments))]
        public void EveryEnvironment_RoutesTheNineServices(string environment)
        {
            var services = GatewayServiceCatalog.Load(Load(environment));

            Assert.Equal(["ai-assistant", "congregation", "diocese", "donor", "event", "parish", "parish-acutis", "report", "seminary"], services.Select(service => service.Name).Order(StringComparer.Ordinal));
        }

        /// <summary>The AI Assistant service is reached at /ai-assistant on port 5082 in every environment.</summary>
        /// <param name="environment">The environment whose settings file is loaded.</param>
        [Theory]
        [MemberData(nameof(Environments))]
        public void EveryEnvironment_RoutesAIAssistantToPort5082(string environment)
        {
            var assistant = Assert.Single(GatewayServiceCatalog.Load(Load(environment)), service => service.Name == "ai-assistant");

            Assert.Equal("/ai-assistant", assistant.PathPrefix);
            Assert.Equal("AI Assistant", assistant.Label);
            Assert.EndsWith("://localhost:5082", assistant.UpstreamOrigin, StringComparison.Ordinal);
        }

        /// <summary>The Report service is reached at /report on port 5088 in every environment.</summary>
        /// <param name="environment">The environment whose settings file is loaded.</param>
        [Theory]
        [MemberData(nameof(Environments))]
        public void EveryEnvironment_RoutesReportToPort5088(string environment)
        {
            var report = Assert.Single(GatewayServiceCatalog.Load(Load(environment)), service => service.Name == "report");

            Assert.Equal("/report", report.PathPrefix);
            Assert.Equal("Report", report.Label);
            Assert.EndsWith("://localhost:5088", report.UpstreamOrigin, StringComparison.Ordinal);
        }

        [Theory]
        [MemberData(nameof(Environments))]
        public void EveryEnvironment_RoutesCongregationToPort5087(string environment)
        {
            var congregation = Assert.Single(GatewayServiceCatalog.Load(Load(environment)), service => service.Name == "congregation");

            Assert.Equal("/congregation", congregation.PathPrefix);
            Assert.Equal("Congregation", congregation.Label);
            Assert.EndsWith("://localhost:5087", congregation.UpstreamOrigin, StringComparison.Ordinal);
        }

        /// <summary>The Seminary service (the Seminary Portal) is reached at /seminary on port 5089 in every environment.</summary>
        /// <param name="environment">The environment whose settings file is loaded.</param>
        [Theory]
        [MemberData(nameof(Environments))]
        public void EveryEnvironment_RoutesSeminaryToPort5089(string environment)
        {
            var seminary = Assert.Single(GatewayServiceCatalog.Load(Load(environment)), service => service.Name == "seminary");

            Assert.Equal("/seminary", seminary.PathPrefix);
            Assert.Equal("Seminary", seminary.Label);
            Assert.EndsWith("://localhost:5089", seminary.UpstreamOrigin, StringComparison.Ordinal);
        }
    }
}
