namespace CatholicConnect.Donor.Application.Services.Payment
{
    /// <summary>
    /// The MattMoney implementation of IPaymentGateway (phase 9, contract .claude/phases/Donor/phase-9-mattmoney/CONTRACT.md), registered when
    /// MattMoney:Enabled is true. A typed HttpClient (base address MattMoney:BaseUrl, timeout MattMoney:TimeoutSeconds) calls MMAccessToken
    /// (contract 1), MMAutoPayment (3) and MMUpdateOrgDetails (6) server to server; every payment call carries the organisation's OrgKey, read
    /// and decrypted per call through IPaymentProviderRepository, and the product's AppKey. Callbacks and hosted-page returns are verified with
    /// HMAC-SHA256 under PaymentGateway:CallbackSecret in fixed time. No key, token, body or card data is ever logged; ResultDetail is logged
    /// only, never shown. A transport failure or a non-success HTTP status throws (the calling service answers it; nothing is applied).
    /// </summary>
    /// <param name="httpClient">The typed client of the MattMoney PaymentGateway host.</param>
    /// <param name="providers">The OrgKeys of the organisations.</param>
    /// <param name="mattMoney">The MattMoney settings.</param>
    /// <param name="gatewayOptions">The PaymentGateway settings (the callback secret).</param>
    /// <param name="clock">The clock of the return signature's age.</param>
    /// <param name="logger">The logger.</param>
    public class MattMoneyPaymentGateway(HttpClient httpClient, IPaymentProviderRepository providers, IOptions<MattMoneySetting> mattMoney, IOptions<PaymentGatewaySetting> gatewayOptions, TimeProvider clock, ILogger<MattMoneyPaymentGateway> logger): IPaymentGateway
    {
        /// <summary>The JSON shape of the partner calls: the PascalCase names of the contract, case-insensitive answers.</summary>
        public static readonly JsonSerializerOptions Json = new() { PropertyNamingPolicy = null, PropertyNameCaseInsensitive = true };

        /// <summary>
        /// Tells whether the organisation given to can take the payment: MattMoney has activated it (dbo.MattMoneyDetails.MMOrganizationId above 0,
        /// kept by the signed settings push).
        /// </summary>
        /// <remarks>
        /// Purpose: Enable Pay on Make Donation, the event cards, the wishlist rows and the Subscription card.
        /// Business Logic: ProviderOrganizationId above 0; a donor without a MattMoney account can still pay (the hosted page creates it).
        /// Response Details: True when the organisation can take payments.
        /// </remarks>
        /// <param name="setup">The provider set-up of the organisation and the donor's provider account.</param>
        /// <returns>True when the payment can be taken.</returns>
        public bool CanPay(PaymentSetupResult setup)
        {
            ArgumentNullException.ThrowIfNull(setup);
            return setup.ProviderOrganizationId > 0;
        }

        /// <summary>
        /// Tells whether the donor's saved account can be charged: CanPay and the donor has a MattMoney id.
        /// </summary>
        /// <remarks>
        /// Purpose: Wishlist Pay (legacy: Pay enabled only with MM_UserId).
        /// Business Logic: ProviderOrganizationId and ProviderUserId above 0.
        /// Response Details: True when MMAutoPayment can be sent.
        /// </remarks>
        /// <param name="setup">The provider set-up of the organisation and the donor's provider account.</param>
        /// <returns>True when the saved account can be charged.</returns>
        public bool CanChargeStoredMethod(PaymentSetupResult setup)
        {
            ArgumentNullException.ThrowIfNull(setup);
            return setup.ProviderOrganizationId > 0 && setup.ProviderUserId > 0;
        }

