namespace CatholicConnect.Gateway.Tests
{
    /// <summary>
    /// Tests for <see cref="GatewayStartPage"/>: the HTML of the gateway's start page.
    /// </summary>
    public class GatewayStartPageTests
    {
        [Fact]
        public void Html_NullConfiguration_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => GatewayStartPage.Html(null!));
        }

        [Fact]
        public void Html_NoSwaggerPrefixConfigured_LinksToSwaggerAndScalar()
        {
            string html = GatewayStartPage.Html(GatewayTestConfig.ForServices(("grant", "http://localhost:5103")));

            Assert.Contains("<title>Catholic Connect API Gateway</title>", html, StringComparison.Ordinal);
            Assert.Contains("<a class=\"card\" href=\"/swagger\"><h2>Swagger UI</h2>", html, StringComparison.Ordinal);
            Assert.Contains("<a class=\"card\" href=\"/scalar\"><h2>Scalar</h2>", html, StringComparison.Ordinal);
        }

        [Fact]
        public void Html_DocsDisabled_HasNoSwaggerOrScalarLink()
        {
            string html = GatewayStartPage.Html(GatewayTestConfig.ForServices(("grant", "http://localhost:5103")), docsEnabled: false);

            Assert.DoesNotContain("Swagger UI", html, StringComparison.Ordinal);
            Assert.DoesNotContain("href=\"/scalar\"", html, StringComparison.Ordinal);
            Assert.Contains("/grant/api/v1/{controller}/{action}", html, StringComparison.Ordinal);
        }

        [Fact]
        public void Html_SwaggerPrefixWithSlashes_LinksToTheTrimmedPrefix()
        {
            var configuration = GatewayTestConfig.Build(new Dictionary<string, string?>
            {
                ["Gateway:SwaggerRoutePrefix"] = "/api-docs/",
                ["Gateway:Services:grant:UpstreamOrigin"] = "http://localhost:5103"
            });

            string html = GatewayStartPage.Html(configuration);

            Assert.Contains("<a class=\"card\" href=\"/api-docs\"><h2>Swagger UI</h2>", html, StringComparison.Ordinal);
        }

        [Fact]
        public void Html_ConfiguredServices_ListsEachLabelWithItsPathTemplate()
        {
            var configuration = GatewayTestConfig.Build(new Dictionary<string, string?>
            {
                ["Gateway:Services:audit-report:Label"] = "Audit Report",
                ["Gateway:Services:audit-report:UpstreamOrigin"] = "http://localhost:5109",
                ["Gateway:Services:grant:UpstreamOrigin"] = "http://localhost:5103"
            });

            string html = GatewayStartPage.Html(configuration);

            Assert.Contains("<li><strong>Audit Report</strong><code>/audit-report/api/v1/{controller}/{action}</code></li>", html, StringComparison.Ordinal);
            Assert.Contains("<li><strong>grant</strong><code>/grant/api/v1/{controller}/{action}</code></li>", html, StringComparison.Ordinal);
        }

        [Fact]
        public void Html_DisabledService_IsNotListed()
        {
            var configuration = GatewayTestConfig.Build(new Dictionary<string, string?>
            {
                ["Gateway:Services:auth:Enabled"] = "false",
                ["Gateway:Services:auth:UpstreamOrigin"] = "http://localhost:5101",
                ["Gateway:Services:grant:UpstreamOrigin"] = "http://localhost:5103"
            });

            string html = GatewayStartPage.Html(configuration);

            Assert.DoesNotContain("/auth/api/v1", html, StringComparison.Ordinal);
            Assert.Contains("/grant/api/v1", html, StringComparison.Ordinal);
        }

        [Fact]
        public void Html_LabelWithMarkup_IsHtmlEncoded()
        {
            var configuration = GatewayTestConfig.Build(new Dictionary<string, string?>
            {
                ["Gateway:Services:grant:Label"] = "<script>alert(1)</script>",
                ["Gateway:Services:grant:UpstreamOrigin"] = "http://localhost:5103"
            });

            string html = GatewayStartPage.Html(configuration);

            Assert.DoesNotContain("<script>", html, StringComparison.Ordinal);
            Assert.Contains("&lt;script&gt;alert(1)&lt;/script&gt;", html, StringComparison.Ordinal);
        }

        [Fact]
        public void Html_NoServices_RendersAnEmptyList()
        {
            string html = GatewayStartPage.Html(GatewayTestConfig.Build(new Dictionary<string, string?>()));

            Assert.Contains("<ul class=\"list\"></ul>", html, StringComparison.Ordinal);
        }
    }
}
