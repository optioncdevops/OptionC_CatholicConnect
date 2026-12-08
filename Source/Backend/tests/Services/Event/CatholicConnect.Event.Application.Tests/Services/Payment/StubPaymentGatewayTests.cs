namespace CatholicConnect.Event.Application.Tests.Services.Payment
{
    /// <summary>
    /// Tests for <see cref="StubPaymentGateway"/>: it works only in the Development environment with the portal address set, and the return address it builds carries
    /// the values the payment-return page and CompletePayment read (payment identifier, STUB- reference, result code 0, the stored amount).
    /// </summary>
    public class StubPaymentGatewayTests
    {
        private static StubPaymentGateway Gateway(string environment, string publicBaseUrl)
        {
            return new StubPaymentGateway(new HostingEnvironment { EnvironmentName = environment }, Options.Create(new EventPortalSetting { PublicBaseUrl = publicBaseUrl }));
        }

        [Fact]
        public async Task CreatePaymentUrlAsync_Development_ReturnsThePortalReturnAddressWithASuccessfulResult()
        {
            var gateway = Gateway(Microsoft.Extensions.Hosting.Environments.Development, "http://localhost:5185/");

            string? url = await gateway.CreatePaymentUrlAsync(new PaymentStartResult { Result = 42, Amount = 1m, OrgId = 1040 });

            Assert.True(gateway.IsConfigured);
            Assert.Equal("http://localhost:5185/payment-return?Id=42&RefId=STUB-42&ResultCode=0&ResultDetails=Development%20stub%3A%20nothing%20was%20charged&TotalAmount=1.00", url);
        }

        [Theory]
        [InlineData("Production")]
        [InlineData("Live")]
        [InlineData("Pilot")]
        [InlineData("Staging")]
        public async Task CreatePaymentUrlAsync_NotDevelopment_IsNotConfiguredAndReturnsNull(string environment)
        {
            var gateway = Gateway(environment, "https://events.example.org");

            string? url = await gateway.CreatePaymentUrlAsync(new PaymentStartResult { Result = 42, Amount = 1m });

            Assert.False(gateway.IsConfigured);
            Assert.Null(url);
        }

        [Fact]
        public async Task CreatePaymentUrlAsync_DevelopmentWithoutPortalAddress_IsNotConfiguredAndReturnsNull()
        {
            var gateway = Gateway(Microsoft.Extensions.Hosting.Environments.Development, string.Empty);

            string? url = await gateway.CreatePaymentUrlAsync(new PaymentStartResult { Result = 42, Amount = 1m });

            Assert.False(gateway.IsConfigured);
            Assert.Null(url);
        }

        [Fact]
        public async Task CreatePaymentUrlAsync_NullStart_Throws()
        {
            var gateway = Gateway(Microsoft.Extensions.Hosting.Environments.Development, "http://localhost:5185/");

            await Assert.ThrowsAsync<ArgumentNullException>(() => gateway.CreatePaymentUrlAsync(null!));
        }
    }
}
