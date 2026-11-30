namespace CatholicConnect.Donor.Application.Services.Payment
{
    /// <summary>
    /// The MattMoney implementation of IPaymentGateway (phase 9 contract v3: MattMoney's partner token API,
    /// .claude/phases/Donor/phase-9-mattmoney/CONTRACT.md), registered when MattMoney:Enabled is true. A typed HttpClient (base address
    /// MattMoney:BaseUrl, timeout MattMoney:TimeoutSeconds) posts JSON to api/{action} server to server; every call carries the organisation's
    /// OrgKey and the AppKey of its own product (an AppKey belongs to one MattMoney organisation), both read and decrypted per call through
    /// IPaymentProviderRepository. No key, token, card or bank number, body or
    /// e-mail is ever logged; MattMoney's statusMessage carries no card data and is logged and stored as the reason. HTTP 400 (MattMoney's
    /// validation) is a refusal with its message; any other non-success status or a transport failure throws, so nothing is applied.
    /// </summary>
    /// <param name="httpClient">The typed client of the MattMoney PaymentGateway host.</param>
    /// <param name="providers">The OrgKeys of the organisations.</param>
    /// <param name="mattMoney">The MattMoney settings.</param>
    /// <param name="logger">The logger.</param>
    public class MattMoneyPaymentGateway(HttpClient httpClient, IPaymentProviderRepository providers, IOptions<MattMoneySetting> mattMoney, ILogger<MattMoneyPaymentGateway> logger): IPaymentGateway
    {
        /// <summary>The JSON shape of the partner calls: the PascalCase names of MattMoney's documents, case-insensitive answers.</summary>
        public static readonly JsonSerializerOptions Json = new() { PropertyNamingPolicy = null, PropertyNameCaseInsensitive = true, NumberHandling = JsonNumberHandling.AllowReadingFromString };

        /// <summary>The longest e-mail MattMoney accepts; a longer one is not sent.</summary>
        public const int EmailMaxLength = 50;

        /// <summary>
        /// Tells whether the organisation given to can take payments: Payment Settings saved its MattMoney id (dbo.MattMoneyDetails.MMOrganizationId
        /// above 0, written only when a key and a method are saved).
        /// </summary>
        /// <remarks>
        /// Purpose: Enable Pay on Make Donation, the event cards, the wishlist rows and the Subscription card.
        /// Business Logic: ProviderOrganizationId above 0.
        /// Response Details: True when the organisation can take payments.
        /// </remarks>
        /// <param name="setup">The provider set-up of the organisation.</param>
        /// <returns>True when payments can be taken.</returns>
        public bool CanPay(PaymentSetupResult setup)
        {
            ArgumentNullException.ThrowIfNull(setup);
            return setup.ProviderOrganizationId > 0;
        }

        /// <summary>
        /// Checks an OrgKey with MattMoney's health check (no money moves).
        /// </summary>
        /// <remarks>
        /// Purpose: Payment Settings refuses an OrgKey MattMoney does not know.
        /// Business Logic: POST api/FuzeHealthCheck { OrgKey }: statusCode 0 -> accepted; any other answer, an HTTP error (503 when the processor is
        /// down) or a transport failure -> not accepted (logged without the key).
        /// Response Details: True when MattMoney accepted the key.
        /// </remarks>
        /// <param name="orgKey">The OrgKey entered.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>True when the key is accepted.</returns>
        public async Task<bool> CheckOrganizationKeyAsync(string orgKey, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(orgKey);
            using var response = await httpClient.PostAsJsonAsync(MattMoneySetting.HealthCheckPath, new MattMoneyOrganizationKeyDTO { OrgKey = orgKey.Trim() }, Json, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                AppLogger.LogWarning(logger, null, DonorLogMessages.MattMoneyCallFailed, nameof(MattMoneySetting.HealthCheckPath), 0, (int)response.StatusCode);
                return false;
            }

            var answer = await response.Content.ReadFromJsonAsync<MattMoneyResult>(Json, cancellationToken);
            return answer is not null && answer.StatusCode == PaymentLimits.ResultCodeApproved;
        }

        /// <summary>
        /// Stores a card or bank account with MattMoney: api/CreateCCAccount or api/CreateACHAccount.
        /// </summary>
        /// <remarks>
        /// Purpose: Add a payment method (My Payment Methods, or a new method on Make Donation).
        /// Business Logic: No usable OrgKey -> not created "Online Payment Is Not Available For This Organization." without a call. A card sends the
        /// holder, the card type, number, expiry and CVV; a bank account the holder, Checking, the holder type, routing and account numbers. HTTP
        /// 400, or statusCode 1 / 2, or no token -> not created with MattMoney's statusMessage (logged); statusCode 0 with a token -> created with
        /// token and token_SF (empty -> null). Another HTTP status throws HttpRequestException.
        /// Response Details: A PaymentAccountGatewayResult.
        /// </remarks>
        /// <param name="request">The card or bank account as typed and the payer's e-mail.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>MattMoney's answer.</returns>
        public async Task<PaymentAccountGatewayResult> CreateAccountAsync(PaymentAccountRequestDTO request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            var setting = mattMoney.Value;
            var key = await providers.GetOrganizationKeyAsync(new PaymentOrganizationKeyQueryDTO { OrganizationId = request.OrganizationId, EncryptionKey = setting.OrgKeyEncryptionKey });
            if (key is null || string.IsNullOrEmpty(key.OrgKey))
            {
                AppLogger.LogWarning(logger, null, DonorLogMessages.MattMoneyKeyMissing, request.OrganizationId);
                return new PaymentAccountGatewayResult { FailedReason = DonorMessages.PaymentNotAvailable };
            }

            string? email = request.Email is { Length: > 0 and <= EmailMaxLength } ? request.Email : null;
            bool isCard = request.MethodType == PaymentLimits.MethodCard;
            string path = isCard ? MattMoneySetting.CreateCardAccountPath : MattMoneySetting.CreateBankAccountPath;
            using var response = isCard
                ? await httpClient.PostAsJsonAsync(path, new MattMoneyCardAccountDTO { OrgKey = key.OrgKey, AppKey = key.AppKey ?? string.Empty, FirstName = request.HolderFirstName.Trim(), LastName = request.HolderLastName.Trim(), EmailAddress = email, CardType = request.CardType ?? 0, CardNumber = request.CardNumber ?? string.Empty, ExpirationMonth = request.ExpirationMonth ?? 0, ExpirationYear = request.ExpirationYear ?? 0, Cvv = request.Cvv ?? string.Empty }, Json, cancellationToken)
                : await httpClient.PostAsJsonAsync(path, new MattMoneyBankAccountDTO { OrgKey = key.OrgKey, AppKey = key.AppKey ?? string.Empty, FirstName = request.HolderFirstName.Trim(), LastName = request.HolderLastName.Trim(), EmailAddress = email, AccountNo = request.AccountNumber ?? string.Empty, RoutingNo = request.RoutingNumber ?? string.Empty, AchType = PaymentLimits.AchTypeChecking, AchAccountHolderType = request.AchHolderType ?? PaymentLimits.AchHolderPersonal }, Json, cancellationToken);
            if (!response.IsSuccessStatusCode && response.StatusCode != HttpStatusCode.BadRequest)
            {
                AppLogger.LogError(logger, null, DonorLogMessages.MattMoneyCallFailed, path, request.OrganizationId, (int)response.StatusCode);
                throw new HttpRequestException(DonorMessages.PaymentProviderUnavailable, null, response.StatusCode);
            }

            var answer = await response.Content.ReadFromJsonAsync<MattMoneyAccountResult>(Json, cancellationToken) ?? new MattMoneyAccountResult { StatusCode = (int)response.StatusCode };
            if (answer.StatusCode != PaymentLimits.ResultCodeApproved || string.IsNullOrWhiteSpace(answer.Token))
            {
                AppLogger.LogWarning(logger, null, DonorLogMessages.MattMoneyRefused, path, request.OrganizationId, answer.StatusCode, answer.StatusMessage);
                return new PaymentAccountGatewayResult { FailedReason = string.IsNullOrWhiteSpace(answer.StatusMessage) ? DonorMessages.PaymentDeclinedReason : answer.StatusMessage.Trim() };
            }

            return new PaymentAccountGatewayResult { IsCreated = true, Token = answer.Token.Trim(), TokenSf = string.IsNullOrWhiteSpace(answer.TokenSf) ? null : answer.TokenSf.Trim() };
        }

        /// <summary>
        /// Charges a stored method: api/CCSale (card) or api/ACHSale (bank account).
        /// </summary>
        /// <remarks>
        /// Purpose: Make Donation, Wishlist Pay and the automatic instalments.
        /// Business Logic: No usable OrgKey -> Rejected "Online Payment Is Not Available For This Organization." without a call. The sale carries the
        /// token, token_SF, the amount, Custom1 = DON-{DonationId}, ReferenceNumber = DonationId, the e-mail (when at most 50 characters) and, for a
        /// card, its type. statusCode 0 -> Funded (card) or Processing (bank: the webhook settles it) with transRefID and fuzeID; HTTP 400 or
        /// statusCode 1 / 2 -> Rejected with MattMoney's statusMessage (logged). Another HTTP status throws HttpRequestException (nothing applied).
        /// Response Details: A PaymentGatewayResult.
        /// </remarks>
        /// <param name="request">The donation, the amount, the organisation and the stored method.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>MattMoney's answer.</returns>
        public async Task<PaymentGatewayResult> ChargeAsync(PaymentChargeDTO request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            var setting = mattMoney.Value;
            var key = await providers.GetOrganizationKeyAsync(new PaymentOrganizationKeyQueryDTO { OrganizationId = request.OrganizationId, EncryptionKey = setting.OrgKeyEncryptionKey });
            if (key is null || string.IsNullOrEmpty(key.OrgKey))
            {
                AppLogger.LogWarning(logger, null, DonorLogMessages.MattMoneyKeyMissing, request.OrganizationId);
                return new PaymentGatewayResult { PaymentStatusId = (int)PaymentStatus.Rejected, FailedReason = DonorMessages.PaymentNotAvailable };
            }

            bool isCard = request.Method.MethodType == PaymentLimits.MethodCard;
            string path = isCard ? MattMoneySetting.CardSalePath : MattMoneySetting.BankSalePath;
            var body = new MattMoneySaleDTO { OrgKey = key.OrgKey, AppKey = key.AppKey ?? string.Empty, Token = request.Method.Token, TokenSf = string.IsNullOrWhiteSpace(request.Method.TokenSf) ? null : request.Method.TokenSf, CardType = isCard ? request.Method.CardType : null, Amount = request.Amount, Custom1 = PaymentLimits.ReferencePrefix + request.DonationId.ToString(CultureInfo.InvariantCulture), ReferenceNumber = request.DonationId, EmailAddress = request.Email is { Length: > 0 and <= EmailMaxLength } ? request.Email : null };
            using var response = await httpClient.PostAsJsonAsync(path, body, Json, cancellationToken);
            if (!response.IsSuccessStatusCode && response.StatusCode != HttpStatusCode.BadRequest)
            {
                AppLogger.LogError(logger, null, DonorLogMessages.MattMoneyCallFailed, path, request.OrganizationId, (int)response.StatusCode);
                throw new HttpRequestException(DonorMessages.PaymentProviderUnavailable, null, response.StatusCode);
            }

            var answer = await response.Content.ReadFromJsonAsync<MattMoneyTransactionResult>(Json, cancellationToken) ?? new MattMoneyTransactionResult { StatusCode = (int)response.StatusCode };
            if (answer.StatusCode != PaymentLimits.ResultCodeApproved || answer.TransRefId <= 0)
            {
                AppLogger.LogWarning(logger, null, DonorLogMessages.MattMoneyRefused, path, request.OrganizationId, answer.StatusCode, answer.StatusMessage);
                return new PaymentGatewayResult { PaymentStatusId = (int)PaymentStatus.Rejected, ProviderReference = answer.TransRefId > 0 ? answer.TransRefId.ToString(CultureInfo.InvariantCulture) : string.Empty, ProviderFuzeId = answer.FuzeId > 0 ? answer.FuzeId : null, FailedReason = string.IsNullOrWhiteSpace(answer.StatusMessage) ? DonorMessages.PaymentDeclinedReason : answer.StatusMessage.Trim() };
            }

            return new PaymentGatewayResult { PaymentStatusId = (int)(isCard ? PaymentStatus.Funded : PaymentStatus.Processing), ProviderReference = answer.TransRefId.ToString(CultureInfo.InvariantCulture), ProviderFuzeId = answer.FuzeId };
        }

        /// <summary>
        /// Voids or refunds a sale in full: api/CCVoid, api/ACHVoid, api/CCRefund or api/ACHRefund.
        /// </summary>
        /// <remarks>
        /// Purpose: The Void and Refund of a Donor Admin.
        /// Business Logic: No usable OrgKey -> statusCode 2 "Online Payment Is Not Available For This Organization." without a call. The call carries
        /// the sale's transRefID and fuzeID, the token (and token_SF), the full amount and Custom1 = DON-{DonationId}. HTTP 400 or any statusCode is
        /// answered as MattMoney gave it (0 done with the new transRefID and fuzeID; MattMoney says when a void must be a refund and the reverse);
        /// another HTTP status throws HttpRequestException.
        /// Response Details: A PaymentReversalGatewayResult.
        /// </remarks>
        /// <param name="request">The kind and the donation with its references and stored method.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>MattMoney's answer.</returns>
        public async Task<PaymentReversalGatewayResult> ReverseAsync(PaymentReversalRequestDTO request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            var setting = mattMoney.Value;
            var source = request.Source;
            var key = await providers.GetOrganizationKeyAsync(new PaymentOrganizationKeyQueryDTO { OrganizationId = source.OrganizationId, EncryptionKey = setting.OrgKeyEncryptionKey });
            if (key is null || string.IsNullOrEmpty(key.OrgKey))
            {
                AppLogger.LogWarning(logger, null, DonorLogMessages.MattMoneyKeyMissing, source.OrganizationId);
                return new PaymentReversalGatewayResult { StatusCode = PaymentLimits.ResultCodeError, StatusMessage = DonorMessages.PaymentNotAvailable };
            }

            bool isCard = source.MethodType == PaymentLimits.MethodCard;
            bool isVoid = request.Kind == PaymentLimits.ReversalVoid;
            string path = (isCard, isVoid) switch
            {
                (true, true) => MattMoneySetting.CardVoidPath,
                (true, false) => MattMoneySetting.CardRefundPath,
                (false, true) => MattMoneySetting.BankVoidPath,
                (false, false) => MattMoneySetting.BankRefundPath
            };
            var body = new MattMoneyReversalDTO { OrgKey = key.OrgKey, AppKey = key.AppKey ?? string.Empty, TransRefId = ConversionHelper.ToInt64(source.ProviderReference), FuzeId = source.ProviderFuzeId, Token = source.Token, TokenSf = isVoid && !string.IsNullOrWhiteSpace(source.TokenSf) ? source.TokenSf : null, Amount = source.Amount, Custom1 = PaymentLimits.ReferencePrefix + source.DonationId.ToString(CultureInfo.InvariantCulture) };
            using var response = await httpClient.PostAsJsonAsync(path, body, Json, cancellationToken);
            if (!response.IsSuccessStatusCode && response.StatusCode != HttpStatusCode.BadRequest)
            {
                AppLogger.LogError(logger, null, DonorLogMessages.MattMoneyCallFailed, path, source.OrganizationId, (int)response.StatusCode);
                throw new HttpRequestException(DonorMessages.PaymentProviderUnavailable, null, response.StatusCode);
            }

            var answer = await response.Content.ReadFromJsonAsync<MattMoneyTransactionResult>(Json, cancellationToken) ?? new MattMoneyTransactionResult { StatusCode = (int)response.StatusCode };
            if (answer.StatusCode != PaymentLimits.ResultCodeApproved)
            {
                AppLogger.LogWarning(logger, null, DonorLogMessages.MattMoneyRefused, path, source.OrganizationId, answer.StatusCode, answer.StatusMessage);
            }

            return new PaymentReversalGatewayResult { StatusCode = answer.StatusCode, StatusMessage = answer.StatusMessage?.Trim(), ProviderReference = answer.TransRefId > 0 ? answer.TransRefId.ToString(CultureInfo.InvariantCulture) : null, ProviderFuzeId = answer.FuzeId > 0 ? answer.FuzeId : null };
        }
    }
}
