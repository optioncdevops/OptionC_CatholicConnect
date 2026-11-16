namespace CatholicConnect.Event.Application.Services.Payment
{
    /// <summary>
    /// The payment gateway while no provider is set up (decision EV6): it is not configured and starts no payment, so a paid booking stays Pending Payment. Replace
    /// the registration in ServiceExtension with the provider's implementation when the owner supplies the provider and its callback contract.
    /// </summary>
    public sealed class NotConfiguredPaymentGateway: IPaymentGateway
    {
        /// <summary>
        /// Gets a value indicating whether a payment provider is set up: always false.
        /// </summary>
        public bool IsConfigured => false;

        /// <summary>
        /// Starts no payment.
        /// </summary>
        /// <remarks>
        /// Purpose: Stand in for the provider until it exists.
        /// Request Flow: BookingService.StartPaymentAsync() -> NotConfiguredPaymentGateway.CreatePaymentUrlAsync().
        /// Validation Details: None.
        /// Business Logic: Nothing is sent anywhere.
        /// Repository Interaction: None.
        /// Response Details: Always null (no payment page).
        /// </remarks>
        /// <param name="booking">The booking to pay (not read).</param>
        /// <returns>A completed task holding null.</returns>
        public Task<string?> CreatePaymentUrlAsync(BookingDetailResult booking)
        {
            ArgumentNullException.ThrowIfNull(booking);
            return Task.FromResult<string?>(null);
        }
    }
}
