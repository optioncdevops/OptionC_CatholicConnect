namespace CatholicConnect.Gateway.Tests
{
    /// <summary>
    /// Tests of the committed gateway settings files (appsettings.{Development,Pilot,Staging,Live}.json of the gateway project): every environment routes the seven services,
    /// and the Congregation service (Religious Congregations RC10) is reached at /congregation on port 5087.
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
        public void EveryEnvironment_RoutesTheSevenServices(string environment)
        {
            var services = GatewayServiceCatalog.Load(Load(environment));

            Assert.Equal(["congregation", "diocese", "donor", "event", "event-acutis", "parish", "parish-acutis"], services.Select(service => service.Name).Order(StringComparer.Ordinal));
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
    }
}
