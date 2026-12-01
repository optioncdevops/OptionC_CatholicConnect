namespace CatholicConnect.Donor.Application.Tests.Services.Payment
{
    /// <summary>
    /// Tests of PaymentService (contract v3 sections 3 and 4): the void and full refund of an Admin (not found, already reversed, wrong status,
    /// done, refused by MattMoney, failure) and the webhook (wrong path, missing reference, unknown payment, wrong OrgKey, the status mapping, the
    /// outcomes and a failure answered 503).
    /// </summary>
    public class PaymentServiceTests
    {
        private const string PathKey = "webhook-path-key-of-at-least-32-characters";

        private readonly FakePaymentRepository _repository = new();

        private readonly FakePaymentProviderRepository _providers = new();

        private readonly FakePaymentGateway _gateway = new();

        /// <summary>Builds the service with a webhook path key and a passphrase.</summary>
        /// <returns>The service.</returns>
        private PaymentService Service()
        {
            return new PaymentService(_repository, _providers, _gateway, Options.Create(new PaymentGatewaySetting { WebhookPathKey = PathKey }), Options.Create(new MattMoneySetting { OrgKeyEncryptionKey = new string('k', 40) }), NullLogger<PaymentService>.Instance);
        }

        /// <summary>A webhook body.</summary>
        /// <param name="json">The JSON text.</param>
        /// <returns>The element.</returns>
        private static JsonElement Body(string json)
        {
            return JsonDocument.Parse(json).RootElement;
        }

        /// <summary>The state of a Funded donation allows a void and a refund; a Processing one only a void; a reversed one neither; a cash one is 404.</summary>
        [Fact]
        public async Task GetReversalAsync_TellsWhatApplies()
        {
            var funded = Assert.IsType<PaymentReversalStateResult>((await Service().GetReversalAsync(new PaymentReversalKeyDTO { DonationId = 501 })).ResultData);
            _repository.Source!.PaymentStatusId = (int)PaymentStatus.Processing;
            var processing = Assert.IsType<PaymentReversalStateResult>((await Service().GetReversalAsync(new PaymentReversalKeyDTO { DonationId = 501 })).ResultData);
            _repository.Source.HasReversal = true;
            var reversed = Assert.IsType<PaymentReversalStateResult>((await Service().GetReversalAsync(new PaymentReversalKeyDTO { DonationId = 501 })).ResultData);
            _repository.Source = null;
            var cash = await Service().GetReversalAsync(new PaymentReversalKeyDTO { DonationId = 9 });

            Assert.Equal((true, true), (funded.CanVoid, funded.CanRefund));
            Assert.Equal((true, false), (processing.CanVoid, processing.CanRefund));
            Assert.Equal((false, false), (reversed.CanVoid, reversed.CanRefund));
            Assert.Equal((ErrorCodes.NotFound, ErrorMessages.NoRecordFound), (cash.StatusCode, cash.StatusMessage));
        }

        /// <summary>A refund of a Funded donation is done: MattMoney is asked for the full amount and the attempt recorded.</summary>
        [Fact]
        public async Task ReverseAsync_Refund_Done()
        {
            var result = await Service().ReverseAsync(new PaymentReversalKeyDTO { DonationId = 501 }, PaymentLimits.ReversalRefund);

            Assert.Equal((ErrorCodes.Success, DonorMessages.PaymentRefunded), (result.StatusCode, result.StatusMessage));
            var request = Assert.Single(_gateway.Reversals);
            Assert.Equal((PaymentLimits.ReversalRefund, 25m), (request.Kind, request.Source.Amount));
            var claim = Assert.Single(_repository.ReversalClaims);
            Assert.Equal((501, PaymentLimits.ReversalRefund), (claim.DonationId, claim.Kind));
            var recorded = Assert.Single(_repository.Reversals);
            Assert.Equal((0, "313991068494888", 7), (recorded.StatusCode, recorded.ProviderReference, recorded.RefundId));
            Assert.Equal((int)PaymentStatus.Reversal, Assert.IsType<PaymentReversalResult>(result.ResultData).PaymentStatusId);
        }

        /// <summary>
        /// A second request while a void or refund is in progress (a double click, a second tab or Admin): 409 "A Void Or Refund Of This Payment
        /// Is Already In Progress." and MattMoney is never called, whether the read saw the claim or the claim itself lost the race.
        /// </summary>
        [Fact]
        public async Task ReverseAsync_InProgress_IsConflictAndNeverReachesMattMoney()
        {
            _repository.Source!.IsPending = true;
            var seen = await Service().ReverseAsync(new PaymentReversalKeyDTO { DonationId = 501 }, PaymentLimits.ReversalVoid);
            _repository.Source.IsPending = false;
            _repository.ClaimOutcome = (int)GivingOutcome.Duplicate;
            var raced = await Service().ReverseAsync(new PaymentReversalKeyDTO { DonationId = 501 }, PaymentLimits.ReversalVoid);

            Assert.Equal((ErrorCodes.Conflict, DonorMessages.PaymentReversalInProgress), (seen.StatusCode, seen.StatusMessage));
            Assert.Equal((ErrorCodes.Conflict, DonorMessages.PaymentReversalInProgress), (raced.StatusCode, raced.StatusMessage));
            Assert.Single(_repository.ReversalClaims);
            Assert.Empty(_gateway.Reversals);
            Assert.Empty(_repository.Reversals);
        }

        /// <summary>The claim re-checks the donation: gone (2) is 404, a status changed meanwhile (3) is 422; MattMoney is never called.</summary>
        [Fact]
        public async Task ReverseAsync_ClaimRefused_NeverReachesMattMoney()
        {
            _repository.ClaimOutcome = (int)GivingOutcome.NotFound;
            var gone = await Service().ReverseAsync(new PaymentReversalKeyDTO { DonationId = 501 }, PaymentLimits.ReversalRefund);
            _repository.ClaimOutcome = (int)GivingOutcome.InvalidState;
            var changed = await Service().ReverseAsync(new PaymentReversalKeyDTO { DonationId = 501 }, PaymentLimits.ReversalRefund);

            Assert.Equal((ErrorCodes.NotFound, ErrorMessages.NoRecordFound), (gone.StatusCode, gone.StatusMessage));
            Assert.Equal((ErrorCodes.UnprocessableEntity, DonorMessages.PaymentNotReversible), (changed.StatusCode, changed.StatusMessage));
            Assert.Empty(_gateway.Reversals);
        }

        /// <summary>The state of a donation with a void or refund in progress offers neither button.</summary>
        [Fact]
        public async Task GetReversalAsync_InProgress_OffersNothing()
        {
            _repository.Source!.IsPending = true;

            var state = Assert.IsType<PaymentReversalStateResult>((await Service().GetReversalAsync(new PaymentReversalKeyDTO { DonationId = 501 })).ResultData);

            Assert.Equal((true, false, false), (state.IsPending, state.CanVoid, state.CanRefund));
        }

        /// <summary>A void that MattMoney refuses is recorded and answered 422 with MattMoney's message.</summary>
        [Fact]
        public async Task ReverseAsync_RefusedByMattMoney_Is422WithTheMessage()
        {
            _gateway.Reversal = new PaymentReversalGatewayResult { StatusCode = 2, StatusMessage = "This transaction is eligible for Refund, not Void." };

            var result = await Service().ReverseAsync(new PaymentReversalKeyDTO { DonationId = 501 }, PaymentLimits.ReversalVoid);

            Assert.Equal((ErrorCodes.UnprocessableEntity, DonorMessages.PaymentReversalRefused), (result.StatusCode, result.StatusMessage));
            Assert.Equal("This transaction is eligible for Refund, not Void.", Assert.IsType<PaymentReversalResult>(result.ResultData).ProviderMessage);
            Assert.Single(_repository.Reversals);
        }

        /// <summary>A donation that is not of the Admin's organisation: 404, nothing sent.</summary>
        [Fact]
        public async Task ReverseAsync_NotFound()
        {
            _repository.Source = null;

            var result = await Service().ReverseAsync(new PaymentReversalKeyDTO { DonationId = 9 }, PaymentLimits.ReversalVoid);

            Assert.Equal((ErrorCodes.NotFound, ErrorMessages.NoRecordFound), (result.StatusCode, result.StatusMessage));
            Assert.Empty(_gateway.Reversals);
        }

        /// <summary>An already reversed payment: 409.</summary>
        [Fact]
        public async Task ReverseAsync_AlreadyReversed_IsConflict()
        {
            _repository.Source!.HasReversal = true;

            var result = await Service().ReverseAsync(new PaymentReversalKeyDTO { DonationId = 501 }, PaymentLimits.ReversalRefund);

            Assert.Equal((ErrorCodes.Conflict, DonorMessages.PaymentAlreadyReversed), (result.StatusCode, result.StatusMessage));
        }

        /// <summary>A refund of a Processing payment, or a void of a Rejected one: 422, nothing sent.</summary>
        [Fact]
        public async Task ReverseAsync_WrongStatus_IsUnprocessable()
        {
            _repository.Source!.PaymentStatusId = (int)PaymentStatus.Processing;
            var refund = await Service().ReverseAsync(new PaymentReversalKeyDTO { DonationId = 501 }, PaymentLimits.ReversalRefund);
            _repository.Source.PaymentStatusId = (int)PaymentStatus.Rejected;
            var voided = await Service().ReverseAsync(new PaymentReversalKeyDTO { DonationId = 501 }, PaymentLimits.ReversalVoid);

            Assert.Equal((ErrorCodes.UnprocessableEntity, DonorMessages.PaymentNotReversible), (refund.StatusCode, refund.StatusMessage));
            Assert.Equal(ErrorCodes.UnprocessableEntity, voided.StatusCode);
            Assert.Empty(_gateway.Reversals);
        }

        /// <summary>MattMoney unreachable or rate-limiting is 503 "The Payment Provider Is Not Available. Please Try Again Later."; another failure 500.</summary>
        [Fact]
        public async Task ReverseAsync_Throws_IsServiceUnavailableOrInternalServerError()
        {
            _gateway.Throws = true;
            var provider = await Service().ReverseAsync(new PaymentReversalKeyDTO { DonationId = 501 }, PaymentLimits.ReversalVoid);
            _gateway.Throws = false;
            _repository.Throws = true;
            var result = await Service().ReverseAsync(new PaymentReversalKeyDTO { DonationId = 501 }, PaymentLimits.ReversalVoid);

            Assert.Equal((DonorErrorCodes.ServiceUnavailable, DonorMessages.PaymentProviderUnavailable), (provider.StatusCode, provider.StatusMessage));
            Assert.Equal((ErrorCodes.InternalServerError, ErrorMessages.InternalServerError), (result.StatusCode, result.StatusMessage));
        }

        /// <summary>A wrong or missing path key is 404 and nothing is read.</summary>
        [Theory]
        [InlineData(null)]
        [InlineData("wrong-key")]
        public async Task ApplyWebhookAsync_WrongPath_IsNotFound(string? key)
        {
            var result = await Service().ApplyWebhookAsync(key, Body("{\"TransRefID\":1}"));

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Empty(_repository.Webhooks);
        }

        /// <summary>An update without TransRefID is 422 (not sent again).</summary>
        [Fact]
        public async Task ApplyWebhookAsync_NoReference_IsUnprocessable()
        {
            var result = await Service().ApplyWebhookAsync(PathKey, Body("{\"Custom1\":\"ORG-KEY\"}"));

            Assert.Equal((ErrorCodes.UnprocessableEntity, DonorMessages.PaymentStatusIgnored), (result.StatusCode, result.StatusMessage));
        }

        /// <summary>An unknown reference is 503 so MattMoney sends it again.</summary>
        [Fact]
        public async Task ApplyWebhookAsync_UnknownReference_Is503()
        {
            _repository.Found = null;

            var result = await Service().ApplyWebhookAsync(PathKey, Body("{\"TransRefID\":313991068494501,\"Custom1\":\"ORG-KEY\"}"));

            Assert.Equal((DonorErrorCodes.ServiceUnavailable, DonorMessages.PaymentNotKnownYet), (result.StatusCode, result.StatusMessage));
        }

        /// <summary>An update whose Custom1 is not the organisation's OrgKey is 403 and never applied.</summary>
        [Fact]
        public async Task ApplyWebhookAsync_WrongOrgKey_IsForbidden()
        {
            var result = await Service().ApplyWebhookAsync(PathKey, Body("{\"TransRefID\":313991068494501,\"Transaction_Type\":1,\"Transaction_Data_Type\":0,\"Custom1\":\"OTHER-KEY\"}"));

            Assert.Equal((ErrorCodes.Forbidden, ErrorMessages.Forbidden), (result.StatusCode, result.StatusMessage));
            Assert.Empty(_repository.Webhooks);
        }

        /// <summary>The status mapping of a sale, a void, a refund and a return (numbers or strings accepted).</summary>
        [Theory]
        [InlineData("{\"Transaction_Type\":1,\"Transaction_Data_Type\":0}", 3)]
        [InlineData("{\"Transaction_Type\":\"1\",\"Transaction_Data_Type\":\"0\",\"Decline_Reason\":\"Insufficient funds\"}", 2)]
        [InlineData("{\"Transaction_Type\":1,\"Transaction_Data_Type\":1,\"ACH_Transaction_Status\":3}", 3)]
        [InlineData("{\"Transaction_Type\":1,\"Transaction_Data_Type\":1,\"ACH_Transaction_Status\":7}", 1)]
        [InlineData("{\"Transaction_Type\":1,\"Transaction_Data_Type\":1,\"ACH_Transaction_Status\":3,\"ACH_Dispute_Code\":\"R10\"}", 6)]
        [InlineData("{\"Transaction_Type\":1,\"Transaction_Data_Type\":1,\"ACH_Reversal_Date\":\"2026-11-30T00:00:00\"}", 5)]
        [InlineData("{\"Transaction_Type\":3}", 4)]
        [InlineData("{\"Transaction_Type\":2}", 5)]
        [InlineData("{\"Transaction_Type\":5,\"ACH_Reject_Reason_1\":\"Account closed\"}", 2)]
        public async Task ApplyWebhookAsync_MapsTheStatus(string fields, int expected)
        {
            ArgumentNullException.ThrowIfNull(fields);
            string json = fields.Replace("{", "{\"TransRefID\":313991068494501,\"Custom1\":\"ORG-KEY\",", StringComparison.Ordinal);

            var result = await Service().ApplyWebhookAsync(PathKey, Body(json));

            Assert.Equal((ErrorCodes.Success, DonorMessages.PaymentStatusUpdated), (result.StatusCode, result.StatusMessage));
            var applied = Assert.Single(_repository.Webhooks);
            Assert.Equal(("313991068494501", expected), (applied.ProviderReference, applied.PaymentStatusId));
            Assert.Equal(expected == 2, applied.FailedReason is not null);
        }

        /// <summary>A reference of a void is Cancelled whatever the type says; an unknown type is acknowledged and ignored.</summary>
        [Fact]
        public async Task ApplyWebhookAsync_VoidReference_AndIgnoredType()
        {
            _repository.Found = new PaymentReferenceResult { DonationId = 501, OrganizationId = 1040, Kind = PaymentLimits.ReversalVoid };
            await Service().ApplyWebhookAsync(PathKey, Body("{\"TransRefID\":77,\"Custom1\":\"ORG-KEY\",\"Transaction_Type\":1}"));
            _repository.Found = new PaymentReferenceResult { DonationId = 501, OrganizationId = 1040, Kind = PaymentLimits.ReferenceSale };
            var ignored = await Service().ApplyWebhookAsync(PathKey, Body("{\"TransRefID\":78,\"Custom1\":\"ORG-KEY\",\"Transaction_Type\":4}"));

            Assert.Equal((int)PaymentStatus.Cancelled, Assert.Single(_repository.Webhooks).PaymentStatusId);
            Assert.Equal((ErrorCodes.Success, DonorMessages.PaymentStatusIgnored), (ignored.StatusCode, ignored.StatusMessage));
        }

        /// <summary>A repeat is 200 "Payment Status Already Received."; a move the transitions refuse is 200 "Payment Status Ignored.".</summary>
        [Theory]
        [InlineData((int)GivingOutcome.Duplicate, DonorMessages.PaymentStatusAlreadyReceived)]
        [InlineData((int)GivingOutcome.InvalidState, DonorMessages.PaymentStatusIgnored)]
        public async Task ApplyWebhookAsync_Outcomes(int outcome, string message)
        {
            _repository.Outcome = outcome;

            var result = await Service().ApplyWebhookAsync(PathKey, Body("{\"TransRefID\":1,\"Custom1\":\"ORG-KEY\",\"Transaction_Type\":3}"));

            Assert.Equal((ErrorCodes.Success, message), (result.StatusCode, result.StatusMessage));
        }

        /// <summary>A failure is 503 so MattMoney sends the update again.</summary>
        [Fact]
        public async Task ApplyWebhookAsync_Throws_Is503()
        {
            _repository.Throws = true;

            var result = await Service().ApplyWebhookAsync(PathKey, Body("{\"TransRefID\":1,\"Custom1\":\"ORG-KEY\",\"Transaction_Type\":3}"));

            Assert.Equal((DonorErrorCodes.ServiceUnavailable, ErrorMessages.InternalServerError), (result.StatusCode, result.StatusMessage));
        }
    }
}
