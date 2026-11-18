namespace CatholicConnect.Event.Application.Services.Payment
{
    /// <summary>
    /// The payment gateway of the legacy portal: MattMoney. It does what EMS_ParticipatePaymentController did and nothing more: POST api/MMPayment/MMAccessToken with the
    /// organisation, the amount, the payment identifier, the return address and the card-account flag, read the access token from the answer and build
    /// profile?AccessToken= from it. It never decides whether a payment succeeded.
    /// </summary>
    public sealed class MattMoneyPaymentGateway(HttpClient httpClient, IOptions<MattMoneySetting> setting, IOptions<EventPortalSetting> portal, ILogger<MattMoneyPaymentGateway> logger): IPaymentGateway
    {
        /// <summary>The path of the access token call at MattMoney.</summary>
        private const string TokenPath = "api/MMPayment/MMAccessToken";

        /// <summary>The path of the payment page at MattMoney.</summary>
        private const string ProfilePath = "profile";

        /// <summary>The page of the portal MattMoney sends the participant back to.</summary>
        public const string ReturnPath = "payment-return";

        /// <summary>
        /// Gets a value indicating whether MattMoney (MattMoney:BaseUrl) and the public address of the portal (EventPortal:PublicBaseUrl) are set up.
        /// </summary>
        public bool IsConfigured => setting.Value.IsConfigured && portal.Value.PublicBaseUrl.Length > 0;

        /// <summary>
        /// Gets the access token of a started payment and returns the address of the MattMoney payment page.
        /// </summary>
        /// <remarks>
        /// Purpose: Pay Now of the booking confirmation.
        /// Request Flow: BookingService.StartPaymentAsync() -> MattMoneyPaymentGateway.CreatePaymentUrlAsync() -> MattMoney.
        /// Validation Details: None.
        /// Business Logic: The query carries OrgId (the organisation of the event), Amount (two decimals), Id (the payment), RedirectUrl (the portal's payment-return page)
        /// and IsCCaccountonly=true as the legacy did; MMUserId is 0 because an Event participant has no MattMoney account. A failed call or an answer with no token is logged and
        /// answers null.
        /// Repository Interaction: None.
        /// Response Details: MattMoney profile address with the token, or null.
        /// </remarks>
        /// <param name="start">The started payment.</param>
        /// <returns>The payment page address, or null.</returns>
        public async Task<string?> CreatePaymentUrlAsync(PaymentStartResult start)
        {
            ArgumentNullException.ThrowIfNull(start);
            string redirectUrl = portal.Value.PublicBaseUrl.TrimEnd('/') + "/" + ReturnPath;
            string query = string.Format(CultureInfo.InvariantCulture, "?OrgId={0}&Amount={1}&Id={2}&RedirectUrl={3}&MMUserId=0&IsCCaccountonly=true", start.OrgId, start.Amount.ToString("0.00", CultureInfo.InvariantCulture), start.Result, Uri.EscapeDataString(redirectUrl));
            string? token = null;
            try
            {
                using var response = await httpClient.PostAsync(new Uri(setting.Value.BaseUrl + TokenPath + query), null);
                if (response.IsSuccessStatusCode)
                {
                    var answer = CommonMethods.DeserializeObject<MattMoneyTokenAnswer>(await response.Content.ReadAsStringAsync());
                    token = string.IsNullOrWhiteSpace(answer?.ResultDetail) ? null : answer.ResultDetail;
                }
                else
                {
                    AppLogger.LogWarning(logger, null, EventLogMessages.PaymentTokenRefused, start.Result, (int)response.StatusCode);
                }
            }
            catch (HttpRequestException ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.PaymentTokenFailed, start.Result);
            }

            return token is null ? null : setting.Value.BaseUrl + ProfilePath + "?AccessToken=" + Uri.EscapeDataString(token);
        }
    }

    /// <summary>
    /// The answer of the MattMoney access token call: a result code and, as the result detail, the access token.
    /// </summary>
    public sealed class MattMoneyTokenAnswer
    {
        /// <summary>
        /// Gets or sets the result code of MattMoney.
        /// </summary>
        public int ResultCode { get; set; }

        /// <summary>
        /// Gets or sets the result detail: the access token when the call worked.
        /// </summary>
        public string? ResultDetail { get; set; }
    }
}
