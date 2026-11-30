namespace CatholicConnect.Payments.Security
{
    /// <summary>
    /// Checks the signatures of the payment provider: the callback (HMAC-SHA256 of the raw body) and the hosted-page return (HMAC-SHA256 of its signed fields, with an age limit).
    /// </summary>
    public interface IPaymentSignatureVerifier
    {
        /// <summary>
        /// Verifies the signature of a provider callback over its raw body.
        /// </summary>
        /// <remarks>
        /// Purpose: Accept only callbacks signed with the shared callback secret.
        /// Business Logic: False when the secret is empty or shorter than the minimum, the signature is not 64 hexadecimal characters, or it differs from HMAC-SHA256(secret, UTF-8 body); the comparison takes the same time whatever the difference.
        /// Response Details: True when the signature is valid.
        /// </remarks>
        /// <param name="signature">The X-Payment-Signature header, or null.</param>
        /// <param name="body">The raw body.</param>
        /// <returns>True when the signature is valid.</returns>
        bool VerifyCallback(string? signature, string body);

        /// <summary>
        /// Verifies the signature and the age of a hosted-page return.
        /// </summary>
        /// <remarks>
        /// Purpose: Use a return only when it is signed and fresh; even then it is a hint, never proof of payment.
        /// Business Logic: False when the secret is too short, the signature is not 64 hexadecimal characters, the time is more than 300 seconds from the server clock, or the signature differs from HMAC-SHA256(secret, "{t}.{PaymentId}.{PartnerUserId}.{MMUserId}.{ResultCode}.{RefId}.{TotalAmount}").
        /// Response Details: True when the return is valid.
        /// </remarks>
        /// <param name="data">The return as read from the address.</param>
        /// <returns>True when the return is valid.</returns>
        bool VerifyReturn(PaymentReturnData data);
    }

    /// <summary>
    /// The implementation of <see cref="IPaymentSignatureVerifier"/> over the callback secret of the payment settings. Nothing is logged here: neither the body nor the signature.
    /// </summary>
    /// <param name="options">The payment gateway settings (the callback secret).</param>
    /// <param name="clock">The clock of the age of a return.</param>
    public class PaymentSignatureVerifier(IOptions<PaymentGatewaySetting> options, TimeProvider clock): IPaymentSignatureVerifier
    {
        /// <summary>
        /// Computes the hex HMAC-SHA256 of a text under a secret (the way the provider signs; used by the tests and by tools that play the provider).
        /// </summary>
        /// <param name="secret">The secret.</param>
        /// <param name="payload">The signed text.</param>
        /// <returns>The 64-character lower-case hex signature.</returns>
        public static string Sign(string secret, string payload)
        {
            ArgumentNullException.ThrowIfNull(secret);
            ArgumentNullException.ThrowIfNull(payload);
            return Convert.ToHexStringLower(HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes(payload)));
        }

        /// <summary>
        /// Verifies the signature of a provider callback over its raw body (HMAC-SHA256, fixed-time comparison).
        /// </summary>
        /// <remarks>
        /// Purpose: Accept only callbacks signed with the shared callback secret.
        /// Business Logic: See <see cref="IPaymentSignatureVerifier.VerifyCallback"/>; a body that is not signed with the configured secret, or was changed after signing, fails.
        /// Response Details: True when the signature is valid.
        /// </remarks>
        /// <param name="signature">The X-Payment-Signature header, or null.</param>
        /// <param name="body">The raw body.</param>
        /// <returns>True when the signature is valid.</returns>
        public bool VerifyCallback(string? signature, string body)
        {
            ArgumentNullException.ThrowIfNull(body);
            string secret = options.Value.CallbackSecret;
            if (string.IsNullOrEmpty(secret) || secret.Length < PaymentLimits.CallbackSecretMinLength || signature is null || signature.Length != PaymentLimits.SignatureLength || !signature.All(Uri.IsHexDigit))
            {
                return false;
            }

            byte[] expected = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes(body));
            return CryptographicOperations.FixedTimeEquals(expected, Convert.FromHexString(signature));
        }

        /// <summary>
        /// Verifies the signature and the age of a hosted-page return.
        /// </summary>
        /// <remarks>
        /// Purpose: Use a return only when it is signed and fresh.
        /// Business Logic: See <see cref="IPaymentSignatureVerifier.VerifyReturn"/>; the age is measured against the injected clock.
        /// Response Details: True when the return is valid.
        /// </remarks>
        /// <param name="data">The return as read from the address.</param>
        /// <returns>True when the return is valid.</returns>
        public bool VerifyReturn(PaymentReturnData data)
        {
            ArgumentNullException.ThrowIfNull(data);
            string secret = options.Value.CallbackSecret;
            if (string.IsNullOrEmpty(secret) || secret.Length < PaymentLimits.CallbackSecretMinLength || data.Signature is null || data.Signature.Length != PaymentLimits.SignatureLength || !data.Signature.All(Uri.IsHexDigit) || Math.Abs(clock.GetUtcNow().ToUnixTimeSeconds() - data.T) > PaymentLimits.ReturnMaxAgeSeconds)
            {
                return false;
            }

            string payload = string.Create(CultureInfo.InvariantCulture, $"{data.T}.{data.PaymentId}.{data.PartnerUserId}.{data.MMUserId}.{data.ResultCode}.{data.RefId}.{data.TotalAmount}");
            byte[] expected = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes(payload));
            return CryptographicOperations.FixedTimeEquals(expected, Convert.FromHexString(data.Signature));
        }
    }
}
