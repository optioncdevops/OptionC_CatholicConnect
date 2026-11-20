namespace CatholicConnect.Donor.Application.Tests.Services.Payment
{
    /// <summary>
    /// Tests of StubPaymentGateway: CanPay from PaymentGateway:Stub:Ready, the configured outcome of a payment (Funded, or Rejected with its fixed
    /// reason) with a new "STUB-" reference and no redirect, and the HMAC-SHA256 callback check (a valid signature in either case, a wrong body,
    /// key or format, no signature, and an empty or short secret).
    /// </summary>
    public class StubPaymentGatewayTests
    {
        private const string Secret = "abcdefghijklmnopqrstuvwxyz0123456789";

        /// <summary>Builds the stub with the given settings.</summary>
        /// <param name="ready">PaymentGateway:Stub:Ready.</param>
        /// <param name="outcome">PaymentGateway:Stub:Outcome.</param>
        /// <param name="secret">PaymentGateway:CallbackSecret.</param>
        /// <returns>The stub.</returns>
        private static StubPaymentGateway Gateway(bool ready = true, string outcome = "Funded", string secret = Secret)
        {
            return new StubPaymentGateway(Options.Create(new PaymentGatewaySetting { Stub = new PaymentGatewayStubSetting { Ready = ready, Outcome = outcome }, CallbackSecret = secret }));
        }

        /// <summary>The HMAC-SHA256 of a body under a key as hexadecimal text.</summary>
        /// <param name="key">The key.</param>
        /// <param name="body">The body.</param>
        /// <returns>The signature.</returns>
        private static string Sign(string key, string body)
        {
            return Convert.ToHexString(HMACSHA256.HashData(Encoding.UTF8.GetBytes(key), Encoding.UTF8.GetBytes(body)));
        }

        /// <summary>The stub charges the saved method when ready, has no account page and registers nothing.</summary>
        /// <param name="ready">The setting.</param>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public async Task AccountMembers_AnswerWithoutAProvider(bool ready)
        {
            var gateway = Gateway(ready);

            var setup = await gateway.StartAccountSetupAsync(new PaymentRequestDTO { OrganizationId = 1040 });
            var registered = await gateway.RegisterOrganizationAsync(new PaymentRegistrationResult { OrganizationId = 1040 });

            Assert.Equal(ready, gateway.CanChargeStoredMethod(new PaymentSetupResult()));
            Assert.Equal((int)PaymentStatus.Pending, setup.PaymentStatusId);
            Assert.Null(setup.RedirectUrl);
            Assert.False(registered.IsRegistered);
        }

        /// <summary>A return signed with the callback secret over "{t}.{PaymentId}.{PartnerUserId}.{MMUserId}.{ResultCode}.{RefId}.{TotalAmount}" (contract v2) and fresh is valid; a changed value, an old time or a short secret is not.</summary>
        [Fact]
        public void VerifyReturn_SignedAndFresh_IsValid()
        {
            long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            var input = new PaymentReturnDTO { PaymentId = 501, PartnerUserId = 1396, MMUserId = 9, ResultCode = 0, RefId = "MM-1", TotalAmount = "10.00", T = now };
            input.Sig = Sign(Secret, string.Create(CultureInfo.InvariantCulture, $"{now}.501.1396.9.0.MM-1.10.00"));
            var changed = new PaymentReturnDTO { PaymentId = 501, PartnerUserId = 1396, MMUserId = 9, ResultCode = 0, RefId = "MM-1", TotalAmount = "99.00", T = now, Sig = input.Sig };
            var old = new PaymentReturnDTO { PaymentId = 501, PartnerUserId = 1396, MMUserId = 9, ResultCode = 0, RefId = "MM-1", TotalAmount = "10.00", T = now - PaymentLimits.ReturnMaxAgeSeconds - 5 };
            old.Sig = Sign(Secret, string.Create(CultureInfo.InvariantCulture, $"{old.T}.501.1396.9.0.MM-1.10.00"));

            Assert.True(Gateway().VerifyReturn(input));
            Assert.False(Gateway().VerifyReturn(changed));
            Assert.False(Gateway().VerifyReturn(old));
            Assert.False(Gateway(secret: "short").VerifyReturn(input));
        }

        /// <summary>The defaults: Stub provider, ready, Funded, no secret.</summary>
        [Fact]
        public void Settings_Defaults()
        {
            var setting = new PaymentGatewaySetting();

            Assert.Equal(PaymentGatewaySetting.StubProvider, setting.Provider);
            Assert.True(setting.Stub.Ready);
            Assert.Equal("Funded", setting.Stub.Outcome);
            Assert.Equal(string.Empty, setting.CallbackSecret);
        }

        /// <summary>CanPay answers PaymentGateway:Stub:Ready whatever the set-up.</summary>
        /// <param name="ready">The setting.</param>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void CanPay_AnswersTheSetting(bool ready)
        {
            Assert.Equal(ready, Gateway(ready).CanPay(new PaymentSetupResult()));
        }

        /// <summary>A payment is Funded by default, with a new reference each time and no redirect.</summary>
        [Fact]
        public async Task StartPaymentAsync_Default_IsFundedWithANewReference()
        {
            var gateway = Gateway();
            var request = new PaymentRequestDTO { DonationId = 501, Amount = 10m, OrganizationId = 1040 };

            var first = await gateway.StartPaymentAsync(request);
            var second = await gateway.ChargeStoredMethodAsync(request);

            Assert.Equal((int)PaymentStatus.Funded, first.PaymentStatusId);
            Assert.StartsWith(StubPaymentGateway.ReferencePrefix, first.ProviderReference, StringComparison.Ordinal);
            Assert.True(first.ProviderReference.Length <= PaymentLimits.ProviderReferenceMaxLength);
            Assert.NotEqual(first.ProviderReference, second.ProviderReference);
            Assert.Null(first.RedirectUrl);
            Assert.Null(first.FailedReason);
            Assert.Equal((int)PaymentStatus.Funded, second.PaymentStatusId);
        }

        /// <summary>Outcome Rejected (any case) answers Rejected with the fixed reason.</summary>
        /// <param name="outcome">The setting.</param>
        [Theory]
        [InlineData("Rejected")]
        [InlineData("rejected")]
        public async Task StartPaymentAsync_Rejected_IsRejectedWithTheReason(string outcome)
        {
            var result = await Gateway(outcome: outcome).StartPaymentAsync(new PaymentRequestDTO { DonationId = 501, Amount = 10m });

            Assert.Equal((int)PaymentStatus.Rejected, result.PaymentStatusId);
            Assert.Equal(DonorMessages.StubPaymentRejected, result.FailedReason);
        }

        /// <summary>A valid signature passes in upper or lower case.</summary>
        [Fact]
        public void VerifyCallback_ValidSignature_IsTrue()
        {
            string body = /*lang=json,strict*/ "{\"providerReference\":\"STUB-9\",\"paymentStatusId\":3}";
            string signature = Sign(Secret, body);

            Assert.True(Gateway().VerifyCallback(signature, body));
            Assert.True(Gateway().VerifyCallback(signature.ToLowerInvariant(), body));
        }

        /// <summary>A changed body, another key, no signature, a wrong length or non-hexadecimal text is refused.</summary>
        [Fact]
        public void VerifyCallback_InvalidSignature_IsFalse()
        {
            string body = /*lang=json,strict*/ "{\"providerReference\":\"STUB-9\",\"paymentStatusId\":3}";
            var gateway = Gateway();

            Assert.False(gateway.VerifyCallback(Sign(Secret, body), body.Replace('3', '5')));
            Assert.False(gateway.VerifyCallback(Sign(Secret + "x", body), body));
            Assert.False(gateway.VerifyCallback(null, body));
            Assert.False(gateway.VerifyCallback(Sign(Secret, body)[2..], body));
            Assert.False(gateway.VerifyCallback(new string('g', PaymentLimits.SignatureLength), body));
        }

        /// <summary>An empty or short secret (the committed settings) refuses every callback, even one signed with that secret.</summary>
        /// <param name="secret">The setting.</param>
        [Theory]
        [InlineData("")]
        [InlineData("only-31-characters-long-secret!")]
        public void VerifyCallback_NoUsableSecret_IsFalse(string secret)
        {
            string body = "{}";

            Assert.False(Gateway(secret: secret).VerifyCallback(Sign(secret, body), body));
        }
    }
}
