namespace CatholicConnect.Event.Application.Contracts.Payment
{
    /// <summary>
    /// The payment provider of the bookings (decision EV6: the provider, MattMoney in the legacy, is deferred until the owner supplies it and its signed callback
    /// contract). BookingService asks it for the address of the payment page of a booking that waits for payment; the provider's confirmation will come as a
    /// server-side, signed callback, never from the browser (legacy defects C1 and C2).
    /// </summary>
    public interface IPaymentGateway
    {
        /// <summary>
        /// Gets a value indicating whether a payment provider is set up.
        /// </summary>
        bool IsConfigured { get; }

        /// <summary>
        /// Starts the payment of a booking at the provider.
        /// </summary>
        /// <remarks>
        /// Purpose: Pay Now of the booking confirmation.
        /// Request Flow: BookingService.StartPaymentAsync() -> IPaymentGateway.CreatePaymentUrlAsync() -> the provider.
        /// Validation Details: None; the service checked that the booking is the participant's and waits for payment.
        /// Business Logic: The amount is the booking's stored total (never a value of the request).
        /// Repository Interaction: None.
        /// Response Details: The address of the provider's payment page, or null when no provider is set up.
        /// </remarks>
        /// <param name="booking">The booking to pay.</param>
        /// <returns>The payment page address, or null.</returns>
        Task<string?> CreatePaymentUrlAsync(BookingDetailResult booking);
    }
}
