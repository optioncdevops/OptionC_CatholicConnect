namespace CatholicConnect.Donor.Application.Services.Payment
{
    /// <summary>
    /// The stub implementation of IPaymentGateway, registered when MattMoney:Enabled is false (tests, e2e, Development). It never calls a provider
    /// and never sees money move: CanPay answers PaymentGateway:Stub:Ready, any non-empty OrgKey is accepted, every account is stored with a
    /// generated token, every sale answers PaymentGateway:Stub:Outcome (Funded, or Rejected with a fixed reason) with generated references, and
    /// every void or refund succeeds. References start with "STUB-" so a stub payment is never mistaken for a real one.
    /// </summary>
    /// <param name="options">The PaymentGateway settings.</param>
    public class StubPaymentGateway(IOptions<PaymentGatewaySetting> options): IPaymentGateway
    {
        /// <summary>The prefix of the references and tokens the stub generates.</summary>
        public const string ReferencePrefix = "STUB-";

        /// <summary>The message of a stub void or refund (MattMoney's wording).</summary>
        public const string ReversalDone = "Done By The Stub.";

        /// <summary>
        /// Tells whether the organisation given to can take payments: the stub answers the configured PaymentGateway:Stub:Ready.
        /// </summary>
        /// <remarks>
        /// Purpose: Enable Pay without a provider.
        /// Business Logic: The set-up is not read by the stub.
        /// Response Details: PaymentGateway:Stub:Ready (true by default).
        /// </remarks>
        /// <param name="setup">The provider set-up of the organisation.</param>
        /// <returns>The configured value.</returns>
        public bool CanPay(PaymentSetupResult setup)
        {
            ArgumentNullException.ThrowIfNull(setup);
            return options.Value.Stub.Ready;
        }

        /// <summary>
        /// Checks an OrgKey: the stub accepts any key that is not empty.
        /// </summary>
        /// <remarks>
        /// Purpose: Payment Settings without a provider.
        /// Business Logic: True for a non-empty key.
        /// Response Details: True when the key is accepted.
        /// </remarks>
        /// <param name="orgKey">The OrgKey entered.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>True for a non-empty key.</returns>
        public Task<bool> CheckOrganizationKeyAsync(string orgKey, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(!string.IsNullOrWhiteSpace(orgKey));
        }

        /// <summary>
        /// Stores a card or bank account: the stub answers a generated token and no secondary token.
        /// </summary>
        /// <remarks>
        /// Purpose: Add a payment method without a provider.
        /// Business Logic: Always created; the token is "STUB-" and 20 hexadecimal characters (25, MattMoney's longest).
        /// Response Details: A created PaymentAccountGatewayResult.
        /// </remarks>
        /// <param name="request">The card or bank account as typed.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>The generated token.</returns>
        public Task<PaymentAccountGatewayResult> CreateAccountAsync(PaymentAccountRequestDTO request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(new PaymentAccountGatewayResult { IsCreated = true, Token = ReferencePrefix + Guid.NewGuid().ToString("N")[..(PaymentLimits.TokenMaxLength - ReferencePrefix.Length)] });
        }

        /// <summary>
        /// Charges a stored method: the stub answers at once with the configured outcome.
        /// </summary>
        /// <remarks>
        /// Purpose: Let the save flows run end to end without a provider.
        /// Business Logic: Rejected (2) with the reason "Declined By The Payment Provider." when PaymentGateway:Stub:Outcome is Rejected, else Funded
        /// (3); a new reference "STUB-" + 32 hexadecimal characters and a fuze id.
        /// Response Details: A PaymentGatewayResult.
        /// </remarks>
        /// <param name="request">The donation, the amount, the organisation and the stored method.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>The configured answer.</returns>
        public Task<PaymentGatewayResult> ChargeAsync(PaymentChargeDTO request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            cancellationToken.ThrowIfCancellationRequested();
            bool rejected = string.Equals(options.Value.Stub.Outcome, PaymentGatewayStubSetting.RejectedOutcome, StringComparison.OrdinalIgnoreCase);
            return Task.FromResult(new PaymentGatewayResult { PaymentStatusId = (int)(rejected ? PaymentStatus.Rejected : PaymentStatus.Funded), ProviderReference = ReferencePrefix + Guid.NewGuid().ToString("N"), ProviderFuzeId = request.DonationId, FailedReason = rejected ? DonorMessages.StubPaymentRejected : null });
        }

        /// <summary>
        /// Voids or refunds a sale: the stub always succeeds.
        /// </summary>
        /// <remarks>
        /// Purpose: The Void and Refund of an Admin without a provider.
        /// Business Logic: statusCode 0 with a new "STUB-" reference and the donation id as the fuze id.
        /// Response Details: A PaymentReversalGatewayResult.
        /// </remarks>
        /// <param name="request">The kind and the donation.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>The answer.</returns>
        public Task<PaymentReversalGatewayResult> ReverseAsync(PaymentReversalRequestDTO request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(new PaymentReversalGatewayResult { StatusCode = PaymentLimits.ResultCodeApproved, StatusMessage = ReversalDone, ProviderReference = ReferencePrefix + Guid.NewGuid().ToString("N"), ProviderFuzeId = request.Source.DonationId });
        }
    }
}
