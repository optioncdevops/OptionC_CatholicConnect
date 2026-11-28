namespace CatholicConnect.Payments.Gateway
{
    /// <summary>
    /// The fake implementation of <see cref="IPaymentGateway"/> for tests, end-to-end runs and Development (StorePayment:Provider = Fake). It never calls a provider and moves no
    /// money. Its answers are deterministic and set by StorePayment:Fake (StartOutcome, RefundOutcome, StatusOutcome, HostedPageUrl). The payment reference it names is
    /// "FAKE-{PaymentId}" and the refund reference "FAKE-RF-{RefundId}"; the hosted page it answers does not exist, because an end-to-end run plays the provider itself by sending
    /// signed callbacks (paid, failed, repeated, late) to the callback endpoint.
    /// </summary>
    /// <param name="options">The payment gateway settings (the fake controls).</param>
    /// <param name="clock">The clock of the page expiry.</param>
    public class FakePaymentGateway(IOptions<PaymentGatewaySetting> options, TimeProvider clock): IPaymentGateway
    {
        /// <summary>The prefix of the payment references the fake names.</summary>
        public const string ReferencePrefix = "FAKE-";

        /// <summary>The prefix of the refund references the fake names.</summary>
        public const string RefundReferencePrefix = "FAKE-RF-";

        /// <summary>Gets the name of the provider.</summary>
        public string ProviderName => PaymentGatewaySetting.FakeProvider;

        /// <summary>Gets a value indicating whether the fake refunds: true unless StorePayment:Fake:RefundOutcome is None.</summary>
        public bool SupportsRefund => !string.Equals(options.Value.Fake.RefundOutcome, FakeGatewaySetting.RefundNone, StringComparison.OrdinalIgnoreCase);

        /// <summary>Gets a value indicating whether the fake answers a status: true unless StorePayment:Fake:StatusOutcome is Unknown.</summary>
        public bool SupportsStatusInquiry => !string.Equals(options.Value.Fake.StatusOutcome, FakeGatewaySetting.StatusUnknown, StringComparison.OrdinalIgnoreCase);

        /// <summary>
        /// Starts a checkout: answers the configured outcome.
        /// </summary>
        /// <remarks>
        /// Purpose: Let the start flow run end to end without a provider.
        /// Business Logic: StartOutcome Ok opens a fake page "{HostedPageUrl}?paymentId={PaymentId}" valid for 30 minutes with the reference FAKE-{PaymentId}; Refused and Unavailable answer those outcomes.
        /// Response Details: The configured answer.
        /// </remarks>
        /// <param name="request">The payment.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>The configured answer.</returns>
        public Task<PaymentCheckoutResult> StartCheckoutAsync(PaymentCheckoutRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            cancellationToken.ThrowIfCancellationRequested();
            var fake = options.Value.Fake;
            if (string.Equals(fake.StartOutcome, FakeGatewaySetting.StartRefused, StringComparison.OrdinalIgnoreCase))
            {
                return Task.FromResult(new PaymentCheckoutResult { Outcome = PaymentCheckoutOutcome.Refused });
            }

            if (string.Equals(fake.StartOutcome, FakeGatewaySetting.StartUnavailable, StringComparison.OrdinalIgnoreCase))
            {
                return Task.FromResult(new PaymentCheckoutResult { Outcome = PaymentCheckoutOutcome.Unavailable });
            }

            string page = string.Create(CultureInfo.InvariantCulture, $"{fake.HostedPageUrl}?paymentId={request.PaymentId}");
            return Task.FromResult(new PaymentCheckoutResult
            {
                Outcome = PaymentCheckoutOutcome.Opened,
                ProfileUrl = page,
                GatewayReference = string.Create(CultureInfo.InvariantCulture, $"{ReferencePrefix}{request.PaymentId}"),
                PageExpiresAt = clock.GetUtcNow().UtcDateTime.AddMinutes(PaymentLimits.HostedPageMinutes)
            });
        }

        /// <summary>
        /// Answers the configured status of a payment.
        /// </summary>
        /// <remarks>
        /// Purpose: Test the confirmation of a payment whose callback is late.
        /// Business Logic: StatusOutcome Processing, Funded or Rejected answers that status with the reference FAKE-{PaymentId}; anything else answers Unknown.
        /// Response Details: The configured answer.
        /// </remarks>
        /// <param name="request">The payment.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>The configured answer.</returns>
        public Task<PaymentStatusResult> GetStatusAsync(PaymentStatusRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            cancellationToken.ThrowIfCancellationRequested();
            string outcome = options.Value.Fake.StatusOutcome;
            PaymentGatewayStatus? status = null;
            if (string.Equals(outcome, FakeGatewaySetting.StatusProcessing, StringComparison.OrdinalIgnoreCase))
            {
                status = PaymentGatewayStatus.Processing;
            }
            else if (string.Equals(outcome, FakeGatewaySetting.StatusFunded, StringComparison.OrdinalIgnoreCase))
            {
                status = PaymentGatewayStatus.Funded;
            }
            else if (string.Equals(outcome, FakeGatewaySetting.StatusRejected, StringComparison.OrdinalIgnoreCase))
            {
                status = PaymentGatewayStatus.Rejected;
            }

            return Task.FromResult(status is null
                ? new PaymentStatusResult { Outcome = PaymentStatusOutcome.Unknown }
                : new PaymentStatusResult { Outcome = PaymentStatusOutcome.Known, Status = status, GatewayReference = string.Create(CultureInfo.InvariantCulture, $"{ReferencePrefix}{request.PaymentId}") });
        }

        /// <summary>
        /// Answers the configured outcome of a refund.
        /// </summary>
        /// <remarks>
        /// Purpose: Test the refund flow: done, declined, provider unavailable and no refund call.
        /// Business Logic: RefundOutcome Done answers Done with the reference FAKE-RF-{RefundId}; Declined, Unavailable and None answer Declined, Unavailable and Unsupported.
        /// Response Details: The configured answer.
        /// </remarks>
        /// <param name="request">The refund.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>The configured answer.</returns>
        public Task<PaymentRefundResult> RefundAsync(PaymentRefundRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            cancellationToken.ThrowIfCancellationRequested();
            string outcome = options.Value.Fake.RefundOutcome;
            if (string.Equals(outcome, FakeGatewaySetting.RefundDeclined, StringComparison.OrdinalIgnoreCase))
            {
                return Task.FromResult(new PaymentRefundResult { Outcome = PaymentRefundOutcome.Declined });
            }

            if (string.Equals(outcome, FakeGatewaySetting.RefundUnavailable, StringComparison.OrdinalIgnoreCase))
            {
                return Task.FromResult(new PaymentRefundResult { Outcome = PaymentRefundOutcome.Unavailable });
            }

            if (string.Equals(outcome, FakeGatewaySetting.RefundNone, StringComparison.OrdinalIgnoreCase))
            {
                return Task.FromResult(new PaymentRefundResult { Outcome = PaymentRefundOutcome.Unsupported });
            }

            return Task.FromResult(new PaymentRefundResult { Outcome = PaymentRefundOutcome.Done, GatewayRefundReference = string.Create(CultureInfo.InvariantCulture, $"{RefundReferencePrefix}{request.RefundId}") });
        }
    }
}
