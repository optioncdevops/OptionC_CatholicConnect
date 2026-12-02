namespace CatholicConnect.Parish.Application.Contracts.StorePayment
{
    /// <summary>
    /// The MattMoney partner token API of the Virtual Store (the model of Donor phase 9 contract v3; the keys of a parish are saved on its Payment Settings). The member types a card or a bank
    /// account on the checkout page; it passes through CreateAccountAsync only, in memory, on its way to MattMoney (nothing else carries it and nothing stores it), and ChargeAsync takes the
    /// order's stored total with the token that came back. The implementation is picked at start-up from StorePayment:Provider (MattMoney, or the Fake for tests, e2e and Development).
    /// </summary>
    public interface IStorePaymentGateway
    {
        /// <summary>
        /// Checks an Organization Key with the provider without moving money.
        /// </summary>
        /// <remarks>
        /// Purpose: Payment Settings refuses an Organization Key MattMoney does not know.
        /// Business Logic: MattMoney: FuzeHealthCheck answers statusCode 0 for a known key.
        /// Response Details: True when the key is accepted.
        /// </remarks>
        /// <param name="orgKey">The Organization Key entered.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>True when the key is accepted.</returns>
        Task<bool> CheckOrganizationKeyAsync(string orgKey, CancellationToken cancellationToken = default);

        /// <summary>
        /// Stores a card or bank account with the provider and answers its tokens.
        /// </summary>
        /// <remarks>
        /// Purpose: The first step of Pay Now of the store checkout.
        /// Business Logic: MattMoney: CreateCCAccount / CreateACHAccount with the parish's OrgKey and AppKey (saved on Payment Settings).
        /// Response Details: A StorePaymentAccountGatewayResult (tokens, or the refusal and its reason).
        /// </remarks>
        /// <param name="request">The card or bank account as typed, the keys and the payer's e-mail.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>The provider's answer.</returns>
        Task<StorePaymentAccountGatewayResult> CreateAccountAsync(StorePaymentAccountRequestDTO request, CancellationToken cancellationToken = default);

        /// <summary>
        /// Charges the account just stored for the payment attempt of an order.
        /// </summary>
        /// <remarks>
        /// Purpose: The second step of Pay Now of the store checkout.
        /// Business Logic: MattMoney: CCSale / ACHSale with the token; an approved card is funded, an approved bank debit is Processing (the webhook settles it).
        /// Response Details: A StorePaymentChargeGatewayResult.
        /// </remarks>
        /// <param name="request">The attempt, the amount, the keys and the tokens.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>The provider's answer.</returns>
        Task<StorePaymentChargeGatewayResult> ChargeAsync(StorePaymentChargeDTO request, CancellationToken cancellationToken = default);
    }
}