        /// <summary>
        /// Starts the payment of a one-time donation: MMAccessToken with the donation, the amount and the payer; the browser opens the ProfileUrl.
        /// </summary>
        /// <remarks>
        /// Purpose: Pay on Make Donation (legacy MMAccessToken + the hosted page in an iframe).
        /// Business Logic: No usable OrgKey -> Rejected "Online Payment Is Not Available For This Organization." without a call; ResultCode 0 with an
        /// absolute http(s) ProfileUrl -> Pending (7) with the page as RedirectUrl (the final status comes from the signed callback); any other
        /// answer -> Rejected "The Payment Provider Is Not Available. Please Try Again Later." (ResultDetail logged). A non-success HTTP status
        /// throws HttpRequestException.
        /// Response Details: A PaymentGatewayResult.
        /// </remarks>
        /// <param name="request">The donation, the amount and the payer.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>The provider's answer.</returns>
        public async Task<PaymentGatewayResult> StartPaymentAsync(PaymentRequestDTO request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            var setting = mattMoney.Value;
            var key = await providers.GetOrganizationKeyAsync(new PaymentOrganizationKeyQueryDTO { OrganizationId = request.OrganizationId, CallerMustBeMember = request.DonationId == 0, EncryptionKey = setting.OrgKeyEncryptionKey });
            if (key is null || string.IsNullOrEmpty(key.OrgKey))
            {
                AppLogger.LogWarning(logger, null, DonorLogMessages.MattMoneyKeyMissing, request.OrganizationId);
                return new PaymentGatewayResult { PaymentStatusId = (int)PaymentStatus.Rejected, FailedReason = DonorMessages.PaymentNotAvailable };
            }

            var body = new MattMoneyAccessTokenDTO { OrgKey = key.OrgKey, AppKey = setting.AppKey, PaymentId = request.DonationId, PartnerUserId = request.PartnerUserId, MMUserId = request.ProviderUserId ?? key.ProviderUserId ?? 0, Amount = request.Amount, IsRecurring = request.IsRecurring, IsChangeAccount = request.IsChangeAccount, RedirectUrl = setting.ReturnUrl, Email = request.Email, FirstName = request.FirstName, LastName = request.LastName };
            using var response = await httpClient.PostAsJsonAsync(MattMoneySetting.AccessTokenPath, body, Json, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                AppLogger.LogError(logger, null, DonorLogMessages.MattMoneyCallFailed, nameof(MattMoneySetting.AccessTokenPath), request.OrganizationId, (int)response.StatusCode);
                throw new HttpRequestException(DonorMessages.PaymentProviderUnavailable, null, response.StatusCode);
            }

            var answer = await response.Content.ReadFromJsonAsync<MattMoneyAccessTokenResult>(Json, cancellationToken) ?? new MattMoneyAccessTokenResult { ResultCode = PaymentLimits.ResultCodeMax };
            bool pageValid = Uri.TryCreate(answer.ProfileUrl, UriKind.Absolute, out var page) && (page.Scheme == Uri.UriSchemeHttps || page.Scheme == Uri.UriSchemeHttp);
            if (answer.ResultCode != 0 || !pageValid)
            {
                AppLogger.LogWarning(logger, null, DonorLogMessages.MattMoneyRefused, nameof(MattMoneySetting.AccessTokenPath), request.OrganizationId, answer.ResultCode, answer.ResultDetail);
                return new PaymentGatewayResult { PaymentStatusId = (int)PaymentStatus.Rejected, FailedReason = DonorMessages.PaymentProviderUnavailable };
            }

            return new PaymentGatewayResult { PaymentStatusId = (int)PaymentStatus.Pending, RedirectUrl = answer.ProfileUrl };
        }

        /// <summary>
        /// Opens the hosted page to add or change the donor's saved account: MMAccessToken with PaymentId 0, Amount 0 and IsRecurring.
        /// </summary>
        /// <remarks>
        /// Purpose: Account set-up (legacy add-mmaccount-info).
        /// Business Logic: As StartPaymentAsync with DonationId 0, so the caller must be an accepted member of the organisation (the key is read
        /// with CallerMustBeMember); the answer's RedirectUrl is the page, or the refusal is Rejected with its reason.
        /// Response Details: A PaymentGatewayResult.
        /// </remarks>
        /// <param name="request">The organisation and the payer (DonationId 0, Amount 0).</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>The provider's answer.</returns>
        public Task<PaymentGatewayResult> StartAccountSetupAsync(PaymentRequestDTO request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            request.DonationId = 0;
            request.Amount = 0;
            request.IsRecurring = true;
            return StartPaymentAsync(request, cancellationToken);
        }

