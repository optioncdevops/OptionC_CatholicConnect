namespace CatholicConnect.Gateway.Tests
{
    /// <summary>
    /// Tests of the committed gateway settings files (appsettings.{Development,Pilot,Staging,Live}.json of the gateway project): every environment routes the nine services (Institution, port 5089, added in Institutions phase IN2),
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

            Assert.Equal(["congregation", "diocese", "donor", "event", "event-acutis", "institution", "parish", "parish-acutis", "report"], services.Select(service => service.Name).Order(StringComparer.Ordinal));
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

        /// <summary>The Institution service (Institutions phase IN2) is reached at /institution on port 5089 in every environment.</summary>
        /// <param name="environment">The environment whose settings file is loaded.</param>
        [Theory]
        [MemberData(nameof(Environments))]
        public void EveryEnvironment_RoutesInstitutionToPort5089(string environment)
        {
            var institution = Assert.Single(GatewayServiceCatalog.Load(Load(environment)), service => service.Name == "institution");

            Assert.Equal("/institution", institution.PathPrefix);
            Assert.Equal("Institution", institution.Label);
            Assert.EndsWith("://localhost:5089", institution.UpstreamOrigin, StringComparison.Ordinal);
        }
    }
}
