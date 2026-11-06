namespace CatholicConnect.Gateway.Tests
{
    /// <summary>
    /// Tests for <see cref="GatewayDocs"/>: path prefix normalising and the URLs and labels of discovered documents.
    /// </summary>
    public class GatewayDocsTests
    {
        [Theory]
        [InlineData("/grant", "grant", "/grant")]
        [InlineData("grant", "grant", "/grant")]
        [InlineData("/grant/", "grant", "/grant")]
        [InlineData("  /grant/  ", "grant", "/grant")]
        [InlineData("/external-api/v2", "external-api", "/external-api/v2")]
        public void NormalizePrefix_ConfiguredValue_HasLeadingSlashAndNoTrailingSlash(string value, string name, string expected)
        {
            Assert.Equal(expected, GatewayDocs.NormalizePrefix(value, name));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void NormalizePrefix_BlankValue_FallsBackToServiceName(string? value)
        {
            Assert.Equal("/audit-report", GatewayDocs.NormalizePrefix(value, "audit-report"));
        }

        [Fact]
        public void SpecUrl_Document_CombinesPrefixNameAndSwaggerJson()
        {
            var doc = new GatewayDiscoveredDoc("/grant", "Grant", "Grant");

            Assert.Equal("/grant/swagger/Grant/swagger.json", GatewayDocs.SpecUrl(doc));
        }

        [Fact]
        public void SpecUrl_DocumentNameDiffersFromService_UsesTheDocumentName()
        {
            var doc = new GatewayDiscoveredDoc("/external-api", "External API", "ExternalAPI");

            Assert.Equal("/external-api/swagger/ExternalAPI/swagger.json", GatewayDocs.SpecUrl(doc));
        }

        [Fact]
        public void DisplayName_Document_JoinsLabelAndName()
        {
            var doc = new GatewayDiscoveredDoc("/external-api", "External API", "ExternalAPI");

            Assert.Equal("External API.ExternalAPI", GatewayDocs.DisplayName(doc));
        }

        [Fact]
        public void Title_Constant_IsTheGatewayName()
        {
            Assert.Equal("Catholic Connect API Gateway", GatewayDocs.Title);
        }
    }
}
