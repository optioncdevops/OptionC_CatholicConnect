namespace CatholicConnect.Payments.Gateway
{
    /// <summary>
    /// The MattMoney implementation of <see cref="IPaymentGateway"/>, selected by StorePayment:Provider = MattMoney. A typed HttpClient (base address MattMoney:BaseUrl, timeout
    /// MattMoney:TimeoutSeconds) calls MMAccessToken server to server with the parish's merchant key and the product's AppKey, and answers the single-use hosted page address. What
    /// the Donor contract settled is built; MattMoney has no refund call and no status inquiry in that contract, so both are marked unsupported here (a refund is then made by hand in
    /// the MattMoney admin and closed in the store) until MattMoney confirms them. No key, token, page address, name, e-mail, body or processor text is ever logged.
    /// </summary>
    /// <param name="httpClient">The typed client of the MattMoney PaymentGateway host.</param>
    /// <param name="mattMoney">The MattMoney settings.</param>
    /// <param name="clock">The clock of the page expiry.</param>
    /// <param name="logger">The logger.</param>
    public class MattMoneyPaymentGateway(HttpClient httpClient, IOptions<MattMoneyGatewaySetting> mattMoney, TimeProvider clock, ILogger<MattMoneyPaymentGateway> logger): IPaymentGateway
    {
        /// <summary>The JSON shape of the partner calls: the PascalCase names of the contract, case-insensitive answers.</summary>
        public static readonly JsonSerializerOptions Json = new() { PropertyNamingPolicy = null, PropertyNameCaseInsensitive = true };

        /// <summary>Gets the name of the provider.</summary>
        public string ProviderName => PaymentGatewaySetting.MattMoneyProvider;

        /// <summary>Gets a value indicating whether the gateway refunds by itself: false, the MattMoney contract has no refund call [assumption to confirm with MattMoney].</summary>
        public bool SupportsRefund => false;

        /// <summary>Gets a value indicating whether the gateway answers a status: false, the MattMoney contract has no status inquiry [assumption to confirm with MattMoney].</summary>
        public bool SupportsStatusInquiry => false;

        /// <summary>
        /// Opens the hosted page: MMAccessToken with the merchant key, the amount and the payer.
        /// </summary>
        /// <remarks>
        /// Purpose: Start the checkout of an order at MattMoney.
        /// Business Logic: ResultCode 0 with an absolute http(s) ProfileUrl opens the page (the final status comes from the signed callback); the page expires at ExpiresOn or in 30 minutes; any other answer is Refused (the result code is logged, never the provider text); a transport failure or a non-success HTTP status is Unavailable.
        /// Response Details: A PaymentCheckoutResult.
        /// </remarks>
        /// <param name="request">The merchant, the payment, the amount and the payer.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>The answer of MattMoney.</returns>
        public async Task<PaymentCheckoutResult> StartCheckoutAsync(PaymentCheckoutRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            var body = new MattMoneyAccessTokenBody
            {
                OrgKey = request.OrgKey,
                AppKey = mattMoney.Value.AppKey,
                PaymentId = request.PaymentId,
                PartnerUserId = request.PartnerUserId,
                MMUserId = 0,
                Amount = request.Amount,
                IsRecurring = false,
                IsChangeAccount = false,
                RedirectUrl = request.ReturnUrl,
                Email = request.Email ?? string.Empty,
                FirstName = request.FirstName ?? string.Empty,
                LastName = request.LastName ?? string.Empty
            };

            try
            {
                using var response = await httpClient.PostAsJsonAsync(MattMoneyGatewaySetting.AccessTokenPath, body, Json, cancellationToken);
                if (!response.IsSuccessStatusCode)
                {
                    AppLogger.LogError(logger, null, PaymentLogMessages.ProviderCallFailed, nameof(MattMoneyGatewaySetting.AccessTokenPath), (int)response.StatusCode);
                    return new PaymentCheckoutResult { Outcome = PaymentCheckoutOutcome.Unavailable };
                }

                var answer = await response.Content.ReadFromJsonAsync<MattMoneyAccessTokenAnswer>(Json, cancellationToken) ?? new MattMoneyAccessTokenAnswer { ResultCode = PaymentLimits.ResultCodeUnreadable };
                bool pageValid = Uri.TryCreate(answer.ProfileUrl, UriKind.Absolute, out var page) && (page.Scheme == Uri.UriSchemeHttps || page.Scheme == Uri.UriSchemeHttp);
                if (answer.ResultCode != PaymentLimits.ResultCodeAccepted || !pageValid)
                {
                    AppLogger.LogWarning(logger, null, PaymentLogMessages.ProviderRefused, nameof(MattMoneyGatewaySetting.AccessTokenPath), answer.ResultCode);
                    return new PaymentCheckoutResult { Outcome = PaymentCheckoutOutcome.Refused };
                }

                return new PaymentCheckoutResult
                {
                    Outcome = PaymentCheckoutOutcome.Opened,
                    ProfileUrl = answer.ProfileUrl,
                    PageExpiresAt = answer.ExpiresOn is { } expires && expires > clock.GetUtcNow().UtcDateTime ? expires : clock.GetUtcNow().UtcDateTime.AddMinutes(PaymentLimits.HostedPageMinutes)
                };
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException or NotSupportedException)
            {
                AppLogger.LogError(logger, ex, PaymentLogMessages.ProviderCallFailed, nameof(MattMoneyGatewaySetting.AccessTokenPath), 0);
                return new PaymentCheckoutResult { Outcome = PaymentCheckoutOutcome.Unavailable };
            }
        }

        /// <summary>
        /// Has no status inquiry: answers Unknown.
        /// </summary>
        /// <remarks>
        /// Purpose: Satisfy the seam; the callback is the only confirmation until MattMoney offers a status call.
        /// Business Logic: No call is made.
        /// Response Details: Unknown.
        /// </remarks>
        /// <param name="request">The payment (not used).</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>Unknown.</returns>
        public Task<PaymentStatusResult> GetStatusAsync(PaymentStatusRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(new PaymentStatusResult { Outcome = PaymentStatusOutcome.Unknown });
        }

        /// <summary>
        /// Has no refund call: answers Unsupported so the refund is made by hand and closed in the store.
        /// </summary>
        /// <remarks>
        /// Purpose: Satisfy the seam; the design handles a gateway without a refund API as Manual Pending.
        /// Business Logic: No call is made.
        /// Response Details: Unsupported.
        /// </remarks>
        /// <param name="request">The refund (not used).</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>Unsupported.</returns>
        public Task<PaymentRefundResult> RefundAsync(PaymentRefundRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(new PaymentRefundResult { Outcome = PaymentRefundOutcome.Unsupported });
        }
    }
}
