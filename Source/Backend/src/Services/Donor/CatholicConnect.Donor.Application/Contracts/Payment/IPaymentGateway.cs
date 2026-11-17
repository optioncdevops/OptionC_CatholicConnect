namespace CatholicConnect.Donor.Application.Contracts.Payment
{
    /// <summary>
    /// The payment provider of the Donor service, provider-neutral (PHASE.md 2.1; legacy: the MattMoney calls MMAccessToken, the hosted page and
    /// MMAutoPayment, and the unsigned callbacks). Every payment path goes through it; the implementation is picked at start-up from
    /// PaymentGateway:Provider. Only StubPaymentGateway exists until the MattMoney step, which comes last (owner decision 2026-11-17). Card and bank
    /// data never pass through it: only our donation, the amount and the provider's ids and references (Q5).
    /// </summary>
    public interface IPaymentGateway
    {
        /// <summary>
        /// Tells whether the organisation given to can take the payment of the signed-in donor.
        /// </summary>
        /// <remarks>
        /// Purpose: Enable Pay on Make Donation and refuse a save the provider cannot take (legacy: MattMoneyDetails of the token's organisation
        /// and the donor's MM_UserId, checked in the browser only, defect 14).
        /// Business Logic: Decided by the provider from the organisation's set-up and the donor's account (PHASE.md 1.1 Q13).
        /// Response Details: True when the payment can be taken.
        /// </remarks>
        /// <param name="setup">The provider set-up of the organisation and the donor's provider account.</param>
        /// <returns>True when the payment can be taken.</returns>
        bool CanPay(PaymentSetupResult setup);

        /// <summary>
        /// Starts the payment of a one-time donation.
        /// </summary>
        /// <remarks>
        /// Purpose: Charge a one-time donation right after it is saved as Pending (legacy MMAccessToken + the hosted page).
        /// Business Logic: Answers the status, the provider's reference and, when the donor must confirm at the provider, the page to open.
        /// Response Details: A PaymentGatewayResult.
        /// </remarks>
        /// <param name="request">The donation, the amount and the provider ids.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>The provider's answer.</returns>
        Task<PaymentGatewayResult> StartPaymentAsync(PaymentRequestDTO request, CancellationToken cancellationToken = default);

        /// <summary>
        /// Charges the donor's stored payment method without the donor (Wishlist Pay, and the recurring charging of the MattMoney step).
        /// </summary>
        /// <remarks>
        /// Purpose: Legacy MMAutoPayment.
        /// Business Logic: Answers the status, the provider's reference and the reason of a rejection.
        /// Response Details: A PaymentGatewayResult.
        /// </remarks>
        /// <param name="request">The donation, the amount and the provider ids.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>The provider's answer.</returns>
        Task<PaymentGatewayResult> ChargeStoredMethodAsync(PaymentRequestDTO request, CancellationToken cancellationToken = default);

        /// <summary>
        /// Verifies the signature of a provider callback over its raw body.
        /// </summary>
        /// <remarks>
        /// Purpose: Accept only callbacks that come from the provider (legacy api/UpdatePaymentStatus and api/MattMoneySettings were anonymous and
        /// unsigned, defect 2).
        /// Business Logic: The provider's signature scheme (the stub: HMAC-SHA256 with PaymentGateway:CallbackSecret, compared in fixed time).
        /// Response Details: True when the signature is valid.
        /// </remarks>
        /// <param name="signature">The signature sent with the callback, or null.</param>
        /// <param name="body">The raw body of the callback.</param>
        /// <returns>True when the signature is valid.</returns>
        bool VerifyCallback(string? signature, string body);
    }
}
