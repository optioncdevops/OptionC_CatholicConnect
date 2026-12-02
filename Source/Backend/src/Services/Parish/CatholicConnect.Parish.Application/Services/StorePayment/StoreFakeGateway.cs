namespace CatholicConnect.Parish.Application.Services.StorePayment
{
    /// <summary>
    /// The fake implementation of IStorePaymentGateway for tests, e2e and Development (StorePayment:Provider is Fake): it needs no MattMoney. It refuses an Organization Key that starts with
    /// "INVALID", a card number that ends with 0002 (declined at the sale) and a bank account number that ends with 0002; a card is funded at once and a bank debit is Processing.
    /// </summary>
    public sealed class StoreFakeGateway: IStorePaymentGateway
    {
        /// <summary>The start of an Organization Key the fake refuses.</summary>
        public const string RefusedKeyPrefix = "INVALID";

        /// <summary>The end of a card or account number the fake declines.</summary>
        public const string DeclinedNumberSuffix = "0002";

        /// <summary>
        /// Accepts every Organization Key except one that starts with INVALID.
        /// </summary>
        /// <remarks>
        /// Purpose: Payment Settings in tests, e2e and Development.
        /// Request Flow: StorePaymentOfficeService.SavePaymentAccountAsync() -> StoreFakeGateway.CheckOrganizationKeyAsync().
        /// Validation Details: None.
        /// Business Logic: No call is made.
        /// Repository Interaction: None.
        /// Response Details: False for a key that starts with INVALID, else true.
        /// </remarks>
        /// <param name="orgKey">The Organization Key entered.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>True when the key is accepted.</returns>
        public Task<bool> CheckOrganizationKeyAsync(string orgKey, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(orgKey);
            return Task.FromResult(!orgKey.TrimStart().StartsWith(RefusedKeyPrefix, StringComparison.Ordinal));
        }

        /// <summary>
        /// Stores the card or bank account without a call: the token carries whether the sale will be declined.
        /// </summary>
        /// <remarks>
        /// Purpose: Pay Now in tests, e2e and Development.
        /// Request Flow: StorePaymentService.PayOrderAsync() -> StoreFakeGateway.CreateAccountAsync().
        /// Validation Details: None.
        /// Business Logic: No call is made; the token is "FAKE-OK" or "FAKE-DECLINE" (a number that ends with 0002).
        /// Repository Interaction: None.
        /// Response Details: A created account.
        /// </remarks>
        /// <param name="request">The card or bank account as typed.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>The fake account.</returns>
        public Task<StorePaymentAccountGatewayResult> CreateAccountAsync(StorePaymentAccountRequestDTO request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            string number = request.MethodType == StorePaymentLimits.MethodCard ? request.CardNumber ?? string.Empty : request.AccountNumber ?? string.Empty;
            return Task.FromResult(new StorePaymentAccountGatewayResult { IsCreated = true, Token = number.EndsWith(DeclinedNumberSuffix, StringComparison.Ordinal) ? "FAKE-DECLINE" : "FAKE-OK" });
        }

        /// <summary>
        /// Charges the fake account without a call.
        /// </summary>
        /// <remarks>
        /// Purpose: Pay Now in tests, e2e and Development.
        /// Request Flow: StorePaymentService.PayOrderAsync() -> StoreFakeGateway.ChargeAsync().
        /// Validation Details: None.
        /// Business Logic: No call is made; the token FAKE-DECLINE is declined, every other is approved (a card funded, a bank debit Processing).
        /// Repository Interaction: None.
        /// Response Details: The fake answer with a reference FAKE-{attempt}.
        /// </remarks>
        /// <param name="request">The attempt, the amount and the token.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>The fake answer.</returns>
        public Task<StorePaymentChargeGatewayResult> ChargeAsync(StorePaymentChargeDTO request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            bool declined = string.Equals(request.Token, "FAKE-DECLINE", StringComparison.Ordinal);
            return Task.FromResult(declined
                ? new StorePaymentChargeGatewayResult { FailedReason = StorePaymentMessages.DeclinedReason }
                : new StorePaymentChargeGatewayResult { IsApproved = true, IsProcessing = request.MethodType == StorePaymentLimits.MethodECheck, ProviderReference = string.Create(CultureInfo.InvariantCulture, $"FAKE-{request.AttemptId}"), ProviderFuzeId = request.AttemptId });
        }
    }
}
