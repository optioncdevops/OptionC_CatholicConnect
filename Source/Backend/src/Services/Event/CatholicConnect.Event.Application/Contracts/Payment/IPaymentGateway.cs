namespace CatholicConnect.Event.Application.Contracts.Payment
{
    /// <summary>
    /// The payment provider of the bookings: MattMoney's partner token API, the same way the Donor service uses it. BookingService hands it the card a participant typed for a
    /// payment it has just started; the provider's answer is the only thing that can confirm the booking, and the server decides from it (never the browser: legacy
    /// defects C1 and C2).
    /// </summary>
    public interface IPaymentGateway
    {
        /// <summary>
        /// Gets a value indicating whether a payment provider is set up.
        /// </summary>
        bool IsConfigured { get; }

        /// <summary>
        /// Charges a card for a started payment.
        /// </summary>
        /// <remarks>
        /// Purpose: Pay Now of the booking confirmation.
        /// Request Flow: BookingService.PayBookingAsync() -> IPaymentGateway.ChargeCardAsync() -> the provider.
        /// Validation Details: None; CardPaymentDTOValidator ran before the action and the procedure checked that the booking is the participant's and waits for payment.
        /// Business Logic: The amount is the stored total of the booking (never a value of the request); the card is used for this call only and is never stored or logged.
        /// Repository Interaction: None from the contract; the real gateway reads the organisation's keys through IPaymentProviderRepository.
        /// Response Details: A CardChargeResult: Approved with the provider's reference, Declined, NotAccepted (no active card key) or Unavailable. A transport failure throws
        /// HttpRequestException or TaskCanceledException (nothing was applied) and the service answers it.
        /// </remarks>
        /// <param name="charge">The card, the payment, the amount, the organisation and the payer's e-mail.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>The outcome of the charge.</returns>
        Task<CardChargeResult> ChargeCardAsync(CardChargeDTO charge, CancellationToken cancellationToken = default);
    }
}
