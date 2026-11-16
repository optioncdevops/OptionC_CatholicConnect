namespace CatholicConnect.Event.Application.Tests.Services.Payment
{
    /// <summary>
    /// Tests for <see cref="NotConfiguredPaymentGateway"/>: not configured and no payment page (decision EV6).
    /// </summary>
    public class NotConfiguredPaymentGatewayTests
    {
        [Fact]
        public void IsConfigured_Always_IsFalse()
        {
            Assert.False(new NotConfiguredPaymentGateway().IsConfigured);
        }

        [Fact]
        public async Task CreatePaymentUrlAsync_AnyBooking_ReturnsNull()
        {
            string? url = await new NotConfiguredPaymentGateway().CreatePaymentUrlAsync(new BookingDetailResult { Id = 1 });

            Assert.Null(url);
        }

        [Fact]
        public async Task CreatePaymentUrlAsync_NullBooking_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => new NotConfiguredPaymentGateway().CreatePaymentUrlAsync(null!));
        }
    }
}
