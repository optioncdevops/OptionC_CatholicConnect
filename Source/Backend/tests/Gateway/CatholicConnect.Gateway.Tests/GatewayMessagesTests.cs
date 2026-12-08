namespace CatholicConnect.Gateway.Tests
{
    /// <summary>
    /// Tests for <see cref="GatewayMessages"/>: the texts are what an operator sees when the gateway refuses to start.
    /// </summary>
    public class GatewayMessagesTests
    {
        [Fact]
        public void NoEnabledServices_Text_NamesTheSettingsToAdd()
        {
            Assert.Contains("Gateway:Services", GatewayMessages.NoEnabledServices, StringComparison.Ordinal);
            Assert.Contains("PathPrefix", GatewayMessages.NoEnabledServices, StringComparison.Ordinal);
            Assert.Contains("UpstreamOrigin", GatewayMessages.NoEnabledServices, StringComparison.Ordinal);
        }

        [Fact]
        public void ServiceMissingUpstreamOrigin_Template_HasOneNumberedPlaceholder()
        {
            Assert.Contains("{0}", GatewayMessages.ServiceMissingUpstreamOrigin, StringComparison.Ordinal);
            Assert.DoesNotContain("{1}", GatewayMessages.ServiceMissingUpstreamOrigin, StringComparison.Ordinal);
            Assert.Contains("UpstreamOrigin", GatewayMessages.ServiceMissingUpstreamOrigin, StringComparison.Ordinal);
        }

        [Fact]
        public void UploadRouteInvalid_Template_HasOneNumberedPlaceholderAndNamesTheSettings()
        {
            Assert.Contains("{0}", GatewayMessages.UploadRouteInvalid, StringComparison.Ordinal);
            Assert.DoesNotContain("{1}", GatewayMessages.UploadRouteInvalid, StringComparison.Ordinal);
            Assert.Contains("UploadRoutes", GatewayMessages.UploadRouteInvalid, StringComparison.Ordinal);
            Assert.Contains("MaxRequestBodySize", GatewayMessages.UploadRouteInvalid, StringComparison.Ordinal);
        }
    }
}
