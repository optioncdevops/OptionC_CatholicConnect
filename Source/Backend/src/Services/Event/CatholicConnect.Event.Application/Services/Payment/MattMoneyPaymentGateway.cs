namespace CatholicConnect.Event.Application.Services.Payment
{
    /// <summary>
    /// The MattMoney implementation of IPaymentGateway (the partner token API, as the Donor service uses it). A typed HttpClient (base address MattMoney:BaseUrl, timeout
    /// MattMoney:TimeoutSeconds) posts JSON to api/{action} server to server; every call carries the organisation's OrgKey and the AppKey of its own product, both read and
    /// decrypted per call through IPaymentProviderRepository. No key, token, card number, CVV or body is ever logged; MattMoney's statusMessage carries no card data and is
    /// logged and stored as the reason. HTTP 400 (MattMoney's validation) is a refusal with its message; any other non-success status or a transport failure throws, so nothing
    /// is applied.
    /// </summary>
    /// <param name="httpClient">The typed client of MattMoney.</param>
    /// <param name="providers">The OrgKeys of the organisations.</param>
    /// <param name="mattMoney">The MattMoney settings.</param>
    /// <param name="logger">The logger.</param>
    public sealed class MattMoneyPaymentGateway(HttpClient httpClient, IPaymentProviderRepository providers, IOptions<MattMoneySetting> mattMoney, ILogger<MattMoneyPaymentGateway> logger): IPaymentGateway
    {
        /// <summary>The JSON shape of the partner calls: the PascalCase names of MattMoney's documents, case-insensitive answers.</summary>
        public static readonly JsonSerializerOptions Json = new() { PropertyNamingPolicy = null, PropertyNameCaseInsensitive = true, NumberHandling = JsonNumberHandling.AllowReadingFromString };

        /// <summary>
        /// Gets a value indicating whether MattMoney (MattMoney:BaseUrl) and the passphrase of the stored keys (MattMoney:OrgKeyEncryptionKey) are set up.
        /// </summary>
        public bool IsConfigured => mattMoney.Value.IsConfigured;

        /// <summary>
        /// Tokenises the card (api/CreateCCAccount) and sells with the token (api/CCSale).
        /// </summary>
        /// <remarks>
        /// Purpose: Pay Now of the booking confirmation.
        /// Request Flow: BookingService.PayBookingAsync() -> MattMoneyPaymentGateway.ChargeCardAsync() -> IPaymentProviderRepository, MattMoney.
        /// Validation Details: None; the validator ran before the action.
        /// Business Logic: No usable OrgKey or a card not enabled for the organisation -> NotAccepted without a call. The account call sends the holder, the card type, number,
        /// expiry and CVV; HTTP 400, or a statusCode other than 0, or no token -> Declined with MattMoney's statusMessage (logged). The sale carries the token, the amount,
        /// Custom1 = EVT-{PaymentId} and ReferenceNumber = the payment; statusCode 0 with a transRefID -> Approved with the transRefID as the provider reference; anything else
        /// -> Declined. Another HTTP status throws HttpRequestException (nothing applied).
        /// Repository Interaction: Calls IPaymentProviderRepository.GetOrganizationKeyAsync().
        /// Response Details: A CardChargeResult.
        /// </remarks>
        /// <param name="charge">The card, the payment, the amount, the organisation and the payer's e-mail.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>MattMoney's outcome.</returns>
        public async Task<CardChargeResult> ChargeCardAsync(CardChargeDTO charge, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(charge);
            var key = await providers.GetOrganizationKeyAsync(new PaymentOrganizationKeyQueryDTO { OrganizationId = charge.OrganizationId, EncryptionKey = mattMoney.Value.OrgKeyEncryptionKey });
            if (key is null || !key.IsActive || !key.IsCardEnabled || string.IsNullOrEmpty(key.OrgKey))
            {
                AppLogger.LogWarning(logger, null, EventLogMessages.MattMoneyKeyMissing, charge.OrganizationId);
                return new CardChargeResult { Status = CardChargeStatus.NotAccepted, Details = EventMessages.PaymentCardNotAccepted };
            }

            var card = charge.Card;
            string? email = charge.Email is { Length: > 0 and <= PaymentProviderText.EmailMaxLength } ? charge.Email : null;
            var account = new MattMoneyCardAccountDTO { OrgKey = key.OrgKey, AppKey = key.AppKey ?? string.Empty, FirstName = card.HolderFirstName.Trim(), LastName = card.HolderLastName.Trim(), EmailAddress = email, CardType = card.CardType, CardNumber = card.CardNumber, ExpirationMonth = card.ExpirationMonth, ExpirationYear = card.ExpirationYear, Cvv = card.Cvv };
            using var accountResponse = await httpClient.PostAsJsonAsync(PaymentProviderText.CreateCardAccountPath, account, Json, cancellationToken);
            if (!accountResponse.IsSuccessStatusCode && accountResponse.StatusCode != HttpStatusCode.BadRequest)
            {
                AppLogger.LogError(logger, null, EventLogMessages.MattMoneyCallFailed, PaymentProviderText.CreateCardAccountPath, charge.OrganizationId, (int)accountResponse.StatusCode);
                throw new HttpRequestException(EventMessages.PaymentProviderUnavailable, null, accountResponse.StatusCode);
            }

            var token = await accountResponse.Content.ReadFromJsonAsync<MattMoneyAccountResult>(Json, cancellationToken) ?? new MattMoneyAccountResult { StatusCode = (int)accountResponse.StatusCode };
            if (token.StatusCode != PaymentLimits.ResultCodeApproved || string.IsNullOrWhiteSpace(token.Token))
            {
                AppLogger.LogWarning(logger, null, EventLogMessages.MattMoneyRefused, PaymentProviderText.CreateCardAccountPath, charge.OrganizationId, token.StatusCode, token.StatusMessage);
                return new CardChargeResult { Status = CardChargeStatus.Declined, Details = token.StatusMessage?.Trim() };
            }

            var sale = new MattMoneySaleDTO { OrgKey = key.OrgKey, AppKey = key.AppKey ?? string.Empty, Token = token.Token.Trim(), TokenSf = string.IsNullOrWhiteSpace(token.TokenSf) ? null : token.TokenSf.Trim(), CardType = card.CardType, Amount = charge.Amount, Custom1 = PaymentProviderText.ReferencePrefix + charge.PaymentId.ToString(CultureInfo.InvariantCulture), ReferenceNumber = charge.PaymentId, EmailAddress = email };
            using var saleResponse = await httpClient.PostAsJsonAsync(PaymentProviderText.CardSalePath, sale, Json, cancellationToken);
            if (!saleResponse.IsSuccessStatusCode && saleResponse.StatusCode != HttpStatusCode.BadRequest)
            {
                AppLogger.LogError(logger, null, EventLogMessages.MattMoneyCallFailed, PaymentProviderText.CardSalePath, charge.OrganizationId, (int)saleResponse.StatusCode);
                throw new HttpRequestException(EventMessages.PaymentProviderUnavailable, null, saleResponse.StatusCode);
            }

            var answer = await saleResponse.Content.ReadFromJsonAsync<MattMoneyTransactionResult>(Json, cancellationToken) ?? new MattMoneyTransactionResult { StatusCode = (int)saleResponse.StatusCode };
            if (answer.StatusCode != PaymentLimits.ResultCodeApproved || answer.TransRefId <= 0)
            {
                AppLogger.LogWarning(logger, null, EventLogMessages.MattMoneyRefused, PaymentProviderText.CardSalePath, charge.OrganizationId, answer.StatusCode, answer.StatusMessage);
                return new CardChargeResult { Status = CardChargeStatus.Declined, Details = answer.StatusMessage?.Trim() };
            }

            return new CardChargeResult { Status = CardChargeStatus.Approved, ProviderReference = answer.TransRefId.ToString(CultureInfo.InvariantCulture) };
        }
    }
}