        /// <summary>
        /// Charges the donor's saved account: MMAutoPayment with the donation and the amount (idempotent per OrgKey and PaymentId at MattMoney).
        /// </summary>
        /// <remarks>
        /// Purpose: Wishlist Pay and the automatic instalments of the daily job (legacy MMAutoPayment).
        /// Business Logic: No MattMoney id -> Rejected "Set Up Your Payment Account Before Paying."; no usable OrgKey -> Rejected "Online Payment Is
        /// Not Available For This Organization."; both without a call. ResultCode 0 for our PaymentId -> the answered status (0, 1, 2 or 3; any
        /// other value is taken as Processing, the callback then moves it) with RefId as the reference; ResultCode 1 -> Rejected "Declined By The
        /// Payment Provider." (ResultDetail logged); ResultCode 2, another PaymentId or a non-success HTTP status throws (nothing is applied; the
        /// job retries the next day and MattMoney answers the first result again).
        /// Response Details: A PaymentGatewayResult.
        /// </remarks>
        /// <param name="request">The donation, the amount and the provider ids.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>The provider's answer.</returns>
        public async Task<PaymentGatewayResult> ChargeStoredMethodAsync(PaymentRequestDTO request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            if (request.ProviderUserId is null or <= 0)
            {
                return new PaymentGatewayResult { PaymentStatusId = (int)PaymentStatus.Rejected, FailedReason = DonorMessages.PaymentAccountRequired };
            }

            var setting = mattMoney.Value;
            var key = await providers.GetOrganizationKeyAsync(new PaymentOrganizationKeyQueryDTO { OrganizationId = request.OrganizationId, EncryptionKey = setting.OrgKeyEncryptionKey });
            if (key is null || string.IsNullOrEmpty(key.OrgKey))
            {
                AppLogger.LogWarning(logger, null, DonorLogMessages.MattMoneyKeyMissing, request.OrganizationId);
                return new PaymentGatewayResult { PaymentStatusId = (int)PaymentStatus.Rejected, FailedReason = DonorMessages.PaymentNotAvailable };
            }

            var body = new MattMoneyAutoPaymentDTO { OrgKey = key.OrgKey, AppKey = setting.AppKey, MMUserId = request.ProviderUserId.Value, PaymentId = request.DonationId, PaymentAmount = request.Amount };
            using var response = await httpClient.PostAsJsonAsync(MattMoneySetting.AutoPaymentPath, body, Json, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                AppLogger.LogError(logger, null, DonorLogMessages.MattMoneyCallFailed, nameof(MattMoneySetting.AutoPaymentPath), request.OrganizationId, (int)response.StatusCode);
                throw new HttpRequestException(DonorMessages.PaymentProviderUnavailable, null, response.StatusCode);
            }

            var answer = await response.Content.ReadFromJsonAsync<MattMoneyAutoPaymentResult>(Json, cancellationToken) ?? new MattMoneyAutoPaymentResult { ResultCode = PaymentLimits.ResultCodeMax };
            if (answer.ResultCode == PaymentLimits.ResultCodeDeclined)
            {
                AppLogger.LogWarning(logger, null, DonorLogMessages.MattMoneyRefused, nameof(MattMoneySetting.AutoPaymentPath), request.OrganizationId, answer.ResultCode, answer.ResultDetail);
                return new PaymentGatewayResult { PaymentStatusId = (int)PaymentStatus.Rejected, ProviderReference = answer.RefId?.Trim() ?? string.Empty, FailedReason = DonorMessages.PaymentDeclinedReason };
            }

            if (answer.ResultCode != 0 || answer.PaymentId != request.DonationId)
            {
                AppLogger.LogError(logger, null, DonorLogMessages.MattMoneyRefused, nameof(MattMoneySetting.AutoPaymentPath), request.OrganizationId, answer.ResultCode, answer.ResultDetail);
                throw new InvalidOperationException(DonorMessages.PaymentProviderUnavailable);
            }

            int status = answer.PaymentStatus is (int)PaymentStatus.New or (int)PaymentStatus.Processing or (int)PaymentStatus.Rejected or (int)PaymentStatus.Funded ? answer.PaymentStatus : (int)PaymentStatus.Processing;
            return new PaymentGatewayResult { PaymentStatusId = status, ProviderReference = answer.RefId?.Trim() ?? string.Empty, FailedReason = status == (int)PaymentStatus.Rejected ? DonorMessages.PaymentDeclinedReason : null };
        }

        /// <summary>
        /// Verifies the HMAC-SHA256 signature of a MattMoney callback or settings push over its raw body (contract 4, 6).
        /// </summary>
        /// <remarks>
        /// Purpose: Accept only calls signed with the shared callback secret.
        /// Business Logic: False when the secret is shorter than PaymentGatewaySetting.CallbackSecretMinLength, when the signature is not 64
        /// hexadecimal characters, or when it differs from HMAC-SHA256(secret, UTF-8 body); fixed-time comparison. Nothing is logged here.
        /// Response Details: True when the signature is valid.
        /// </remarks>
        /// <param name="signature">The X-Payment-Signature header, or null.</param>
        /// <param name="body">The raw body.</param>
        /// <returns>True when the signature is valid.</returns>
        public bool VerifyCallback(string? signature, string body)
        {
            ArgumentNullException.ThrowIfNull(body);
            string secret = gatewayOptions.Value.CallbackSecret;
            if (string.IsNullOrEmpty(secret) || secret.Length < PaymentGatewaySetting.CallbackSecretMinLength || signature is null || signature.Length != PaymentLimits.SignatureLength || !signature.All(Uri.IsHexDigit))
            {
                return false;
            }

            byte[] expected = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes(body));
            return CryptographicOperations.FixedTimeEquals(expected, Convert.FromHexString(signature));
        }

