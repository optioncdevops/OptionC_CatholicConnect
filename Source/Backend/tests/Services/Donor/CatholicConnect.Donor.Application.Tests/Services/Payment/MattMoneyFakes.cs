namespace CatholicConnect.Donor.Application.Tests.Services.Payment
{
    /// <summary>
    /// A fake MattMoney host for MattMoneyPaymentGateway: records every request (path, headers, JSON body) and answers the configured status and
    /// body, or, for MMAutoPayment, the first answer of a PaymentId again (MattMoney's idempotency per OrgKey and PaymentId).
    /// </summary>
    public sealed class FakeMattMoneyHandler: HttpMessageHandler
    {
        private readonly Dictionary<string, string> _firstAnswers = [];

        /// <summary>Gets the recorded requests: path, platform key header (or null) and body.</summary>
        public List<(string Path, string? PlatformKey, string Body)> Requests { get; } = [];

        /// <summary>Gets or sets the HTTP status answered.</summary>
        public HttpStatusCode Status { get; set; } = HttpStatusCode.OK;

        /// <summary>Gets or sets the JSON body answered.</summary>
        public string Answer { get; set; } = "{}";

        /// <summary>Gets or sets a value indicating whether an MMAutoPayment repeat answers the first answer of its PaymentId.</summary>
        public bool Idempotent { get; set; } = true;

        /// <summary>Records the request and answers.</summary>
        /// <param name="request">The request.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>The answer.</returns>
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(request);
            string body = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken);
            string path = request.RequestUri!.AbsolutePath.TrimStart('/');
            Requests.Add((path, request.Headers.TryGetValues(MattMoneySetting.PlatformKeyHeader, out var values) ? values.First() : null, body));
            string answer = Answer;
            if (Idempotent && path == MattMoneySetting.AutoPaymentPath)
            {
                string paymentId = JsonDocument.Parse(body).RootElement.GetProperty("PaymentId").GetInt32().ToString(CultureInfo.InvariantCulture);
                answer = _firstAnswers.TryGetValue(paymentId, out string? first) ? first : _firstAnswers[paymentId] = Answer;
            }

            return new HttpResponseMessage(Status) { Content = new StringContent(answer, Encoding.UTF8, "application/json") };
        }
    }

    /// <summary>
    /// A clock fixed at a given instant (the age check of a hosted-page return).
    /// </summary>
    /// <param name="now">The instant.</param>
    public sealed class FixedClock(DateTimeOffset now): TimeProvider
    {
        /// <summary>Answers the fixed instant.</summary>
        /// <returns>The instant.</returns>
        public override DateTimeOffset GetUtcNow()
        {
            return now;
        }
    }
}
