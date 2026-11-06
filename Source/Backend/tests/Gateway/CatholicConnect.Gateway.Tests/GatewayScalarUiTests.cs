namespace CatholicConnect.Gateway.Tests
{
    /// <summary>
    /// Tests for <see cref="GatewayScalarUi"/>: one Scalar document per discovered service document.
    /// </summary>
    public class GatewayScalarUiTests
    {
        [Fact]
        public async Task ConfigureAsync_NullOptions_ThrowsArgumentNullException()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => GatewayScalarUi.ConfigureAsync(null!, new DefaultHttpContext()));
        }

        [Fact]
        public async Task ConfigureAsync_NullContext_ThrowsArgumentNullException()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => GatewayScalarUi.ConfigureAsync(new ScalarOptions(), null!));
        }

        [Fact]
        public async Task ConfigureAsync_DiscoveredDocs_RegistersOneDocumentEachAndTheFirstIsTheDefault()
        {
            await using var auth = await FakeDocsHost.StartAsync("Auth");
            await using var external = await FakeDocsHost.StartAsync("ExternalAPI");
            var configuration = GatewayTestConfig.Build(new Dictionary<string, string?>
            {
                ["Gateway:Services:auth:UpstreamOrigin"] = auth.Origin,
                ["Gateway:Services:external-api:Label"] = "External API",
                ["Gateway:Services:external-api:UpstreamOrigin"] = external.Origin
            });
            using var catalog = new GatewayDocsCatalog(configuration, NullLogger<GatewayDocsCatalog>.Instance);
            using var provider = new ServiceCollection().AddSingleton(catalog).BuildServiceProvider();
            var options = new ScalarOptions();

            await GatewayScalarUi.ConfigureAsync(options, new DefaultHttpContext { RequestServices = provider });

            Assert.Equal("Catholic Connect API Gateway", options.Title);
            var documents = ReadDocuments(options);
            Assert.Equal(["auth-Auth", "external-api-ExternalAPI"], documents.Select(document => document.Name));
            Assert.Equal(["auth.Auth", "External API.ExternalAPI"], documents.Select(document => document.Title));
            Assert.Equal(["/auth/swagger/Auth/swagger.json", "/external-api/swagger/ExternalAPI/swagger.json"], documents.Select(document => document.RoutePattern));
            Assert.Equal([true, false], documents.Select(document => document.IsDefault));
        }

        [Fact]
        public async Task ConfigureAsync_NoDiscoveredDocs_RegistersNoDocument()
        {
            using var catalog = new GatewayDocsCatalog(GatewayTestConfig.ForServices(("auth", "http://127.0.0.1:1")), NullLogger<GatewayDocsCatalog>.Instance);
            using var provider = new ServiceCollection().AddSingleton(catalog).BuildServiceProvider();
            var options = new ScalarOptions();

            await GatewayScalarUi.ConfigureAsync(options, new DefaultHttpContext { RequestServices = provider });

            Assert.Empty(ReadDocuments(options));
        }

        // ScalarOptions keeps the registered documents in an internal collection; read it by reflection.
        private static ScalarDocument[] ReadDocuments(ScalarOptions options)
        {
            var property = typeof(ScalarOptions).GetProperty("Documents", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic)!;
            return [.. (IEnumerable<ScalarDocument>)property.GetValue(options)!];
        }
    }
}
