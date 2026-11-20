namespace CatholicConnect.Donor.Application.Tests.Services.Payment
{
    /// <summary>
    /// Tests of MattMoneyPaymentGateway against a fake MattMoney host: the request shapes of MMAccessToken, MMAutoPayment and MMUpdateOrgDetails
    /// (paths, PascalCase contract names, keys, the platform key header only on the registration, no card data), the mapping of every answer,
    /// the idempotency of a repeated charge, and the callback and return signatures against independently computed HMAC-SHA256 values.
    /// </summary>
    public sealed class MattMoneyPaymentGatewayTests: IDisposable
    {
        private const string Secret = "abcdefghijklmnopqrstuvwxyz0123456789";

        private readonly FakeMattMoneyHandler _handler = new();

        private readonly FakePaymentProviderRepository _providers = new();

        private readonly DateTimeOffset _now = new(2026, 11, 20, 10, 0, 0, TimeSpan.Zero);

        /// <summary>Disposes the fake host.</summary>
        public void Dispose()
        {
            _handler.Dispose();
        }

        /// <summary>Builds the gateway over the fake host.</summary>
        /// <returns>The gateway.</returns>
        private MattMoneyPaymentGateway Gateway()
        {
            var client = new HttpClient(_handler) { BaseAddress = new Uri("https://mm.example/") };
            var setting = new MattMoneySetting { Enabled = true, BaseUrl = "https://mm.example/", AppKey = "APP-KEY", PlatformKey = "PLATFORM-KEY", OrgKeyEncryptionKey = new string('e', 32), ReturnUrl = "https://donor.example/payment-return" };
            return new MattMoneyPaymentGateway(client, _providers, Options.Create(setting), Options.Create(new PaymentGatewaySetting { CallbackSecret = Secret }), new FixedClock(_now), NullLogger<MattMoneyPaymentGateway>.Instance);
        }

        /// <summary>HMAC-SHA256 of a text under the secret as lower-case hexadecimal, computed without the gateway.</summary>
        /// <param name="text">The text.</param>
        /// <returns>The signature.</returns>
        private static string Sign(string text)
        {
            using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(Secret));
            return string.Concat(hmac.ComputeHash(Encoding.UTF8.GetBytes(text)).Select(b => b.ToString("x2", CultureInfo.InvariantCulture)));
        }

        /// <summary>A one-time payment posts MMAccessToken with the contract fields and answers Pending with the ProfileUrl.</summary>
        [Fact]
        public async Task StartPaymentAsync_PostsAccessTokenAndAnswersThePage()
        {
            _handler.Answer = "{\"ResultCode\":0,\"ResultDetail\":\"ok\",\"AccessToken\":\"tok\",\"ProfileUrl\":\"https://pay.mm.example/profile#tok\",\"ExpiresOn\":\"2026-11-20T10:30:00Z\"}";

            var result = await Gateway().StartPaymentAsync(new PaymentRequestDTO { DonationId = 501, Amount = 25.50m, OrganizationId = 1040, ProviderUserId = 9, PartnerUserId = 1396, Email = "d@example.org", FirstName = "Dee", LastName = "Donor" });

            Assert.Equal((int)PaymentStatus.Pending, result.PaymentStatusId);
            Assert.Equal("https://pay.mm.example/profile#tok", result.RedirectUrl);
            Assert.Equal(string.Empty, result.ProviderReference);
            var (path, platformKey, body) = Assert.Single(_handler.Requests);
            Assert.Equal(MattMoneySetting.AccessTokenPath, path);
            Assert.Null(platformKey);
            var json = JsonDocument.Parse(body).RootElement;
            Assert.Equal(("ORG-KEY", "APP-KEY", 501, 1396, 9), (json.GetProperty("OrgKey").GetString(), json.GetProperty("AppKey").GetString(), json.GetProperty("PaymentId").GetInt32(), json.GetProperty("PartnerUserId").GetInt32(), json.GetProperty("MMUserId").GetInt32()));
            Assert.Equal(25.50m, json.GetProperty("Amount").GetDecimal());
            Assert.Equal("https://donor.example/payment-return", json.GetProperty("RedirectUrl").GetString());
            Assert.Equal(("d@example.org", "Dee", "Donor"), (json.GetProperty("Email").GetString(), json.GetProperty("FirstName").GetString(), json.GetProperty("LastName").GetString()));
            Assert.False(json.GetProperty("IsRecurring").GetBoolean());
            Assert.DoesNotContain("Card", body, StringComparison.OrdinalIgnoreCase);
            var keyQuery = Assert.Single(_providers.KeyQueries);
            Assert.Equal((1040, false), (keyQuery.OrganizationId, keyQuery.CallerMustBeMember));
        }

        /// <summary>The account set-up sends PaymentId 0, Amount 0 and IsRecurring, and reads the key for the caller as a member.</summary>
        [Fact]
        public async Task StartAccountSetupAsync_SendsASetUpOnly()
        {
            _handler.Answer = "{\"ResultCode\":0,\"ProfileUrl\":\"https://pay.mm.example/profile#t2\"}";
            _providers.Key!.ProviderUserId = 12;

            var result = await Gateway().StartAccountSetupAsync(new PaymentRequestDTO { OrganizationId = 1040, Amount = 99m, DonationId = 7 });

            Assert.Equal("https://pay.mm.example/profile#t2", result.RedirectUrl);
            var json = JsonDocument.Parse(Assert.Single(_handler.Requests).Body).RootElement;
            Assert.Equal((0, 0m, 12), (json.GetProperty("PaymentId").GetInt32(), json.GetProperty("Amount").GetDecimal(), json.GetProperty("MMUserId").GetInt32()));
            Assert.True(json.GetProperty("IsRecurring").GetBoolean());
            Assert.True(Assert.Single(_providers.KeyQueries).CallerMustBeMember);
        }

        /// <summary>A refusal or an invalid page answers Rejected "The Payment Provider Is Not Available. Please Try Again Later.".</summary>
        /// <param name="answer">The MattMoney answer.</param>
        [Theory]
        [InlineData("{\"ResultCode\":1,\"ResultDetail\":\"RedirectUrl not allowed\"}")]
        [InlineData("{\"ResultCode\":0,\"ProfileUrl\":\"javascript:alert(1)\"}")]
        [InlineData("{\"ResultCode\":2}")]
        public async Task StartPaymentAsync_Refused_IsRejected(string answer)
        {
            _handler.Answer = answer;

            var result = await Gateway().StartPaymentAsync(new PaymentRequestDTO { DonationId = 501, Amount = 10m, OrganizationId = 1040 });

            Assert.Equal((int)PaymentStatus.Rejected, result.PaymentStatusId);
            Assert.Equal(DonorMessages.PaymentProviderUnavailable, result.FailedReason);
            Assert.Null(result.RedirectUrl);
        }

        /// <summary>No usable key: Rejected "Online Payment Is Not Available For This Organization." and MattMoney is not called.</summary>
        /// <param name="noRow">Whether there is no key row at all (else the key cannot be decrypted).</param>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public async Task Payments_WithoutKey_AreRejectedWithoutACall(bool noRow)
        {
            _providers.Key = noRow ? null : new PaymentOrganizationKeyResult { OrganizationId = 1040, OrgKey = null };

            var start = await Gateway().StartPaymentAsync(new PaymentRequestDTO { DonationId = 501, Amount = 10m, OrganizationId = 1040 });
            var charge = await Gateway().ChargeStoredMethodAsync(new PaymentRequestDTO { DonationId = 502, Amount = 10m, OrganizationId = 1040, ProviderUserId = 9 });

            Assert.Equal(((int)PaymentStatus.Rejected, DonorMessages.PaymentNotAvailable), (start.PaymentStatusId, start.FailedReason));
            Assert.Equal(((int)PaymentStatus.Rejected, DonorMessages.PaymentNotAvailable), (charge.PaymentStatusId, charge.FailedReason));
            Assert.Empty(_handler.Requests);
        }

        /// <summary>A non-success HTTP status throws HttpRequestException (nothing is applied by the caller).</summary>
        [Fact]
        public async Task Calls_HttpError_Throw()
        {
            _handler.Status = HttpStatusCode.BadGateway;

            await Assert.ThrowsAsync<HttpRequestException>(() => Gateway().StartPaymentAsync(new PaymentRequestDTO { DonationId = 501, Amount = 10m, OrganizationId = 1040 }));
            await Assert.ThrowsAsync<HttpRequestException>(() => Gateway().ChargeStoredMethodAsync(new PaymentRequestDTO { DonationId = 501, Amount = 10m, OrganizationId = 1040, ProviderUserId = 9 }));
            await Assert.ThrowsAsync<HttpRequestException>(() => Gateway().RegisterOrganizationAsync(new PaymentRegistrationResult { OrganizationId = 1040, OrganizationName = "Org" }));
        }

        /// <summary>A charge posts MMAutoPayment with the contract fields; a repeat of the same PaymentId answers the first result (MattMoney idempotency) and maps to the same status and reference.</summary>
        [Fact]
        public async Task ChargeStoredMethodAsync_PostsAutoPaymentAndIsIdempotent()
        {
            _handler.Answer = "{\"ResultCode\":0,\"PaymentId\":501,\"RefId\":\"TR-77\",\"FuzeId\":\"F1\",\"AccountType\":4,\"PaymentStatus\":3,\"Amount\":10.00}";
            var gateway = Gateway();
            var request = new PaymentRequestDTO { DonationId = 501, Amount = 10m, OrganizationId = 1040, ProviderUserId = 9 };

            var first = await gateway.ChargeStoredMethodAsync(request);
            _handler.Answer = "{\"ResultCode\":0,\"PaymentId\":501,\"RefId\":\"TR-OTHER\",\"PaymentStatus\":3}";
            var second = await gateway.ChargeStoredMethodAsync(request);

            Assert.Equal(((int)PaymentStatus.Funded, "TR-77"), (first.PaymentStatusId, first.ProviderReference));
            Assert.Equal((first.PaymentStatusId, first.ProviderReference), (second.PaymentStatusId, second.ProviderReference));
            Assert.Equal(2, _handler.Requests.Count);
            var json = JsonDocument.Parse(_handler.Requests[0].Body).RootElement;
            Assert.Equal(MattMoneySetting.AutoPaymentPath, _handler.Requests[0].Path);
            Assert.Equal(("ORG-KEY", "APP-KEY", 9, 501, 10m), (json.GetProperty("OrgKey").GetString(), json.GetProperty("AppKey").GetString(), json.GetProperty("MMUserId").GetInt32(), json.GetProperty("PaymentId").GetInt32(), json.GetProperty("PaymentAmount").GetDecimal()));
        }

        /// <summary>The answered status is mapped: 0 to 3 kept, anything else Processing; a declined charge is Rejected "Declined By The Payment Provider.".</summary>
        /// <param name="answer">The MattMoney answer.</param>
        /// <param name="status">The expected status.</param>
        /// <param name="reason">The expected reason.</param>
        [Theory]
        [InlineData("{\"ResultCode\":0,\"PaymentId\":501,\"RefId\":\"TR-1\",\"PaymentStatus\":1}", 1, null)]
        [InlineData("{\"ResultCode\":0,\"PaymentId\":501,\"RefId\":\"TR-1\",\"PaymentStatus\":7}", 1, null)]
        [InlineData("{\"ResultCode\":0,\"PaymentId\":501,\"RefId\":\"TR-1\",\"PaymentStatus\":2}", 2, DonorMessages.PaymentDeclinedReason)]
        [InlineData("{\"ResultCode\":1,\"ResultDetail\":\"no saved account\"}", 2, DonorMessages.PaymentDeclinedReason)]
        public async Task ChargeStoredMethodAsync_MapsTheAnswer(string answer, int status, string? reason)
        {
            _handler.Answer = answer;

            var result = await Gateway().ChargeStoredMethodAsync(new PaymentRequestDTO { DonationId = 501, Amount = 10m, OrganizationId = 1040, ProviderUserId = 9 });

            Assert.Equal((status, reason), (result.PaymentStatusId, result.FailedReason));
        }

        /// <summary>An error answer or another PaymentId throws; no MattMoney id is Rejected without a call.</summary>
        [Fact]
        public async Task ChargeStoredMethodAsync_ErrorsAndMissingAccount()
        {
            _handler.Idempotent = false;
            _handler.Answer = "{\"ResultCode\":2}";
            await Assert.ThrowsAsync<InvalidOperationException>(() => Gateway().ChargeStoredMethodAsync(new PaymentRequestDTO { DonationId = 501, Amount = 10m, OrganizationId = 1040, ProviderUserId = 9 }));
            _handler.Answer = "{\"ResultCode\":0,\"PaymentId\":999,\"PaymentStatus\":3}";
            await Assert.ThrowsAsync<InvalidOperationException>(() => Gateway().ChargeStoredMethodAsync(new PaymentRequestDTO { DonationId = 501, Amount = 10m, OrganizationId = 1040, ProviderUserId = 9 }));
            int calls = _handler.Requests.Count;

            var none = await Gateway().ChargeStoredMethodAsync(new PaymentRequestDTO { DonationId = 501, Amount = 10m, OrganizationId = 1040 });

            Assert.Equal(((int)PaymentStatus.Rejected, DonorMessages.PaymentAccountRequired), (none.PaymentStatusId, none.FailedReason));
            Assert.Equal(calls, _handler.Requests.Count);
        }

        /// <summary>The registration posts MMUpdateOrgDetails with the AppKey, the organisation and the platform key header, and answers the id and key.</summary>
        [Fact]
        public async Task RegisterOrganizationAsync_PostsWithThePlatformKey()
        {
            _handler.Answer = "{\"ResultCode\":0,\"MMOrganizationId\":77,\"OrgKey\":\"NEW-KEY\"}";

            var result = await Gateway().RegisterOrganizationAsync(new PaymentRegistrationResult { OrganizationId = 1040, OrganizationName = "St Anne", City = "Albany", State = "NY", Zip = "12207", Email = "o@example.org", Phone = "5550001" });

            Assert.Equal((true, 77, "NEW-KEY"), (result.IsRegistered, result.ProviderOrganizationId, result.OrgKey));
            var (path, platformKey, body) = Assert.Single(_handler.Requests);
            Assert.Equal((MattMoneySetting.UpdateOrgDetailsPath, "PLATFORM-KEY"), (path, platformKey));
            var json = JsonDocument.Parse(body).RootElement;
            Assert.Equal(("APP-KEY", 1040, "St Anne", "12207"), (json.GetProperty("AppKey").GetString(), json.GetProperty("PartnerOrganizationId").GetInt32(), json.GetProperty("OrganizationName").GetString(), json.GetProperty("Zip").GetString()));
            Assert.False(json.TryGetProperty("OrgKey", out _));
        }

        /// <summary>A refused registration, no id or no key is not registered.</summary>
        /// <param name="answer">The MattMoney answer.</param>
        [Theory]
        [InlineData("{\"ResultCode\":1,\"ResultDetail\":\"duplicate\"}")]
        [InlineData("{\"ResultCode\":0,\"MMOrganizationId\":0,\"OrgKey\":\"K\"}")]
        [InlineData("{\"ResultCode\":0,\"MMOrganizationId\":77}")]
        public async Task RegisterOrganizationAsync_Refused_IsNotRegistered(string answer)
        {
            _handler.Answer = answer;

            Assert.False((await Gateway().RegisterOrganizationAsync(new PaymentRegistrationResult { OrganizationId = 1040, OrganizationName = "Org" })).IsRegistered);
        }

        /// <summary>CanPay needs MattMoney's organisation id; a charge of the saved method also needs the donor's MattMoney id.</summary>
        [Fact]
        public void CanPay_AndCanChargeStoredMethod_ReadTheSetUp()
        {
            var gateway = Gateway();

            Assert.True(gateway.CanPay(new PaymentSetupResult { ProviderOrganizationId = 77 }));
            Assert.False(gateway.CanPay(new PaymentSetupResult { ProviderOrganizationId = 0 }));
            Assert.False(gateway.CanPay(new PaymentSetupResult()));
            Assert.True(gateway.CanChargeStoredMethod(new PaymentSetupResult { ProviderOrganizationId = 77, ProviderUserId = 9 }));
            Assert.False(gateway.CanChargeStoredMethod(new PaymentSetupResult { ProviderOrganizationId = 77 }));
        }

        /// <summary>A callback is accepted only with the HMAC-SHA256 of its exact body (independently computed), in either case.</summary>
        [Fact]
        public void VerifyCallback_MatchesAnIndependentHmac()
        {
            string body = "{\"providerReference\":\"TR-77\",\"paymentStatusId\":5,\"failedReason\":null}";
            string signature = Sign(body);

            Assert.True(Gateway().VerifyCallback(signature, body));
            Assert.True(Gateway().VerifyCallback(signature.ToUpperInvariant(), body));
            Assert.False(Gateway().VerifyCallback(signature, body + " "));
            Assert.False(Gateway().VerifyCallback(null, body));
            Assert.False(Gateway().VerifyCallback("zz", body));
        }

        /// <summary>A return is accepted only with the HMAC of "{t}.{PaymentId}.{PartnerUserId}.{MMUserId}.{ResultCode}.{RefId}.{TotalAmount}" (contract v2) within 300 s of the clock; another payer id breaks it.</summary>
        [Fact]
        public void VerifyReturn_MatchesAnIndependentHmacWithinTheWindow()
        {
            long t = _now.ToUnixTimeSeconds();
            var valid = new PaymentReturnDTO { PaymentId = 501, PartnerUserId = 1396, MMUserId = 9, ResultCode = 0, RefId = "TR-77", TotalAmount = "25.50", T = t, Sig = Sign($"{t}.501.1396.9.0.TR-77.25.50") };
            var setUp = new PaymentReturnDTO { PaymentId = 0, PartnerUserId = 1396, MMUserId = 9, ResultCode = 0, RefId = null, TotalAmount = null, T = t - 299, Sig = Sign($"{t - 299}.0.1396.9.0..") };
            var tooOld = new PaymentReturnDTO { PaymentId = 501, PartnerUserId = 1396, MMUserId = 9, ResultCode = 0, RefId = "TR-77", TotalAmount = "25.50", T = t - 301, Sig = Sign($"{t - 301}.501.1396.9.0.TR-77.25.50") };
            var future = new PaymentReturnDTO { PaymentId = 501, PartnerUserId = 1396, MMUserId = 9, ResultCode = 0, RefId = "TR-77", TotalAmount = "25.50", T = t + 301, Sig = Sign($"{t + 301}.501.1396.9.0.TR-77.25.50") };
            var tampered = new PaymentReturnDTO { PaymentId = 502, PartnerUserId = 1396, MMUserId = 9, ResultCode = 0, RefId = "TR-77", TotalAmount = "25.50", T = t, Sig = valid.Sig };

            Assert.True(Gateway().VerifyReturn(valid));
            Assert.True(Gateway().VerifyReturn(setUp));
            Assert.False(Gateway().VerifyReturn(tooOld));
            Assert.False(Gateway().VerifyReturn(future));
            Assert.False(Gateway().VerifyReturn(tampered));
            Assert.False(Gateway().VerifyReturn(new PaymentReturnDTO { PaymentId = 501, PartnerUserId = 1397, MMUserId = 9, ResultCode = 0, RefId = "TR-77", TotalAmount = "25.50", T = t, Sig = valid.Sig }));
        }
    }
}