        /// <summary>
        /// Verifies the signature and the age of a hosted-page return (contract 2).
        /// </summary>
        /// <remarks>
        /// Purpose: The return page of the donor app sends what the browser was redirected with; only a signed, fresh return is used.
        /// Business Logic: False when the secret is too short, when the signature is not 64 hexadecimal characters, when |now - t| is above
        /// PaymentLimits.ReturnMaxAgeSeconds (the injected clock), or when it differs from HMAC-SHA256(secret,
        /// "{t}.{PaymentId}.{PartnerUserId}.{MMUserId}.{ResultCode}.{RefId}.{TotalAmount}") with RefId and TotalAmount as the signed text (empty when absent).
        /// Response Details: True when the return is valid.
        /// </remarks>
        /// <param name="input">The return as read from the address.</param>
        /// <returns>True when the return is valid.</returns>
        public bool VerifyReturn(PaymentReturnDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            string secret = gatewayOptions.Value.CallbackSecret;
            if (string.IsNullOrEmpty(secret) || secret.Length < PaymentGatewaySetting.CallbackSecretMinLength || input.Sig is null || input.Sig.Length != PaymentLimits.SignatureLength || !input.Sig.All(Uri.IsHexDigit) || Math.Abs(clock.GetUtcNow().ToUnixTimeSeconds() - input.T) > PaymentLimits.ReturnMaxAgeSeconds)
            {
                return false;
            }

            string payload = string.Create(CultureInfo.InvariantCulture, $"{input.T}.{input.PaymentId}.{input.PartnerUserId}.{input.MMUserId}.{input.ResultCode}.{input.RefId}.{input.TotalAmount}");
            byte[] expected = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes(payload));
            return CryptographicOperations.FixedTimeEquals(expected, Convert.FromHexString(input.Sig));
        }

        /// <summary>
        /// Registers an organisation with MattMoney: MMUpdateOrgDetails with the AppKey and the platform key header (contract 6).
        /// </summary>
        /// <remarks>
        /// Purpose: The SuperAdmin registration (legacy MMUpdateOrgDetails at the organisation save).
        /// Business Logic: ResultCode 0 with an organisation id above 0 and an OrgKey of 1 to PaymentLimits.OrgKeyMaxLength characters -> registered;
        /// any other answer -> not registered (ResultDetail logged). A non-success HTTP status throws HttpRequestException. MattMoney creates the
        /// organisation pending its own approval; the settings push activates it later.
        /// Response Details: A PaymentRegistrationGatewayResult.
        /// </remarks>
        /// <param name="organization">The organisation's details.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>The provider's answer.</returns>
        public async Task<PaymentRegistrationGatewayResult> RegisterOrganizationAsync(PaymentRegistrationResult organization, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(organization);
            var setting = mattMoney.Value;
            var body = new MattMoneyOrganizationDTO { AppKey = setting.AppKey, PartnerOrganizationId = organization.OrganizationId, OrganizationName = organization.OrganizationName, Address = organization.Address, City = organization.City, State = organization.State, Zip = organization.Zip, Email = organization.Email, Phone = organization.Phone };
            using var message = new HttpRequestMessage(HttpMethod.Post, MattMoneySetting.UpdateOrgDetailsPath) { Content = JsonContent.Create(body, options: Json) };
            message.Headers.Add(MattMoneySetting.PlatformKeyHeader, setting.PlatformKey);
            using var response = await httpClient.SendAsync(message, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                AppLogger.LogError(logger, null, DonorLogMessages.MattMoneyCallFailed, nameof(MattMoneySetting.UpdateOrgDetailsPath), organization.OrganizationId, (int)response.StatusCode);
                throw new HttpRequestException(DonorMessages.PaymentProviderUnavailable, null, response.StatusCode);
            }

            var answer = await response.Content.ReadFromJsonAsync<MattMoneyOrganizationResult>(Json, cancellationToken) ?? new MattMoneyOrganizationResult { ResultCode = PaymentLimits.ResultCodeMax };
            if (answer.ResultCode != 0 || answer.MMOrganizationId <= 0 || string.IsNullOrWhiteSpace(answer.OrgKey) || answer.OrgKey.Length > PaymentLimits.OrgKeyMaxLength)
            {
                AppLogger.LogWarning(logger, null, DonorLogMessages.MattMoneyRefused, nameof(MattMoneySetting.UpdateOrgDetailsPath), organization.OrganizationId, answer.ResultCode, answer.ResultDetail);
                return new PaymentRegistrationGatewayResult();
            }

            return new PaymentRegistrationGatewayResult { IsRegistered = true, ProviderOrganizationId = answer.MMOrganizationId, OrgKey = answer.OrgKey };
        }
    }
}
