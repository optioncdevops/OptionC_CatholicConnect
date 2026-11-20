namespace CatholicConnect.Donor.Application.Contracts.Payment
{
    /// <summary>
    /// The payment provider of the Donor service, provider-neutral (PHASE.md 2.1; legacy: the MattMoney calls MMAccessToken, the hosted page and
    /// MMAutoPayment, and the unsigned callbacks). Every payment path goes through it; the implementation is picked at start-up from
    /// MattMoney:Enabled (MattMoneyPaymentGateway, phase 9) or else PaymentGateway:Provider (StubPaymentGateway, for tests and e2e). Card and bank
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

        /// <summary>
        /// Tells whether the donor's saved payment method can be charged without him (Wishlist Pay, the automatic instalments).
        /// </summary>
        /// <remarks>
        /// Purpose: Refuse Wishlist Pay before anything is saved when the donor has no saved account (legacy: Pay enabled only with MM_UserId).
        /// Business Logic: The stub answers PaymentGateway:Stub:Ready; MattMoney needs CanPay and the donor's MattMoney id.
        /// Response Details: True when a charge of the saved method can be sent.
        /// </remarks>
        /// <param name="setup">The provider set-up of the organisation and the donor's provider account.</param>
        /// <returns>True when the saved method can be charged.</returns>
        bool CanChargeStoredMethod(PaymentSetupResult setup);

        /// <summary>
        /// Opens the provider's page to add or change the donor's saved account, without a payment.
        /// </summary>
        /// <remarks>
        /// Purpose: Account set-up (legacy add-mmaccount-info: MMAccessToken with IsRecurring and the account set-up return address).
        /// Business Logic: The stub has no page (no redirect); MattMoney answers the ProfileUrl of MMAccessToken with PaymentId 0 and Amount 0.
        /// Response Details: A PaymentGatewayResult whose RedirectUrl is the page, or null.
        /// </remarks>
        /// <param name="request">The organisation and the payer (DonationId 0, Amount 0).</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>The provider's answer.</returns>
        Task<PaymentGatewayResult> StartAccountSetupAsync(PaymentRequestDTO request, CancellationToken cancellationToken = default);

        /// <summary>
        /// Verifies the signature and the age of a hosted-page return.
        /// </summary>
        /// <remarks>
        /// Purpose: The return address carries the result of the hosted page; only a signed, fresh one is used (legacy pages trusted the query).
        /// Business Logic: HMAC-SHA256 with PaymentGateway:CallbackSecret over "{t}.{PaymentId}.{PartnerUserId}.{MMUserId}.{ResultCode}.{RefId}.{TotalAmount}",
        /// compared in fixed time, and |now - t| at most PaymentLimits.ReturnMaxAgeSeconds (contract 2).
        /// Response Details: True when the return is valid.
        /// </remarks>
        /// <param name="input">The return as read from the address.</param>
        /// <returns>True when the return is valid.</returns>
        bool VerifyReturn(PaymentReturnDTO input);

        /// <summary>
        /// Registers an organisation with the provider.
        /// </summary>
        /// <remarks>
        /// Purpose: The SuperAdmin registration (legacy MMUpdateOrgDetails at the organisation save, contract 6).
        /// Business Logic: The stub registers nothing; MattMoney answers its organisation id and the OrgKey, once.
        /// Response Details: A PaymentRegistrationGatewayResult.
        /// </remarks>
        /// <param name="organization">The organisation's details.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>The provider's answer.</returns>
        Task<PaymentRegistrationGatewayResult> RegisterOrganizationAsync(PaymentRegistrationResult organization, CancellationToken cancellationToken = default);
    }
}
