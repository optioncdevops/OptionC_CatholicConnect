namespace CatholicConnect.Parish.Application.Services.StorePayment
{
    /// <summary>
    /// The MattMoney implementation of IStorePaymentGateway (MattMoney's partner token API, the model of Donor phase 9 contract v3), registered when StorePayment:Provider is MattMoney. A typed HttpClient (base
    /// address MattMoney:BaseUrl, timeout MattMoney:TimeoutSeconds) posts JSON to api/{action} server to server. No key is ever logged; any non-success status answers "not accepted".
    /// </summary>
    /// <param name="httpClient">The typed client of the MattMoney PaymentGateway host.</param>
    /// <param name="logger">The logger.</param>
    public sealed class StoreMattMoneyGateway(HttpClient httpClient, ILogger<StoreMattMoneyGateway> logger): IStorePaymentGateway
    {
        /// <summary>The JSON shape of the partner calls: the PascalCase names of MattMoney's documents, case-insensitive answers.</summary>
        public static readonly JsonSerializerOptions Json = new() { PropertyNamingPolicy = null, PropertyNameCaseInsensitive = true, NumberHandling = JsonNumberHandling.AllowReadingFromString };

        /// <summary>
        /// Checks an Organization Key with MattMoney's health check (no money moves).
        /// </summary>
        /// <remarks>
        /// Purpose: Payment Settings refuses an Organization Key MattMoney does not know.
        /// Request Flow: StorePaymentOfficeService.SavePaymentAccountAsync() -> StoreMattMoneyGateway.CheckOrganizationKeyAsync() -> MattMoney.
        /// Validation Details: None.
        /// Business Logic: POST api/FuzeHealthCheck { OrgKey }: statusCode 0 -> accepted; any other answer or an HTTP error (503 when the processor is down) -> not accepted (logged without the key). A transport failure throws.
        /// Repository Interaction: None.
        /// Response Details: True when MattMoney accepted the key.
        /// </remarks>
        /// <param name="orgKey">The Organization Key entered.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>True when MattMoney accepted the key.</returns>
        public async Task<bool> CheckOrganizationKeyAsync(string orgKey, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(orgKey);
            using var response = await httpClient.PostAsJsonAsync(StorePaymentLimits.HealthCheckPath, new StoreMattMoneyOrganizationKeyDTO { OrgKey = orgKey.Trim() }, Json, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                AppLogger.LogWarning(logger, null, StorePaymentLogMessages.MattMoneyCallFailed, nameof(StorePaymentLimits.HealthCheckPath), (int)response.StatusCode);
                return false;
            }

            var answer = await response.Content.ReadFromJsonAsync<StoreMattMoneyResult>(Json, cancellationToken);
            return answer is not null && answer.StatusCode == StorePaymentLimits.ResultCodeApproved;
        }

        /// <summary>
        /// Stores a card or bank account with MattMoney: api/CreateCCAccount or api/CreateACHAccount.
        /// </summary>
        /// <remarks>
        /// Purpose: The first step of Pay Now of the store checkout.
        /// Request Flow: StorePaymentService.PayOrderAsync() -> StoreMattMoneyGateway.CreateAccountAsync() -> MattMoney.
        /// Validation Details: None; the validator ran before the action.
        /// Business Logic: A card sends the holder, the card type, number, expiry and CVV; a bank account the holder, Checking, the holder type, routing and account numbers. HTTP 400, or statusCode 1 / 2, or no token -> not created with MattMoney's statusMessage (logged); statusCode 0 with a token -> created. Another HTTP status throws HttpRequestException.
        /// Repository Interaction: None.
        /// Response Details: A StorePaymentAccountGatewayResult.
        /// </remarks>
        /// <param name="request">The card or bank account as typed, the keys and the payer's e-mail.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>MattMoney's answer.</returns>
        public async Task<StorePaymentAccountGatewayResult> CreateAccountAsync(StorePaymentAccountRequestDTO request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            bool isCard = request.MethodType == StorePaymentLimits.MethodCard;
            string? email = request.Email is { Length: > 0 and <= StorePaymentLimits.EmailMaxLength } ? request.Email : null;
            string path = isCard ? StorePaymentLimits.CreateCardAccountPath : StorePaymentLimits.CreateBankAccountPath;
            using var response = isCard
                ? await httpClient.PostAsJsonAsync(path, new StoreMattMoneyCardAccountDTO { OrgKey = request.OrgKey, AppKey = request.AppKey, FirstName = request.HolderFirstName.Trim(), LastName = request.HolderLastName.Trim(), EmailAddress = email, CardType = request.CardType ?? 0, CardNumber = request.CardNumber ?? string.Empty, ExpirationMonth = request.ExpirationMonth ?? 0, ExpirationYear = request.ExpirationYear ?? 0, Cvv = request.Cvv ?? string.Empty }, Json, cancellationToken)
                : await httpClient.PostAsJsonAsync(path, new StoreMattMoneyBankAccountDTO { OrgKey = request.OrgKey, AppKey = request.AppKey, FirstName = request.HolderFirstName.Trim(), LastName = request.HolderLastName.Trim(), EmailAddress = email, AccountNo = request.AccountNumber ?? string.Empty, RoutingNo = request.RoutingNumber ?? string.Empty, AchType = StorePaymentLimits.AchTypeChecking, AchAccountHolderType = request.AchHolderType ?? StorePaymentLimits.AchHolderPersonal }, Json, cancellationToken);
            if (!response.IsSuccessStatusCode && response.StatusCode != HttpStatusCode.BadRequest)
            {
                AppLogger.LogError(logger, null, StorePaymentLogMessages.MattMoneyCallFailed, path, (int)response.StatusCode);
                throw new HttpRequestException(StorePaymentMessages.ProviderUnavailable, null, response.StatusCode);
            }

            var answer = await response.Content.ReadFromJsonAsync<StoreMattMoneyAccountResult>(Json, cancellationToken) ?? new StoreMattMoneyAccountResult { StatusCode = (int)response.StatusCode };
            if (answer.StatusCode != StorePaymentLimits.ResultCodeApproved || string.IsNullOrWhiteSpace(answer.Token))
            {
                AppLogger.LogWarning(logger, null, StorePaymentLogMessages.MattMoneyRefused, path, 0, answer.StatusCode, answer.StatusMessage);
                return new StorePaymentAccountGatewayResult { FailedReason = string.IsNullOrWhiteSpace(answer.StatusMessage) ? StorePaymentMessages.DeclinedReason : answer.StatusMessage.Trim() };
            }

            return new StorePaymentAccountGatewayResult { IsCreated = true, Token = answer.Token.Trim(), TokenSf = string.IsNullOrWhiteSpace(answer.TokenSf) ? null : answer.TokenSf.Trim() };
        }

        /// <summary>
        /// Charges the stored account: api/CCSale (card) or api/ACHSale (bank account).
        /// </summary>
        /// <remarks>
        /// Purpose: The second step of Pay Now of the store checkout.
        /// Request Flow: StorePaymentService.PayOrderAsync() -> StoreMattMoneyGateway.ChargeAsync() -> MattMoney.
        /// Validation Details: None.
        /// Business Logic: The sale carries the token, token_SF, the amount, Custom1 = STO-{AttemptId}, ReferenceNumber = AttemptId, the e-mail (when at most 50 characters) and, for a card, its type. statusCode 0 with a transRefID -> approved (a card is funded, a bank debit is Processing: the webhook settles it); HTTP 400 or statusCode 1 / 2 -> refused with MattMoney's statusMessage (logged). Another HTTP status throws HttpRequestException (nothing applied).
        /// Repository Interaction: None.
        /// Response Details: A StorePaymentChargeGatewayResult.
        /// </remarks>
        /// <param name="request">The attempt, the amount, the keys and the tokens.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>MattMoney's answer.</returns>
        public async Task<StorePaymentChargeGatewayResult> ChargeAsync(StorePaymentChargeDTO request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            bool isCard = request.MethodType == StorePaymentLimits.MethodCard;
            string path = isCard ? StorePaymentLimits.CardSalePath : StorePaymentLimits.BankSalePath;
            var body = new StoreMattMoneySaleDTO { OrgKey = request.OrgKey, AppKey = request.AppKey, Token = request.Token, TokenSf = string.IsNullOrWhiteSpace(request.TokenSf) ? null : request.TokenSf, CardType = isCard ? request.CardType : null, Amount = request.Amount, Custom1 = StorePaymentLimits.ReferencePrefix + request.AttemptId.ToString(CultureInfo.InvariantCulture), ReferenceNumber = request.AttemptId, EmailAddress = request.Email is { Length: > 0 and <= StorePaymentLimits.EmailMaxLength } ? request.Email : null };
            using var response = await httpClient.PostAsJsonAsync(path, body, Json, cancellationToken);
            if (!response.IsSuccessStatusCode && response.StatusCode != HttpStatusCode.BadRequest)
            {
                AppLogger.LogError(logger, null, StorePaymentLogMessages.MattMoneyCallFailed, path, (int)response.StatusCode);
                throw new HttpRequestException(StorePaymentMessages.ProviderUnavailable, null, response.StatusCode);
            }

            var answer = await response.Content.ReadFromJsonAsync<StoreMattMoneyTransactionResult>(Json, cancellationToken) ?? new StoreMattMoneyTransactionResult { StatusCode = (int)response.StatusCode };
            if (answer.StatusCode != StorePaymentLimits.ResultCodeApproved || answer.TransRefId <= 0)
            {
                AppLogger.LogWarning(logger, null, StorePaymentLogMessages.MattMoneyRefused, path, request.AttemptId, answer.StatusCode, answer.StatusMessage);
                return new StorePaymentChargeGatewayResult { ProviderReference = answer.TransRefId > 0 ? answer.TransRefId.ToString(CultureInfo.InvariantCulture) : null, ProviderFuzeId = answer.FuzeId > 0 ? answer.FuzeId : null, FailedReason = string.IsNullOrWhiteSpace(answer.StatusMessage) ? StorePaymentMessages.DeclinedReason : answer.StatusMessage.Trim() };
            }

            return new StorePaymentChargeGatewayResult { IsApproved = true, IsProcessing = !isCard, ProviderReference = answer.TransRefId.ToString(CultureInfo.InvariantCulture), ProviderFuzeId = answer.FuzeId > 0 ? answer.FuzeId : null };
        }
    }
}
