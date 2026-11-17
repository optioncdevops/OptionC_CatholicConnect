namespace CatholicConnect.Donor.Application.Services.Payment
{
    /// <summary>
    /// The stub implementation of IPaymentGateway, the only one until the MattMoney step (PHASE.md 2.1). It never calls a provider: CanPay answers
    /// PaymentGateway:Stub:Ready, every payment answers PaymentGateway:Stub:Outcome (Funded, or Rejected with a fixed reason) with a generated
    /// reference and no redirect, and a callback is accepted only with the HMAC-SHA256 of its raw body under PaymentGateway:CallbackSecret (at
    /// least 32 characters; an empty or shorter secret refuses every callback).
    /// </summary>
    /// <param name="options">The PaymentGateway settings.</param>
    public class StubPaymentGateway(IOptions<PaymentGatewaySetting> options): IPaymentGateway
    {
        /// <summary>The prefix of the references the stub generates.</summary>
        public const string ReferencePrefix = "STUB-";

        /// <summary>
        /// Tells whether the organisation given to can take the payment: the stub answers the configured PaymentGateway:Stub:Ready.
        /// </summary>
        /// <remarks>
        /// Purpose: Enable Pay on Make Donation while no provider is integrated.
        /// Business Logic: The set-up is not read by the stub (the MattMoney implementation will decide from it).
        /// Response Details: PaymentGateway:Stub:Ready (true by default).
        /// </remarks>
        /// <param name="setup">The provider set-up of the organisation and the donor's provider account.</param>
        /// <returns>The configured value.</returns>
        public bool CanPay(PaymentSetupResult setup)
        {
            ArgumentNullException.ThrowIfNull(setup);
            return options.Value.Stub.Ready;
        }

        /// <summary>
        /// Starts the payment of a one-time donation: the stub answers at once with the configured outcome.
        /// </summary>
        /// <remarks>
        /// Purpose: Let the save flow run end to end without a provider.
        /// Business Logic: Rejected (2) with the reason "Declined By The Payment Provider." when PaymentGateway:Stub:Outcome is Rejected, else
        /// Funded (3); a new reference "STUB-" + 32 hexadecimal characters; no redirect.
        /// Response Details: A PaymentGatewayResult.
        /// </remarks>
        /// <param name="request">The donation, the amount and the provider ids.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>The configured answer.</returns>
        public Task<PaymentGatewayResult> StartPaymentAsync(PaymentRequestDTO request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            cancellationToken.ThrowIfCancellationRequested();
            bool rejected = string.Equals(options.Value.Stub.Outcome, PaymentGatewayStubSetting.RejectedOutcome, StringComparison.OrdinalIgnoreCase);
            return Task.FromResult(new PaymentGatewayResult { PaymentStatusId = (int)(rejected ? PaymentStatus.Rejected : PaymentStatus.Funded), ProviderReference = ReferencePrefix + Guid.NewGuid().ToString("N"), FailedReason = rejected ? DonorMessages.StubPaymentRejected : null });
        }

        /// <summary>
        /// Charges the donor's stored payment method: the stub answers at once with the configured outcome.
        /// </summary>
        /// <remarks>
        /// Purpose: Wishlist Pay (slice C) without a provider.
        /// Business Logic: The same answer as StartPaymentAsync.
        /// Response Details: A PaymentGatewayResult.
        /// </remarks>
        /// <param name="request">The donation, the amount and the provider ids.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>The configured answer.</returns>
        public Task<PaymentGatewayResult> ChargeStoredMethodAsync(PaymentRequestDTO request, CancellationToken cancellationToken = default)
        {
            return StartPaymentAsync(request, cancellationToken);
        }

        /// <summary>
        /// Verifies the HMAC-SHA256 signature of a callback body.
        /// </summary>
        /// <remarks>
        /// Purpose: Accept only callbacks signed with the shared secret.
        /// Business Logic: False when the secret is shorter than PaymentGatewaySetting.CallbackSecretMinLength (empty in every committed file),
        /// when the signature is not 64 hexadecimal characters, or when it differs from HMAC-SHA256(secret, UTF-8 body); the comparison takes the
        /// same time whatever the bytes. Neither the secret nor the body is logged.
        /// Response Details: True when the signature is valid.
        /// </remarks>
        /// <param name="signature">The signature sent with the callback (hexadecimal), or null.</param>
        /// <param name="body">The raw body of the callback.</param>
        /// <returns>True when the signature is valid.</returns>
        public bool VerifyCallback(string? signature, string body)
        {
            ArgumentNullException.ThrowIfNull(body);
            string secret = options.Value.CallbackSecret;
            if (string.IsNullOrEmpty(secret) || secret.Length < PaymentGatewaySetting.CallbackSecretMinLength || signature is null || signature.Length != PaymentLimits.SignatureLength || !signature.All(Uri.IsHexDigit))
            {
                return false;
            }

            byte[] expected = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes(body));
            return CryptographicOperations.FixedTimeEquals(expected, Convert.FromHexString(signature));
        }
    }
}
