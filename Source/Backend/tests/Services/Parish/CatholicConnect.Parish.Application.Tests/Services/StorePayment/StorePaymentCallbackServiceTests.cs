namespace CatholicConnect.Parish.Application.Tests.Services.StorePayment
{
    /// <summary>
    /// Tests for <see cref="StorePaymentCallbackService"/>: the signature check (valid, bad, tampered, wrong secret), the application of a verified callback with every outcome of
    /// the procedure (applied, repeated, ignored, unknown, refused for a reference or an amount), the body hash and the failure code passed to the procedure, the idempotent repeat that
    /// applies and notifies nothing twice, the member notification, the automatic refund of a double or late payment, and the 500 that makes the provider try again.
    /// </summary>
    public class StorePaymentCallbackServiceTests
    {
        private const string Secret = "unit-test-callback-secret-0123456789-abcdef";

        private readonly FakeStorePaymentRepository _repository = new();
        private readonly FakeStoreOrderRepository _orders = new();
        private readonly FakeStoreRefundService _refunds = new();
        private readonly StorePaymentCallbackContext _context = new();
        private readonly MessageLogger<StorePaymentCallbackService> _logger = new();

        /// <summary>Creates the service over the fakes.</summary>
        /// <param name="secret">The callback secret of the settings.</param>
        /// <returns>The service.</returns>
        private StorePaymentCallbackService Service(string secret = Secret)
        {
            var verifier = new PaymentSignatureVerifier(Options.Create(new PaymentGatewaySetting { CallbackSecret = secret }), TimeProvider.System);
            return new StorePaymentCallbackService(_repository, _orders, _refunds, verifier, _context, _logger);
        }

        /// <summary>Builds a callback body.</summary>
        /// <param name="status">The payment status.</param>
        /// <returns>The callback.</returns>
        private static StorePaymentCallbackDTO Callback(int status = 3)
        {
            return new StorePaymentCallbackDTO { ProviderReference = "FAKE-41", PaymentId = 41, PartnerUserId = 7, PaymentStatusId = status };
        }

        /// <summary>A body signed with the secret passes; a changed body, a wrong signature, a missing one and a short secret are all refused with 401 and the fixed text.</summary>
        [Fact]
        public void CheckSignature_ValidTamperedAndBad()
        {
            const string body = "{\"providerReference\":\"FAKE-41\",\"paymentId\":41,\"paymentStatusId\":3}";
            string signature = PaymentSignatureVerifier.Sign(Secret, body);

            Assert.Equal(ErrorCodes.Success, Service().CheckSignature(signature, body).StatusCode);

            ResultArgs[] refused =
            [
                Service().CheckSignature(signature, body.Replace("41", "42", StringComparison.Ordinal)),
                Service().CheckSignature(PaymentSignatureVerifier.Sign("another-secret-another-secret-12345678", body), body),
                Service().CheckSignature(null, body),
                Service("short").CheckSignature(PaymentSignatureVerifier.Sign("short", body), body)
            ];

            Assert.All(refused, result =>
            {
                Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
                Assert.Equal(StorePaymentMessages.SignatureInvalid, result.StatusMessage);
            });
            Assert.DoesNotContain(_logger.Entries, entry => entry.Message.Contains(signature, StringComparison.Ordinal) || entry.Message.Contains("providerReference", StringComparison.Ordinal));
        }

        /// <summary>A Funded callback is applied with the reference, status, hash of the raw body and no amount of its own, tells the member, and refunds nothing.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Funded_IsAppliedAndTheMemberIsTold()
        {
            _context.BodyHash = SHA256.HashData(Encoding.UTF8.GetBytes("raw-body"));

            var result = await Service().ApplyCallbackAsync(Callback());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(StorePaymentMessages.CallbackApplied, result.StatusMessage);
            var applied = Assert.IsType<StorePaymentEventDTO>(_repository.ReceivedArgument);
            Assert.Equal(41, applied.AttemptId);
            Assert.Equal("FAKE-41", applied.GatewayReference);
            Assert.Equal(3, applied.GatewayStatus);
            Assert.Equal(_context.BodyHash, applied.BodyHash);
            Assert.Null(applied.FailureCode);
            var note = Assert.Single(_orders.Notifications);
            Assert.Equal(31, note.ToUserId);
            Assert.Equal(StorePaymentNotificationContents.PaidTitle, note.Title);
            Assert.Contains("O-000007", note.Content, StringComparison.Ordinal);
            Assert.Empty(_refunds.Lookups);
        }

        /// <summary>Without a body hash from the filter the service still passes a 32-byte hash, and a Rejected callback carries the fixed card-declined code.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Rejected_CarriesTheFixedFailureCodeAndAHash()
        {
            _repository.EventOutcome = new StorePaymentEventResult { Result = 1, Outcome = 1 };

            await Service().ApplyCallbackAsync(new StorePaymentCallbackDTO { ProviderReference = "R", PaymentId = 41, PaymentStatusId = 2, FailedReason = "processor text" });

            var applied = Assert.IsType<StorePaymentEventDTO>(_repository.ReceivedArgument);
            Assert.Equal(StorePaymentLimits.BodyHashLength, applied.BodyHash.Length);
            Assert.Equal(StorePaymentLimits.FailureCardDeclined, applied.FailureCode);
            Assert.Empty(_orders.Notifications);
            Assert.DoesNotContain(_logger.Entries, entry => entry.Message.Contains("processor text", StringComparison.Ordinal));
        }

        /// <summary>A repeated callback (the procedure answers 2) answers 200 "already received", tells nobody and sends no refund; an ignored one answers 200 too.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Repeat_AndIgnored_Answer200AndApplyNothing()
        {
            _repository.EventOutcome = new StorePaymentEventResult { Result = 2, Outcome = 2, MarkedPaid = true, MemberUserId = 31, OrderNumber = "O-000007", ParishId = 12 };
            var repeat = await Service().ApplyCallbackAsync(Callback());
            _repository.EventOutcome = new StorePaymentEventResult { Result = 3, Outcome = 3 };
            var ignored = await Service().ApplyCallbackAsync(Callback(1));

            Assert.Equal(ErrorCodes.Success, repeat.StatusCode);
            Assert.Equal(StorePaymentMessages.CallbackAlreadyReceived, repeat.StatusMessage);
            Assert.Equal(ErrorCodes.Success, ignored.StatusCode);
            Assert.Equal(StorePaymentMessages.CallbackIgnored, ignored.StatusMessage);
            Assert.Empty(_orders.Notifications);
            Assert.Empty(_refunds.Lookups);
        }

        /// <summary>Each refusal of the procedure answers its fixed status and message: unknown 404, amount 422, reference of another payment 409, out of range 400.</summary>
        /// <param name="code">The procedure result.</param>
        /// <param name="status">The status code.</param>
        /// <param name="message">The message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData((int)StoreSaveStatus.NotFound, ErrorCodes.NotFound, StorePaymentMessages.PaymentNotFound)]
        [InlineData((int)StorePaymentRefusal.AmountMismatch, ErrorCodes.UnprocessableEntity, StorePaymentMessages.AmountMismatch)]
        [InlineData((int)StoreSaleStatus.KeyConflict, ErrorCodes.Conflict, StorePaymentMessages.CallbackRefused)]
        [InlineData((int)StoreSaveStatus.QuantityInvalid, ErrorCodes.BadRequest, StorePaymentMessages.CallbackInvalid)]
        public async Task Refusals_AnswerTheirStatusAndMessage(int code, int status, string message)
        {
            _repository.EventOutcome = new StorePaymentEventResult { Result = code };

            var result = await Service().ApplyCallbackAsync(Callback());

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Empty(_orders.Notifications);
            Assert.Empty(_refunds.Lookups);
        }

        /// <summary>A callback that is a double payment tells the member, and sends the automatic refund of the order in its parish.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task DoublePayment_NotifiesAndSendsTheRefund()
        {
            _repository.EventOutcome = new StorePaymentEventResult { Result = 1, OrderId = 7, ParishId = 12, OrderNumber = "O-000007", MemberUserId = 31, PaymentStatus = 2, RefundId = 9, RefundAmount = 25.50m };

            var result = await Service().ApplyCallbackAsync(Callback());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(StorePaymentNotificationContents.DoublePaidTitle, Assert.Single(_orders.Notifications).Title);
            var lookup = Assert.Single(_refunds.Lookups);
            Assert.Equal(7L, lookup.OrderId);
            Assert.Equal(12, lookup.ParishId);
        }

        /// <summary>A callback that is a late payment (the order is gone) says so, and sends the refund.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task LatePayment_NotifiesAndSendsTheRefund()
        {
            _repository.EventOutcome = new StorePaymentEventResult { Result = 1, OrderId = 7, ParishId = 12, OrderNumber = "O-000007", MemberUserId = 31, PaymentStatus = 0, RefundId = 9 };

            await Service().ApplyCallbackAsync(Callback());

            Assert.Equal(StorePaymentNotificationContents.LatePaidTitle, Assert.Single(_orders.Notifications).Title);
            Assert.Single(_refunds.Lookups);
        }

        /// <summary>A notification that fails is logged and never changes the answer, and the refund is still sent.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task NotificationFailure_NeverChangesTheAnswer()
        {
            _orders.NotifyThrows = true;
            _repository.EventOutcome = new StorePaymentEventResult { Result = 1, OrderId = 7, ParishId = 12, OrderNumber = "O-000007", MemberUserId = 31, MarkedPaid = true, RefundId = 9 };

            var result = await Service().ApplyCallbackAsync(Callback());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Contains(_logger.Entries, entry => entry.Level == LogLevel.Warning);
            Assert.Single(_refunds.Lookups);
        }

        /// <summary>A failing database answers 500 (so the provider sends the event again) and logs the attempt, never the reference.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task RepositoryThrows_Answers500AndLogsTheAttempt()
        {
            _repository.Throws = true;

            var result = await Service().ApplyCallbackAsync(Callback());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            var entry = Assert.Single(_logger.Entries, item => item.Level == LogLevel.Error);
            Assert.Contains("41", entry.Message, StringComparison.Ordinal);
            Assert.DoesNotContain("FAKE-41", entry.Message, StringComparison.Ordinal);
        }
    }
}
