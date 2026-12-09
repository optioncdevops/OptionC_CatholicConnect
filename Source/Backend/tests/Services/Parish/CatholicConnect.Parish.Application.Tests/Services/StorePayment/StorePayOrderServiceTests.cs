namespace CatholicConnect.Parish.Application.Tests.Services.StorePayment
{
    /// <summary>
    /// Tests of StorePaymentService.PayOrderAsync (the charge on the checkout page): an approved card marks the order paid, an approved bank debit stays processing, a declined sale is a fixed refusal,
    /// a parish without usable keys or the method is refused without a provider call, a missing passphrase and a provider outage answer 503, the replay of a closed attempt is a conflict and the
    /// amount sent to the provider is always the stored one.
    /// </summary>
    public class StorePayOrderServiceTests
    {
        private const string Passphrase = "unit-test-key-passphrase-0123456789-abcdef";

        private readonly FakeStorePaymentRepository _repository = new();
        private readonly FakeStorePaymentGateway _store = new();
        private readonly FakeStoreOrderRepository _orders = new();
        private readonly MessageLogger<StorePaymentService> _logger = new();

        private StorePaymentService Service(UserContextData? user = null, string passphrase = Passphrase)
        {
            var gatewaySetting = Options.Create(new PaymentGatewaySetting { CallbackSecret = "unit-test-callback-secret-0123456789-abcdef" });
            var mattMoney = Options.Create(new MattMoneyGatewaySetting { OrgKeyEncryptionKey = passphrase });
            return new StorePaymentService(_repository, new ScriptedPaymentGateway(), _store, _orders, new PaymentSignatureVerifier(gatewaySetting, new StoppedClock(new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero))), mattMoney, user ?? TestUsers.SignedIn(), _logger);
        }

        private static StorePayOrderDTO Card(int method = StorePaymentLimits.MethodCard)
        {
            return new StorePayOrderDTO { OrderId = 7, IdempotencyKey = "key-1", MethodType = method, HolderFirstName = "Mary", HolderLastName = "Smith", CardType = StorePaymentLimits.CardVisa, CardNumber = "4111111111111111", ExpirationMonth = 12, ExpirationYear = 2030, Cvv = "123", AchHolderType = 0, RoutingNumber = "021000021", AccountNumber = "123456789" };
        }

        /// <summary>An approved card is funded: the event applied is Funded with the stored amount, the member is told and the status is answered.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task PayOrder_ApprovedCard_AppliesFundedAndAnswersCompleted()
        {
            _repository.EventOutcome = new StorePaymentEventResult { Result = 1, Outcome = 1, AttemptId = 41, OrderId = 7, ParishId = 12, OrderNumber = "O-000007", MemberUserId = 31, MarkedPaid = true };

            var result = await Service().PayOrderAsync(Card());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(StorePaymentMessages.PaymentCompleted, result.StatusMessage);
            var applied = Assert.IsType<StorePaymentEventDTO>(_repository.Arguments.Last(a => a is StorePaymentEventDTO));
            Assert.Equal((int)PaymentGatewayStatus.Funded, applied.GatewayStatus);
            Assert.Equal(25.50m, applied.Amount);
            Assert.Equal(25.50m, Assert.Single(_store.Charges).Amount);
            Assert.Single(_orders.Notifications);
        }

        /// <summary>The method is kept as Donor keeps a saved method (token, last 4, type, expiry, names; never the number or the CVV) and the fuzeID of the sale follows; a failure to write the fuzeID does not undo the payment.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task PayOrder_ApprovedCard_KeepsTheMethodAndTheFuzeId()
        {
            _store.Charge = new StorePaymentChargeGatewayResult { IsApproved = true, ProviderReference = "TR-900", ProviderFuzeId = 5001 };
            _repository.EventOutcome = new StorePaymentEventResult { Result = 1, Outcome = 1, AttemptId = 41 };
            _repository.FuzeRecordThrows = new InvalidOperationException("db");

            var result = await Service().PayOrderAsync(Card());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var method = _repository.MethodRecords[0];
            Assert.Equal("1111", method.Last4);
            Assert.Equal("tok-1", method.Token);
            Assert.Equal("sf-1", method.TokenSf);
            Assert.Equal((byte)StorePaymentLimits.CardVisa, method.CardType);
            Assert.Equal("Mary", method.HolderFirstName);
            Assert.DoesNotContain(typeof(StorePaymentMethodRecordDTO).GetProperties(), property => property.Name is "CardNumber" or "Cvv" or "AccountNumber" or "RoutingNumber");
            Assert.Equal(5001L, _repository.MethodRecords[1].FuzeId);
        }

        /// <summary>An approved bank debit is Processing and tells nobody yet.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task PayOrder_ApprovedBankDebit_AppliesProcessingAndAnswersProcessing()
        {
            _store.Charge = new StorePaymentChargeGatewayResult { IsApproved = true, IsProcessing = true, ProviderReference = "TR-901" };
            _repository.EventOutcome = new StorePaymentEventResult { Result = 1, Outcome = 1, AttemptId = 41 };

            var result = await Service().PayOrderAsync(Card(StorePaymentLimits.MethodECheck));

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(StorePaymentMessages.PaymentProcessing, result.StatusMessage);
            Assert.Equal((int)PaymentGatewayStatus.Processing, Assert.IsType<StorePaymentEventDTO>(_repository.Arguments.Last(a => a is StorePaymentEventDTO)).GatewayStatus);
            Assert.Empty(_orders.Notifications);
        }

        /// <summary>A declined sale closes the attempt as Rejected and answers the fixed refusal.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task PayOrder_DeclinedSale_AppliesRejectedAndAnswersUnprocessable()
        {
            _store.Charge = new StorePaymentChargeGatewayResult { FailedReason = "Do Not Honor" };

            var result = await Service().PayOrderAsync(Card());

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal("Do Not Honor", result.StatusMessage);
            Assert.Equal((int)PaymentGatewayStatus.Rejected, Assert.IsType<StorePaymentEventDTO>(_repository.Arguments.Last(a => a is StorePaymentEventDTO)).GatewayStatus);
        }

        /// <summary>A refused card or account never reaches the sale.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task PayOrder_AccountRefused_DoesNotCharge()
        {
            _store.Account = new StorePaymentAccountGatewayResult { FailedReason = "Invalid card" };

            var result = await Service().PayOrderAsync(Card());

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Empty(_store.Charges);
        }

        /// <summary>A parish without keys, or one that does not take the method, is refused without any provider call.</summary>
        /// <param name="method">The method asked for.</param>
        /// <param name="noKeys">True when the parish has no keys.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(StorePaymentLimits.MethodCard, true)]
        [InlineData(StorePaymentLimits.MethodECheck, false)]
        public async Task PayOrder_ParishNotReady_IsRefusedWithoutAProviderCall(int method, bool noKeys)
        {
            _repository.ProviderKeys = noKeys ? null : new StorePaymentProviderKeyResult { OrgKey = "o", AppKey = "a", IsActive = true, IsCardEnabled = true, IsAchEnabled = false };

            var result = await Service().PayOrderAsync(Card(method));

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(StorePaymentMessages.ParishNotReady, result.StatusMessage);
            Assert.Empty(_store.Accounts);
        }

        /// <summary>No usable passphrase answers 503 before anything is created.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task PayOrder_PassphraseTooShort_Answers503()
        {
            var result = await Service(passphrase: "too-short").PayOrderAsync(Card());

            Assert.Equal(StatusCodes.Status503ServiceUnavailable, result.StatusCode);
            Assert.Equal(StorePaymentMessages.NotConfigured, result.StatusMessage);
            Assert.DoesNotContain(nameof(IStorePaymentRepository.StartAttemptAsync), _repository.Calls);
        }

        /// <summary>A provider outage answers 503 with the fixed text.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task PayOrder_ProviderDown_Answers503()
        {
            _store.ChargeThrows = new HttpRequestException("down");

            var result = await Service().PayOrderAsync(Card());

            Assert.Equal(StatusCodes.Status503ServiceUnavailable, result.StatusCode);
            Assert.Equal(StorePaymentMessages.ProviderUnavailable, result.StatusMessage);
        }

        /// <summary>The replay of an attempt that is no longer open is a conflict and nothing is sent to the provider.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task PayOrder_ReplayOfAClosedAttempt_IsAConflict()
        {
            _repository.Attempt = new StorePaymentAttemptResult { Result = (int)StoreSaveStatus.Done, AttemptId = 41, Replayed = true, Status = StorePaymentLimits.AttemptStatusPaid, Amount = 25.50m };

            var result = await Service().PayOrderAsync(Card());

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Empty(_store.Accounts);
        }

        /// <summary>A refusal of the procedure is mapped and a request without a user is not authorised.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task PayOrder_ProcedureRefusalAndNoUser_AreMapped()
        {
            _repository.Attempt = new StorePaymentAttemptResult { Result = (int)StoreSaveStatus.NotFound };
            var notFound = await Service().PayOrderAsync(Card());
            var anonymous = await Service(TestUsers.Anonymous()).PayOrderAsync(Card());

            Assert.Equal(ErrorCodes.NotFound, notFound.StatusCode);
            Assert.Equal(ErrorCodes.UnAuthorized, anonymous.StatusCode);
        }
    }
}
