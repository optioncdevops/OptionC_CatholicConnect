namespace CatholicConnect.Donor.Application.Tests.Services.Giving
{
    /// <summary>
    /// Tests of GivingService: the form (CanPay from the gateway with the set-up of the organisation given to, 404, 500) and every path of the
    /// save (not the caller's 404, payment not available 422, the outcomes of the create, a schedule saved Pending without a charge, a one-time
    /// donation charged and its result applied: Funded 201, Rejected 422 with its reason, Processing 201, a refused apply 500, a failing gateway
    /// 500). A failure is never reported as saved.
    /// </summary>
    public partial class GivingServiceTests
    {
        private readonly FakeGivingRepository _repository = new();

        private readonly FakePaymentRepository _payments = new();

        private readonly FakePaymentGateway _gateway = new();

        /// <summary>Builds the service as donor 1396.</summary>
        /// <returns>The service.</returns>
        private GivingService Service()
        {
            return new GivingService(_repository, _payments, _gateway, new UserContextData { UserId = 1396, OrganizationId = 1040, RoleId = 3 }, NullLogger<GivingService>.Instance);
        }

        /// <summary>A one-time event donation of 100.00.</summary>
        /// <returns>The input.</returns>
        private static DonationSaveDTO OneTime()
        {
            return new DonationSaveDTO { EventId = 27, Amount = 100m };
        }

        /// <summary>The form of the caller's event answers 200 with CanPay from the gateway, given the set-up of the organisation.</summary>
        /// <param name="ready">The gateway's answer.</param>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public async Task GetDonationFormAsync_Known_ReturnsTheFormWithCanPay(bool ready)
        {
            _gateway.Ready = ready;

            var result = await Service().GetDonationFormAsync(new DonationTargetDTO { EventId = 27 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Equal(ready, Assert.IsType<DonationFormResult>(result.ResultData).CanPay);
            Assert.Equal(55, _gateway.LastSetup!.ProviderOrganizationId);
        }

        /// <summary>An event or organisation that is not the caller's answers 404.</summary>
        [Fact]
        public async Task GetDonationFormAsync_NotTheCallers_ReturnsNotFound()
        {
            _repository.Form = null;

            var result = await Service().GetDonationFormAsync(new DonationTargetDTO { OrganizationId = 9 });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        /// <summary>A failed read is a 500.</summary>
        [Fact]
        public async Task GetDonationFormAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetDonationFormAsync(new DonationTargetDTO { EventId = 27 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        /// <summary>A save for an event or organisation that is not the caller's answers 404 and creates nothing.</summary>
        [Fact]
        public async Task SaveDonationAsync_NotTheCallers_ReturnsNotFoundAndCreatesNothing()
        {
            _repository.Form = null;

            var result = await Service().SaveDonationAsync(OneTime());

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.DoesNotContain(nameof(IGivingRepository.CreateAsync), _repository.Calls);
            Assert.Empty(_gateway.Requests);
        }

        /// <summary>An organisation that cannot take the payment answers 422 and creates nothing.</summary>
        [Fact]
        public async Task SaveDonationAsync_CannotPay_ReturnsUnprocessableAndCreatesNothing()
        {
            _gateway.Ready = false;

            var result = await Service().SaveDonationAsync(OneTime());

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(DonorMessages.PaymentNotAvailable, result.StatusMessage);
            Assert.DoesNotContain(nameof(IGivingRepository.CreateAsync), _repository.Calls);
        }

        /// <summary>Every refused outcome of the create maps to its status and message, and nothing is charged.</summary>
        /// <param name="outcome">The outcome code.</param>
        /// <param name="status">The status.</param>
        /// <param name="message">The message.</param>
        [Theory]
        [InlineData(GivingOutcome.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(GivingOutcome.InvalidReference, ErrorCodes.UnprocessableEntity, DonorMessages.DonationDetailsInvalid)]
        [InlineData(GivingOutcome.InvalidState, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        [InlineData(GivingOutcome.Duplicate, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task SaveDonationAsync_RefusedOutcome_MapsAndChargesNothing(GivingOutcome outcome, int status, string message)
        {
            _repository.Outcome = (int)outcome;

            var result = await Service().SaveDonationAsync(OneTime());

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Empty(_gateway.Requests);
        }

        /// <summary>A schedule (frequencies 2 to 5) answers 201 "Saved Successfully." with its instalments Pending and charges nothing.</summary>
        /// <param name="frequency">The frequency.</param>
        [Theory]
        [InlineData(2)]
        [InlineData(3)]
        [InlineData(4)]
        [InlineData(5)]
        public async Task SaveDonationAsync_Schedule_IsSavedPendingWithoutACharge(int frequency)
        {
            var input = OneTime();
            input.DonationFrequency = frequency;

            var result = await Service().SaveDonationAsync(input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            var saved = Assert.IsType<GivingSaveResult>(result.ResultData);
            Assert.Equal(77, saved.ScheduleId);
            Assert.Equal((int)PaymentStatus.Pending, saved.PaymentStatusId);
            Assert.Empty(_gateway.Requests);
            Assert.Null(_payments.LastApply);
        }

        /// <summary>A schedule of a donor without a saved account is saved and answers the account page as RedirectUrl; a failure to open it keeps the save.</summary>
        /// <param name="fails">Whether the page cannot be opened.</param>
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task SaveDonationAsync_ScheduleWithoutAccount_OpensTheAccountPage(bool fails)
        {
            _gateway.HasStoredMethod = false;
            _gateway.SetupAnswer = new PaymentGatewayResult { PaymentStatusId = (int)PaymentStatus.Pending, RedirectUrl = "https://mm.example/profile#t" };
            _gateway.Throws = fails;
            var input = OneTime();
            input.DonationFrequency = 4;

            var result = await Service().SaveDonationAsync(input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            var saved = Assert.IsType<GivingSaveResult>(result.ResultData);
            Assert.Equal(fails ? null : "https://mm.example/profile#t", saved.RedirectUrl);
            Assert.Equal([nameof(IPaymentGateway.StartAccountSetupAsync)], _gateway.Methods);
            var request = Assert.Single(_gateway.Requests);
            Assert.True(request.IsRecurring);
            Assert.Equal((1396, 0), (request.PartnerUserId, request.DonationId));
            Assert.Null(_payments.LastApply);
        }

        /// <summary>A funded one-time donation answers 201 with the provider's reference; the charge carries the donation, the amount and the set-up ids.</summary>
        [Fact]
        public async Task SaveDonationAsync_OneTimeFunded_ReturnsCreatedWithTheReference()
        {
            var result = await Service().SaveDonationAsync(OneTime());

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(DonorMessages.PaymentSucceeded, result.StatusMessage);
            var saved = Assert.IsType<GivingSaveResult>(result.ResultData);
            Assert.Equal((int)PaymentStatus.Funded, saved.PaymentStatusId);
            Assert.Equal("STUB-1", saved.ProviderReference);
            Assert.Null(saved.FailedReason);
            var request = Assert.Single(_gateway.Requests);
            Assert.Equal((501, 100m, 1040, 55, 66), (request.DonationId, request.Amount, request.OrganizationId, request.ProviderOrganizationId!.Value, request.ProviderUserId!.Value));
            Assert.Equal((501, (int)PaymentStatus.Funded, "STUB-1"), (_payments.LastApply!.DonationId, _payments.LastApply.PaymentStatusId, _payments.LastApply.ProviderReference));
        }

        /// <summary>A rejected one-time donation answers 422 "Your Payment Was Rejected." with the reason applied to the donation.</summary>
        [Fact]
        public async Task SaveDonationAsync_OneTimeRejected_ReturnsUnprocessableWithTheReason()
        {
            _gateway.Answer = new PaymentGatewayResult { PaymentStatusId = (int)PaymentStatus.Rejected, ProviderReference = "STUB-2", FailedReason = DonorMessages.StubPaymentRejected };

            var result = await Service().SaveDonationAsync(OneTime());

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(DonorMessages.PaymentRejected, result.StatusMessage);
            var saved = Assert.IsType<GivingSaveResult>(result.ResultData);
            Assert.Equal((int)PaymentStatus.Rejected, saved.PaymentStatusId);
            Assert.Equal(DonorMessages.StubPaymentRejected, saved.FailedReason);
            Assert.Equal(DonorMessages.StubPaymentRejected, _payments.LastApply!.FailedReason);
        }

        /// <summary>A payment the provider is still processing answers 201 "Your Payment Is Being Processed.".</summary>
        [Fact]
        public async Task SaveDonationAsync_OneTimeProcessing_ReturnsCreatedProcessing()
        {
            _gateway.Answer = new PaymentGatewayResult { PaymentStatusId = (int)PaymentStatus.Processing, ProviderReference = "STUB-3" };

            var result = await Service().SaveDonationAsync(OneTime());

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(DonorMessages.PaymentProcessing, result.StatusMessage);
        }

        /// <summary>A gateway result the procedure refuses is a 500, never "saved".</summary>
        [Fact]
        public async Task SaveDonationAsync_ApplyRefused_ReturnsInternalServerError()
        {
            _payments.Outcome = (int)GivingOutcome.InvalidState;

            var result = await Service().SaveDonationAsync(OneTime());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.SaveFailed, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        /// <summary>A failing gateway or repository is a 500 (the donation stays Pending).</summary>
        [Fact]
        public async Task SaveDonationAsync_Throws_ReturnsInternalServerError()
        {
            _gateway.Throws = true;
            var gatewayFailure = await Service().SaveDonationAsync(OneTime());
            _gateway.Throws = false;
            _repository.Throws = true;
            var repositoryFailure = await Service().SaveDonationAsync(OneTime());

            Assert.Equal(ErrorCodes.InternalServerError, gatewayFailure.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, gatewayFailure.StatusMessage);
            Assert.Null(_payments.LastApply);
            Assert.Equal(ErrorCodes.InternalServerError, repositoryFailure.StatusCode);
        }
    }
}
