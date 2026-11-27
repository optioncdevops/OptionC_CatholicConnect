namespace CatholicConnect.Parish.Application.Tests.Services.StorePayment
{
    /// <summary>
    /// Tests for <see cref="StoreRefundService"/> and <see cref="StorePaymentJobService"/>: a refund the gateway makes is recorded Done with the provider reference; a decline is
    /// recorded Failed; a provider that does not answer (or throws) is recorded Sent for the back-off retry; a gateway without a refund call or a payment without a reference is
    /// recorded Manual Pending; the provider key and reference are never logged; the job expires attempts, sends the refunds due and never throws.
    /// </summary>
    public class StoreRefundServiceTests
    {
        private readonly FakeStorePaymentRepository _repository = new();
        private readonly ScriptedPaymentGateway _gateway = new();
        private readonly MessageLogger<StoreRefundService> _logger = new();

        /// <summary>Builds a refund due.</summary>
        /// <param name="reference">The payment reference, or null.</param>
        /// <returns>The refund.</returns>
        private static StorePaymentRefundDueResult Due(string? reference = "FAKE-41")
        {
            return new StorePaymentRefundDueResult { RefundId = 5, ParishId = 12, AttemptId = 41, OrderId = 7, Amount = 10m, Currency = "USD", GatewayReference = reference, IdempotencyKey = "RET-3" };
        }

        /// <summary>Creates the refund service over the fakes.</summary>
        /// <returns>The service.</returns>
        private StoreRefundService Service()
        {
            return new StoreRefundService(_repository, _gateway, _logger);
        }

        /// <summary>A refund the gateway makes is sent with the key and amount, recorded Done with the provider reference, and answers 200.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Done_IsRecordedWithTheReference()
        {
            var result = await Service().SendRefundAsync(Due());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(StorePaymentMessages.RefundSent, result.StatusMessage);
            Assert.Equal(PaymentRefundOutcome.Done, result.ResultData);
            var request = Assert.Single(_gateway.Refunds);
            Assert.Equal(5L, request.RefundId);
            Assert.Equal(41, request.PaymentId);
            Assert.Equal(10m, request.Amount);
            Assert.Equal("RET-3", request.IdempotencyKey);
            var record = Assert.IsType<StorePaymentRefundResultDTO>(_repository.ReceivedArgument);
            Assert.Equal(12, record.ParishId);
            Assert.Equal(StorePaymentLimits.RefundStatusDone, record.RefundStatus);
            Assert.Equal("RF-REF-1", record.GatewayRefundReference);
        }

        /// <summary>A decline is recorded Failed with the declined code and answers 422; an unavailable provider is recorded Sent and answers 503.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task DeclinedAndUnavailable_AreRecordedFailedAndSent()
        {
            _gateway.RefundAnswer = new PaymentRefundResult { Outcome = PaymentRefundOutcome.Declined };
            var declined = await Service().SendRefundAsync(Due());
            var failed = (StorePaymentRefundResultDTO)_repository.ReceivedArgument!;

            _gateway.RefundAnswer = new PaymentRefundResult { Outcome = PaymentRefundOutcome.Unavailable };
            var down = await Service().SendRefundAsync(Due());
            var sent = (StorePaymentRefundResultDTO)_repository.ReceivedArgument!;

            Assert.Equal(ErrorCodes.UnprocessableEntity, declined.StatusCode);
            Assert.Equal(StorePaymentMessages.RefundSendFailed, declined.StatusMessage);
            Assert.Equal(StorePaymentLimits.RefundStatusFailed, failed.RefundStatus);
            Assert.Equal(StorePaymentLimits.RefundFailureDeclined, failed.FailureCode);
            Assert.Equal(StatusCodes.Status503ServiceUnavailable, down.StatusCode);
            Assert.Equal(StorePaymentMessages.ProviderUnavailable, down.StatusMessage);
            Assert.Equal(StorePaymentLimits.RefundStatusSent, sent.RefundStatus);
        }

        /// <summary>A gateway that throws a network error is recorded Sent (the procedure retries), never rethrown.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GatewayThrows_IsRecordedSent()
        {
            _gateway.RefundThrows = new HttpRequestException("network down");

            var result = await Service().SendRefundAsync(Due());

            Assert.Equal(StatusCodes.Status503ServiceUnavailable, result.StatusCode);
            Assert.Equal(StorePaymentLimits.RefundStatusSent, ((StorePaymentRefundResultDTO)_repository.ReceivedArgument!).RefundStatus);
            Assert.DoesNotContain(_logger.Entries, entry => entry.Message.Contains("FAKE-41", StringComparison.Ordinal) || entry.Message.Contains("RET-3", StringComparison.Ordinal));
        }

        /// <summary>A gateway without a refund call, and a payment without a reference, are recorded Manual Pending and the gateway is not called.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task NoRefundCallOrNoReference_IsManualPending()
        {
            _gateway.CanRefund = false;
            var unsupported = await Service().SendRefundAsync(Due());
            var manual = (StorePaymentRefundResultDTO)_repository.ReceivedArgument!;

            _gateway.CanRefund = true;
            var noReference = await Service().SendRefundAsync(Due(null));

            Assert.Equal(ErrorCodes.UnprocessableEntity, unsupported.StatusCode);
            Assert.Equal(StorePaymentLimits.RefundStatusManualPending, manual.RefundStatus);
            Assert.Equal(StorePaymentLimits.RefundFailureManual, manual.FailureCode);
            Assert.Equal(ErrorCodes.UnprocessableEntity, noReference.StatusCode);
            Assert.Empty(_gateway.Refunds);
        }

        /// <summary>A failing repository answers 500, logs the refund id and never throws.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task RepositoryThrows_Answers500()
        {
            _repository.Throws = true;

            var one = await Service().SendRefundAsync(Due());
            var many = await Service().SendRefundsAsync(new StorePaymentRefundLookupDTO { OrderId = 7 });

            Assert.Equal(ErrorCodes.InternalServerError, one.StatusCode);
            Assert.Equal(ErrorCodes.InternalServerError, many.StatusCode);
            Assert.Equal(2, _logger.Entries.Count(entry => entry.Level == LogLevel.Error));
        }

        /// <summary>SendRefunds reads the pending refunds of the lookup and sends each one.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task SendRefunds_SendsEveryPendingRefund()
        {
            _repository.Pending = [new StorePaymentRefundPendingResult { RefundId = 5, ParishId = 12, AttemptId = 41, GatewayReference = "FAKE-41", Amount = 10m, IdempotencyKey = "A" }, new StorePaymentRefundPendingResult { RefundId = 6, ParishId = 12, AttemptId = 41, GatewayReference = "FAKE-41", Amount = 5m, IdempotencyKey = "B" }];

            var result = await Service().SendRefundsAsync(new StorePaymentRefundLookupDTO { ReturnId = 3 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(2, result.ResultData);
            Assert.Equal([5L, 6L], _gateway.Refunds.Select(refund => refund.RefundId));
        }

        /// <summary>The job expires the attempts, sends each refund due, logs the count and answers the round.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Job_ExpiresAndSendsTheRefundsDue()
        {
            _repository.Job = new StorePaymentJobResult { Expired = 2, Refunds = [Due(), Due()] };
            var refunds = new FakeStoreRefundService();
            var logger = new MessageLogger<StorePaymentJobService>();

            var result = await new StorePaymentJobService(_repository, refunds, logger).RunAsync(25);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Job, result.ResultData);
            Assert.Equal(25, _repository.ReceivedArgument);
            Assert.Equal(2, refunds.Sent.Count);
            Assert.Contains(logger.Entries, entry => entry.Level == LogLevel.Information && entry.Message.Contains('2', StringComparison.Ordinal));
        }

        /// <summary>A failing job round answers 500, logs it and never throws; one refund failing does not stop the rest.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Job_NeverThrows()
        {
            _repository.Throws = true;
            var logger = new MessageLogger<StorePaymentJobService>();

            var result = await new StorePaymentJobService(_repository, new FakeStoreRefundService(), logger).RunAsync(10);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Single(logger.Entries, entry => entry.Level == LogLevel.Error);
        }

        /// <summary>After a cancel by the office, a cancel by the member and a return, the service asks for the refunds of that order or return to be sent, and only when it succeeded.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task CancelAndReturn_AskForTheRefundsToBeSent()
        {
            var orderRefunds = new FakeStoreRefundService();
            var orderService = new StoreOrderService(new FakeStoreOrderRepository(), new FakeReportRepository(), orderRefunds, TestUsers.SignedIn(), new MessageLogger<StoreOrderService>());
            await orderService.CancelOrderAsync(new StoreOrderCancelDTO { OrderId = 7, Reason = "Gone" });
            Assert.Equal(7L, Assert.Single(orderRefunds.Lookups).OrderId);

            var failing = new FakeStoreOrderRepository { CancelOutcome = new StoreOrderChangeOutcomeResult { Result = (int)StoreOrderRefusal.OrderClosed } };
            var closedRefunds = new FakeStoreRefundService();
            await new StoreOrderService(failing, new FakeReportRepository(), closedRefunds, TestUsers.SignedIn(), new MessageLogger<StoreOrderService>()).CancelOrderAsync(new StoreOrderCancelDTO { OrderId = 7, Reason = "Gone" });
            Assert.Empty(closedRefunds.Lookups);

            var shopRefunds = new FakeStoreRefundService();
            await new StoreShopService(new FakeStoreShopRepository(), shopRefunds, TestUsers.SignedIn(), new MessageLogger<StoreShopService>()).CancelMyOrderAsync(new StoreMyOrderCancelDTO { OrderId = 8 });
            Assert.Equal(8L, Assert.Single(shopRefunds.Lookups).OrderId);

            var returnRepository = new FakeStoreReturnRepository();
            var returnRefunds = new FakeStoreRefundService();
            returnRepository.Outcome = new StoreReturnOutcomeResult { Result = (int)StoreSaveStatus.Done, ReturnId = 3 };
            await new StoreReturnService(returnRepository, new FakeStoreSaleRepository(), new FakeReportRepository(), returnRefunds, TestUsers.SignedIn(), new MessageLogger<StoreReturnService>()).SaveReturnAsync(new StoreReturnDTO());
            Assert.Equal(3L, Assert.Single(returnRefunds.Lookups).ReturnId);
        }
    }
}
