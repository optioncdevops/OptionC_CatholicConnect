namespace CatholicConnect.Parish.Application.Tests.Services.StorePayment
{
    /// <summary>
    /// Tests for <see cref="StorePaymentService"/> (the member side): the status read, the start of a payment (the attempt, the gateway call, the page expiry, the start failure, every
    /// refusal of the procedure, the replay) and the signed return as a hint (valid, wrong signature, old, another member, tampered amount), with the unauthenticated refusal without a call
    /// and the logged exception path. The amount of the gateway call is always the stored one.
    /// </summary>
    public class StorePaymentServiceTests
    {
        private const string Secret = "unit-test-callback-secret-0123456789-abcdef";
        private static readonly DateTimeOffset _now = new(2026, 11, 27, 10, 0, 0, TimeSpan.Zero);

        private readonly FakeStorePaymentRepository _repository = new();
        private readonly ScriptedPaymentGateway _gateway = new();
        private readonly FakeStorePaymentGateway _store = new();
        private readonly FakeStoreOrderRepository _orders = new();
        private readonly MessageLogger<StorePaymentService> _logger = new();

        /// <summary>Gets every refused outcome of the payment procedure with the status code and message the mapping gives it.</summary>
        public static TheoryData<int, int, string> Refusals { get; } = new()
        {
            { (int)StoreSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound },
            { (int)StoreOrderRefusal.NoMemberProfile, ErrorCodes.UnprocessableEntity, ParishMessages.StoreNoMemberProfile },
            { (int)StorePaymentRefusal.NotEnabled, ErrorCodes.UnprocessableEntity, StorePaymentMessages.NotEnabled },
            { (int)StorePaymentRefusal.NotAwaitingPayment, ErrorCodes.Conflict, StorePaymentMessages.NotAwaitingPayment }
        };

        /// <summary>Creates the service over the fakes.</summary>
        /// <param name="user">The user, or null for the signed-in test user.</param>
        /// <param name="passphrase">The merchant key passphrase of the settings.</param>
        /// <returns>The service.</returns>
        private StorePaymentService Service(UserContextData? user = null, string passphrase = "")
        {
            var gatewaySetting = Options.Create(new PaymentGatewaySetting { CallbackSecret = Secret });
            var mattMoney = Options.Create(new MattMoneyGatewaySetting { ReturnUrl = "https://app.example/payment-return", OrgKeyEncryptionKey = passphrase });
            return new StorePaymentService(_repository, _gateway, _store, _orders, new PaymentSignatureVerifier(gatewaySetting, new StoppedClock(_now)), mattMoney, user ?? TestUsers.SignedIn(), _logger);
        }

        /// <summary>Builds a signed return for the payment 41 of the member 7.</summary>
        /// <param name="mutate">Changes the return after it was signed, or null.</param>
        /// <param name="age">Seconds since the return was made.</param>
        /// <returns>The return.</returns>
        private static StorePaymentReturnDTO SignedReturn(Action<StorePaymentReturnDTO>? mutate = null, int age = 5)
        {
            long t = _now.ToUnixTimeSeconds() - age;
            var input = new StorePaymentReturnDTO { OrderId = 7, PaymentId = 41, PartnerUserId = 7, MMUserId = 5, ResultCode = 0, RefId = "R1", TotalAmount = "25.50", T = t, Sig = PaymentSignatureVerifier.Sign(Secret, $"{t}.41.7.5.0.R1.25.50") };
            mutate?.Invoke(input);
            return input;
        }

        /// <summary>The status read answers the repository data, 404 for an order that is not the member's, and passes only the order.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetPaymentStatus_AnswersTheStatusOrNotFound()
        {
            var found = await Service().GetPaymentStatusAsync(new StoreOrderIdDTO { OrderId = 7 });
            _repository.Status = null;
            var missing = await Service().GetPaymentStatusAsync(new StoreOrderIdDTO { OrderId = 99 });

            Assert.Equal(ErrorCodes.Success, found.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, found.StatusMessage);
            Assert.IsType<StorePaymentStatusResult>(found.ResultData);
            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, missing.StatusMessage);
            Assert.Equal(7L, ((StorePaymentStatusDTO)_repository.Arguments[0]!).OrderId);
        }

        /// <summary>A start with a good order opens the page with the stored amount, records the page expiry and answers only the address and the attempt.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task StartPayment_Opened_AnswersThePageAndRecordsTheExpiry()
        {
            var result = await Service(passphrase: new string('k', 32)).StartPaymentAsync(new StorePaymentStartDTO { OrderId = 7, IdempotencyKey = "K1" });

            var checkout = Assert.IsType<StorePaymentCheckoutResult>(result.ResultData);
            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(StorePaymentMessages.PaymentStarted, result.StatusMessage);
            Assert.Equal("https://pay.example/hosted#token", checkout.RedirectUrl);
            Assert.Equal(41, checkout.AttemptId);
            Assert.Equal("PA-000041", checkout.PaymentNumber);
            var request = Assert.Single(_gateway.Checkouts);
            Assert.Equal(25.50m, request.Amount);
            Assert.Equal(41, request.PaymentId);
            Assert.Equal(7, request.PartnerUserId);
            Assert.Equal("merchant-key", request.OrgKey);
            Assert.Equal("https://app.example/payment-return", request.ReturnUrl);
            var attempt = Assert.IsType<StorePaymentAttemptStartDTO>(_repository.Arguments[0]);
            Assert.Equal(new string('k', 32), attempt.EncryptionKey);
            var record = Assert.IsType<StorePaymentStartRecordDTO>(_repository.Arguments[1]);
            Assert.Equal(new DateTime(2026, 11, 27, 12, 0, 0, DateTimeKind.Utc), record.PageExpiresAt);
            Assert.Null(record.FailureCode);
        }

        /// <summary>A server without a passphrase passes no passphrase to the procedure (the Fake gateway needs none).</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task StartPayment_NoPassphrase_PassesTheBuiltInPassphrase()
        {
            await Service().StartPaymentAsync(new StorePaymentStartDTO { OrderId = 7, IdempotencyKey = "K1" });

            Assert.Equal(MattMoneyGatewaySetting.DefaultOrgKeyPassphrase, ((StorePaymentAttemptStartDTO)_repository.Arguments[0]!).EncryptionKey);
        }

        /// <summary>A provider that refuses or is unavailable records the start failure and answers 503 with the fixed message, with no page.</summary>
        /// <param name="outcome">The gateway outcome.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(PaymentCheckoutOutcome.Refused)]
        [InlineData(PaymentCheckoutOutcome.Unavailable)]
        public async Task StartPayment_ProviderFails_Answers503(PaymentCheckoutOutcome outcome)
        {
            _gateway.Checkout = new PaymentCheckoutResult { Outcome = outcome };
            _repository.StartRecord = new StorePaymentRecordResult { Result = (int)StorePaymentRefusal.ProviderUnavailable };

            var result = await Service().StartPaymentAsync(new StorePaymentStartDTO { OrderId = 7, IdempotencyKey = "K1" });

            Assert.Equal(StatusCodes.Status503ServiceUnavailable, result.StatusCode);
            Assert.Equal(StorePaymentMessages.ProviderUnavailable, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Equal(StorePaymentLimits.FailureProviderStartFailed, ((StorePaymentStartRecordDTO)_repository.Arguments[1]!).FailureCode);
            Assert.Contains(_logger.Entries, entry => entry.Level == LogLevel.Warning && entry.Message.Contains("41", StringComparison.Ordinal));
            Assert.DoesNotContain(_logger.Entries, entry => entry.Message.Contains("pay.example", StringComparison.Ordinal));
        }

        /// <summary>Every refused outcome of the start answers its status and message and never calls the gateway.</summary>
        /// <param name="code">The procedure result.</param>
        /// <param name="status">The status code.</param>
        /// <param name="message">The message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Refusals))]
        public async Task StartPayment_Refusals_MapToTheirStatusAndMessage(int code, int status, string message)
        {
            _repository.Attempt = new StorePaymentAttemptResult { Result = code };

            var result = await Service().StartPaymentAsync(new StorePaymentStartDTO { OrderId = 7, IdempotencyKey = "K1" });

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Empty(_gateway.Checkouts);
            Assert.Single(_repository.Calls);
        }

        /// <summary>A replayed key opens a new page for the same attempt while it is Created or Redirected, and answers a conflict once it is further on.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task StartPayment_Replay_ReopensOnlyWhileOpen()
        {
            _repository.Attempt.Replayed = true;
            _repository.Attempt.Status = StorePaymentLimits.AttemptStatusRedirected;
            var open = await Service().StartPaymentAsync(new StorePaymentStartDTO { OrderId = 7, IdempotencyKey = "K1" });

            _repository.Attempt.Status = StorePaymentLimits.AttemptStatusProcessing;
            var processing = await Service().StartPaymentAsync(new StorePaymentStartDTO { OrderId = 7, IdempotencyKey = "K1" });

            Assert.Equal(ErrorCodes.Success, open.StatusCode);
            Assert.Equal(ErrorCodes.Conflict, processing.StatusCode);
            Assert.Equal(StorePaymentMessages.NotAwaitingPayment, processing.StatusMessage);
            Assert.Single(_gateway.Checkouts);
        }

        /// <summary>A request without a user is refused before any call, for every action.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Actions_NoUser_AreUnauthorizedWithoutACall()
        {
            var service = Service(TestUsers.Anonymous());

            ResultArgs[] results = [await service.GetPaymentStatusAsync(new StoreOrderIdDTO()), await service.StartPaymentAsync(new StorePaymentStartDTO()), await service.ConfirmReturnAsync(new StorePaymentReturnDTO())];

            Assert.All(results, result =>
            {
                Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
                Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            });
            Assert.Empty(_repository.Calls);
            Assert.Empty(_gateway.Checkouts);
        }

        /// <summary>A failing repository answers 500 with the standard text and logs the parish and user, never the page or the key.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Actions_RepositoryThrows_Answer500AndLog()
        {
            _repository.Throws = true;
            var service = Service();

            ResultArgs[] results = [await service.GetPaymentStatusAsync(new StoreOrderIdDTO { OrderId = 7 }), await service.StartPaymentAsync(new StorePaymentStartDTO { OrderId = 7 }), await service.ConfirmReturnAsync(SignedReturn())];

            Assert.All(results, result =>
            {
                Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
                Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            });
            Assert.Equal(3, _logger.Entries.Count(entry => entry.Level == LogLevel.Error));
            Assert.DoesNotContain(_logger.Entries, entry => entry.Message.Contains("merchant-key", StringComparison.Ordinal));
        }

        /// <summary>A signed fresh return of the caller answers the status from the server and stores nothing.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task ConfirmReturn_Valid_AnswersTheServerStatus()
        {
            var result = await Service().ConfirmReturnAsync(SignedReturn());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(StorePaymentMessages.ReturnChecked, result.StatusMessage);
            Assert.Same(_repository.Status, result.ResultData);
            var query = Assert.IsType<StorePaymentStatusDTO>(Assert.Single(_repository.Arguments));
            Assert.Equal(41, query.AttemptId);
            Assert.Equal(7L, query.OrderId);
        }

        /// <summary>A return with a wrong signature, a changed field, an old time or another member is refused with 400 and reads nothing.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task ConfirmReturn_BadSignatureOldOrOtherMember_IsRefused()
        {
            var service = Service();
            StorePaymentReturnDTO[] bad =
            [
                SignedReturn(input => input.Sig = new string('a', 64)),
                SignedReturn(input => input.RefId = "R2"),
                SignedReturn(age: 4000),
                SignedReturn(input => input.PartnerUserId = 8)
            ];

            foreach (var input in bad)
            {
                var result = await service.ConfirmReturnAsync(input);

                Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
                Assert.Equal(StorePaymentMessages.ReturnInvalid, result.StatusMessage);
            }

            Assert.Empty(_repository.Calls);
        }

        /// <summary>A signed return whose amount is not the stored amount is refused with 422; an unknown payment is 404.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task ConfirmReturn_AmountMismatchOrUnknown()
        {
            long t = _now.ToUnixTimeSeconds() - 5;
            var tampered = new StorePaymentReturnDTO { OrderId = 7, PaymentId = 41, PartnerUserId = 7, MMUserId = 5, ResultCode = 0, RefId = "R1", TotalAmount = "1.00", T = t, Sig = PaymentSignatureVerifier.Sign(Secret, $"{t}.41.7.5.0.R1.1.00") };

            var mismatch = await Service().ConfirmReturnAsync(tampered);
            _repository.Status = null;
            var unknown = await Service().ConfirmReturnAsync(SignedReturn());

            Assert.Equal(ErrorCodes.UnprocessableEntity, mismatch.StatusCode);
            Assert.Equal(StorePaymentMessages.AmountMismatch, mismatch.StatusMessage);
            Assert.Equal(ErrorCodes.NotFound, unknown.StatusCode);
        }
    }
}
