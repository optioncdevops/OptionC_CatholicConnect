namespace CatholicConnect.Payments.Tests
{
    /// <summary>
    /// Tests for <see cref="PaymentSignatureVerifier"/>: a valid callback signature, a bad signature, a tampered body, a wrong or short secret, a malformed signature, and the
    /// hosted-page return with its age limit (a replayed old return is refused).
    /// </summary>
    public class PaymentSignatureVerifierTests
    {
        private const string Secret = "unit-test-callback-secret-0123456789-abcdef";

        private sealed class FixedClock(DateTimeOffset now): TimeProvider
        {
            /// <summary>Gets the fixed time.</summary>
            /// <returns>The fixed time.</returns>
            public override DateTimeOffset GetUtcNow()
            {
                return now;
            }
        }

        /// <summary>Creates the verifier with a secret and a clock.</summary>
        /// <param name="secret">The callback secret.</param>
        /// <param name="now">The clock time.</param>
        /// <returns>The verifier.</returns>
        private static PaymentSignatureVerifier Create(string secret, DateTimeOffset? now = null)
        {
            return new PaymentSignatureVerifier(Options.Create(new PaymentGatewaySetting { CallbackSecret = secret }), new FixedClock(now ?? DateTimeOffset.UtcNow));
        }

        /// <summary>A body signed with the secret is accepted, whatever the case of the hex.</summary>
        [Fact]
        public void VerifyCallback_ValidSignature_IsAccepted()
        {
            const string body = "{\"providerReference\":\"R1\",\"paymentId\":7,\"paymentStatusId\":3}";
            string signature = PaymentSignatureVerifier.Sign(Secret, body);

            Assert.Equal(PaymentLimits.SignatureLength, signature.Length);
            Assert.True(Create(Secret).VerifyCallback(signature, body));
            Assert.True(Create(Secret).VerifyCallback(signature.ToUpperInvariant(), body));
        }

        /// <summary>A body changed after signing, a signature of another secret, a missing, short or non-hex signature and a short secret are all refused.</summary>
        [Fact]
        public void VerifyCallback_TamperedOrBad_IsRefused()
        {
            const string body = "{\"paymentId\":7,\"paymentStatusId\":3}";
            string signature = PaymentSignatureVerifier.Sign(Secret, body);
            var verifier = Create(Secret);

            Assert.False(verifier.VerifyCallback(signature, body.Replace("7", "8", StringComparison.Ordinal)));
            Assert.False(verifier.VerifyCallback(PaymentSignatureVerifier.Sign(Secret + "x", body), body));
            Assert.False(verifier.VerifyCallback(null, body));
            Assert.False(verifier.VerifyCallback(signature[..10], body));
            Assert.False(verifier.VerifyCallback(new string('z', PaymentLimits.SignatureLength), body));
            Assert.False(Create("short").VerifyCallback(PaymentSignatureVerifier.Sign("short", body), body));
            Assert.False(Create(string.Empty).VerifyCallback(PaymentSignatureVerifier.Sign(string.Empty, body), body));
        }

        /// <summary>A signed return inside the age limit is accepted; one older than 300 seconds (a replay) or in the far future is refused; a changed field is refused.</summary>
        [Fact]
        public void VerifyReturn_AgeAndTamper()
        {
            var now = new DateTimeOffset(2026, 11, 27, 10, 0, 0, TimeSpan.Zero);
            var data = new PaymentReturnData { T = now.ToUnixTimeSeconds() - 10, PaymentId = 7, PartnerUserId = 3, MMUserId = 5, ResultCode = 0, RefId = "R1", TotalAmount = "12.50" };
            data.Signature = PaymentSignatureVerifier.Sign(Secret, $"{data.T}.7.3.5.0.R1.12.50");
            var verifier = Create(Secret, now);

            Assert.True(verifier.VerifyReturn(data));

            data.TotalAmount = "1.50";
            Assert.False(verifier.VerifyReturn(data));

            data.TotalAmount = "12.50";
            Assert.True(verifier.VerifyReturn(data));
            Assert.False(Create(Secret, now.AddSeconds(PaymentLimits.ReturnMaxAgeSeconds + 60)).VerifyReturn(data));
            Assert.False(Create(Secret, now.AddHours(-1)).VerifyReturn(data));
        }
    }
}
