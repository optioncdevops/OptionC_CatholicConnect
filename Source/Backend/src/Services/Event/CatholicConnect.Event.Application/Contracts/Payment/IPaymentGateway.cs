namespace CatholicConnect.Event.Application.Contracts.Payment
{
    /// <summary>
    /// The payment provider of the bookings: MattMoney, as in the legacy portal. BookingService asks it for the address of the provider's payment page of a payment it
    /// has just started; the provider's result comes back through the participant's browser to the portal's return page, which hands it to the server, and the
    /// server decides (never the browser: legacy defects C1 and C2).
    /// </summary>
    public interface IPaymentGateway
    {
        /// <summary>
        /// Gets a value indicating whether a payment provider is set up.
        /// </summary>
        bool IsConfigured { get; }

        /// <summary>
        /// Opens the payment of a started payment at the provider.
        /// </summary>
        /// <remarks>
        /// Purpose: Pay Now of the booking confirmation.
        /// Request Flow: BookingService.StartPaymentAsync() -> IPaymentGateway.CreatePaymentUrlAsync() -> the provider.
        /// Validation Details: None; the service checked that the booking is the participant's and waits for payment and the procedure started the payment.
        /// Business Logic: The amount is the stored total of the booking (never a value of the request); the provider gets the payment identifier back as its Id.
        /// Repository Interaction: None.
        /// Response Details: The address of the provider's payment page, or null when the provider gave none.
        /// </remarks>
        /// <param name="start">The started payment: its identifier, the amount and the organisation.</param>
        /// <returns>The payment page address, or null.</returns>
        Task<string?> CreatePaymentUrlAsync(PaymentStartResult start);
    }
}
