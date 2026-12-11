namespace CatholicConnect.Event.Application.Tests.Services.Payment
{
    /// <summary>
    /// Tests for <see cref="StubPaymentGateway"/>: it works only in the Development environment, approves a valid card with a STUB- reference and declines the stub's
    /// declined test card.
    /// </summary>
    public class StubPaymentGatewayTests
    {
        private static StubPaymentGateway Gateway(string environment)
        {
            return new StubPaymentGateway(new HostingEnvironment { EnvironmentName = environment });
        }

        private static CardChargeDTO Charge(string cardNumber = "4111111111111111")
        {
            return new CardChargeDTO { Card = new CardPaymentDTO { CardNumber = cardNumber }, PaymentId = 42, Amount = 1m, OrganizationId = 1040 };
        }

        [Fact]
        public async Task ChargeCardAsync_Development_ApprovesWithAStubReference()
        {
            var gateway = Gateway(Microsoft.Extensions.Hosting.Environments.Development);

            var result = await gateway.ChargeCardAsync(Charge());

            Assert.True(gateway.IsConfigured);
            Assert.Equal(CardChargeStatus.Approved, result.Status);
            Assert.Equal("STUB-42", result.ProviderReference);
            Assert.Equal(PaymentProviderText.StubApprovedDetails, result.Details);
        }

        [Fact]
        public async Task ChargeCardAsync_DeclinedTestCard_IsDeclined()
        {
            var result = await Gateway(Microsoft.Extensions.Hosting.Environments.Development).ChargeCardAsync(Charge(PaymentProviderText.StubDeclinedCardNumber));

            Assert.Equal(CardChargeStatus.Declined, result.Status);
            Assert.Null(result.ProviderReference);
            Assert.Equal(PaymentProviderText.StubDeclinedDetails, result.Details);
        }

        [Theory]
        [InlineData("Production")]
        [InlineData("Live")]
        [InlineData("Pilot")]
        [InlineData("Staging")]
        public async Task ChargeCardAsync_NotDevelopment_IsNotConfiguredAndUnavailable(string environment)
        {
            var gateway = Gateway(environment);

            var result = await gateway.ChargeCardAsync(Charge());

            Assert.False(gateway.IsConfigured);
            Assert.Equal(CardChargeStatus.Unavailable, result.Status);
        }
    }
}
