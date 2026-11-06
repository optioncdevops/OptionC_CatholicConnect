namespace CatholicConnect.Gateway.Tests
{
    /// <summary>
    /// Tests for <see cref="GatewaySwaggerUi"/>: the Swagger UI index lists the documents the services report when the page is requested.
    /// </summary>
    public class GatewaySwaggerUiTests
    {
        [Fact]
        public void UseGatewaySwaggerUi_NullApp_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => GatewaySwaggerUi.UseGatewaySwaggerUi(null!));
        }

        [Fact]
        public async Task IndexScript_ServiceReportsDocs_ListsThemWithTheirGatewayUrls()
        {
            await using var host = await FakeDocsHost.StartAsync("Grant");
            await using var app = await StartGatewayAsync(new Dictionary<string, string?>
            {
                ["Gateway:Services:grant:Label"] = "Grants",
                ["Gateway:Services:grant:UpstreamOrigin"] = host.Origin
            });
            using var client = new HttpClient { BaseAddress = new Uri(app.Urls.First()) };

            string script = await client.GetStringAsync("/swagger/index.js");

            Assert.Contains("/grant/swagger/Grant/swagger.json", script, StringComparison.Ordinal);
            Assert.Contains("Grants.Grant", script, StringComparison.Ordinal);
        }

        [Fact]
        public async Task IndexScript_ServiceReportsANewDocAfterTheCacheExpired_ListsTheNewDoc()
        {
            await using var host = await FakeDocsHost.StartAsync("Grant");
            await using var app = await StartGatewayAsync(new Dictionary<string, string?> { ["Gateway:Services:grant:UpstreamOrigin"] = host.Origin });
            using var client = new HttpClient { BaseAddress = new Uri(app.Urls.First()) };
            string first = await client.GetStringAsync("/swagger/index.js");
            Assert.DoesNotContain("GrantReports", first, StringComparison.Ordinal);

            host.Body = "[\"Grant\",\"GrantReports\"]";
            var catalog = app.Services.GetRequiredService<GatewayDocsCatalog>();
            var field = typeof(GatewayDocsCatalog).GetField("_cache", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
            ((System.Collections.IDictionary)field.GetValue(catalog)!).Clear();
            string second = await client.GetStringAsync("/swagger/index.js");

            Assert.Contains("/grant/swagger/GrantReports/swagger.json", second, StringComparison.Ordinal);
        }

        [Fact]
        public async Task IndexScript_CustomRoutePrefix_IsServedUnderThatPrefix()
        {
            await using var host = await FakeDocsHost.StartAsync("Grant");
            await using var app = await StartGatewayAsync(new Dictionary<string, string?>
            {
                ["Gateway:SwaggerRoutePrefix"] = "/api-docs/",
                ["Gateway:Services:grant:UpstreamOrigin"] = host.Origin
            });
            using var client = new HttpClient { BaseAddress = new Uri(app.Urls.First()) };

            string script = await client.GetStringAsync("/api-docs/index.js");

            Assert.Contains("/grant/swagger/Grant/swagger.json", script, StringComparison.Ordinal);
        }

        [Fact]
        public async Task IndexPage_Requested_UsesTheGatewayTitle()
        {
            await using var host = await FakeDocsHost.StartAsync("Grant");
            await using var app = await StartGatewayAsync(new Dictionary<string, string?> { ["Gateway:Services:grant:UpstreamOrigin"] = host.Origin });
            using var client = new HttpClient { BaseAddress = new Uri(app.Urls.First()) };

            string page = await client.GetStringAsync("/swagger/index.html");

            Assert.Contains("<title>Catholic Connect API Gateway</title>", page, StringComparison.Ordinal);
        }

        private static async Task<WebApplication> StartGatewayAsync(IDictionary<string, string?> settings)
        {
            var builder = WebApplication.CreateBuilder();
            builder.Logging.ClearProviders();
            builder.WebHost.UseUrls("http://127.0.0.1:0");
            builder.Configuration.AddInMemoryCollection(settings);
            builder.Services.AddSingleton<GatewayDocsCatalog>();
            var app = builder.Build();
            app.UseGatewaySwaggerUi();
            await app.StartAsync();
            return app;
        }
    }
}
