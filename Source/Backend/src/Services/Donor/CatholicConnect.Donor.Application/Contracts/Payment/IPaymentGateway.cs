namespace CatholicConnect.Donor.Application.Contracts.Payment
{
    /// <summary>
    /// The payment provider of the Donor service (contract v3: MattMoney's partner token API). Every payment path goes through it; the
    /// implementation is picked at start-up from MattMoney:Enabled (MattMoneyPaymentGateway) or else PaymentGateway:Provider (StubPaymentGateway,
    /// for tests and e2e). Card and bank numbers pass through CreateAccountAsync only, in memory, on their way to MattMoney; nothing else carries them.
    /// </summary>
    public interface IPaymentGateway
    {
        /// <summary>
        /// Tells whether the organisation given to can take online payments.
        /// </summary>
        /// <remarks>
        /// Purpose: Enable Pay on Make Donation, the event cards, the wishlist rows and the Subscription card.
        /// Business Logic: Decided by the provider from the organisation's set-up (MattMoney: an id kept by Payment Settings).
        /// Response Details: True when the organisation can take payments.
        /// </remarks>
        /// <param name="setup">The provider set-up of the organisation.</param>
        /// <returns>True when payments can be taken.</returns>
        bool CanPay(PaymentSetupResult setup);

        /// <summary>
        /// Checks an OrgKey with the provider without moving money.
        /// </summary>
        /// <remarks>
        /// Purpose: Payment Settings refuses an OrgKey MattMoney does not know.
        /// Business Logic: MattMoney: FuzeHealthCheck answers statusCode 0 for a known key.
        /// Response Details: True when the key is accepted.
        /// </remarks>
        /// <param name="orgKey">The OrgKey entered.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>True when the key is accepted.</returns>
        Task<bool> CheckOrganizationKeyAsync(string orgKey, CancellationToken cancellationToken = default);

        /// <summary>
        /// Stores a card or bank account with the provider and answers its tokens.
        /// </summary>
        /// <remarks>
        /// Purpose: Add a payment method (My Payment Methods, or a new method on Make Donation).
        /// Business Logic: MattMoney: CreateCCAccount / CreateACHAccount with the organisation's OrgKey and the product's AppKey.
        /// Response Details: A PaymentAccountGatewayResult (tokens, or the refusal and its reason).
        /// </remarks>
        /// <param name="request">The card or bank account as typed (its OrganizationId is the organisation it is saved for) and the payer's e-mail.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>The provider's answer.</returns>
        Task<PaymentAccountGatewayResult> CreateAccountAsync(PaymentAccountRequestDTO request, CancellationToken cancellationToken = default);

        /// <summary>
        /// Charges a stored method for a donation.
        /// </summary>
        /// <remarks>
        /// Purpose: Make Donation, Wishlist Pay and the automatic instalments.
        /// Business Logic: MattMoney: CCSale / ACHSale with the token; an approved card is Funded, an approved bank debit Processing.
        /// Response Details: A PaymentGatewayResult.
        /// </remarks>
        /// <param name="request">The donation, the amount, the organisation and the stored method.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>The provider's answer.</returns>
        Task<PaymentGatewayResult> ChargeAsync(PaymentChargeDTO request, CancellationToken cancellationToken = default);

        /// <summary>
        /// Voids or refunds a sale in full.
        /// </summary>
        /// <remarks>
        /// Purpose: The Void and Refund of a Donor Admin (full amount only, owner 2026-11-30).
        /// Business Logic: MattMoney: CCVoid / ACHVoid before settlement, CCRefund / ACHRefund after.
        /// Response Details: A PaymentReversalGatewayResult.
        /// </remarks>
        /// <param name="request">The kind (void or refund) and the donation with its references and stored method.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>The provider's answer.</returns>
        Task<PaymentReversalGatewayResult> ReverseAsync(PaymentReversalRequestDTO request, CancellationToken cancellationToken = default);
    }
}
