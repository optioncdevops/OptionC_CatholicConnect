namespace CatholicConnect.Donor.Application.Tests.Services.Pledge
{
    /// <summary>
    /// Tests of PledgeService: the lists, the 404 of another organisation's pledge on the confirmation page, and the mapping of every outcome of
    /// the confirmation (another organisation's pledge 404, a receiver who is not an Admin 422; a failure is never reported as saved).
    /// </summary>
    public class PledgeServiceTests
    {
        private readonly FakePledgeRepository _repository = new();

        private PledgeService Service()
        {
            return new PledgeService(_repository, new UserContextData { UserId = 7, OrganizationId = 1030, RoleId = 2 }, NullLogger<PledgeService>.Instance);
        }

        private static PledgeConfirmDTO Confirm()
        {
            return new PledgeConfirmDTO { EventId = 15, Lines = [new ReceiptLineDTO { CommitmentId = 9, Quantity = 4, EstimatedAmount = 20m, ReceivedBy = 7 }] };
        }

        /// <summary>The pledges list and the status answer their pages.</summary>
        [Fact]
        public async Task Lists_ReturnThePages()
        {
            var list = await Service().GetListAsync(new PledgeQueryDTO { EventId = 15 });
            Assert.Equal(ErrorCodes.Success, list.StatusCode);
            Assert.Single(Assert.IsType<PagedResult<PledgeResult>>(list.ResultData).Items);

            var status = await Service().GetStatusAsync(new PledgeStatusQueryDTO());
            Assert.Equal(ErrorCodes.Success, status.StatusCode);
            Assert.Equal(0, Assert.Single(Assert.IsType<PagedResult<PledgeStatusResult>>(status.ResultData).Items).YetToReceive);
        }

        /// <summary>The confirmation page of a donor with open pledges.</summary>
        [Fact]
        public async Task GetConfirmationAsync_Known_ReturnsThePage()
        {
            var query = new PledgeConfirmationQueryDTO { DonorId = 1273, EventId = 15 };

            var result = await Service().GetConfirmationAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Single(Assert.IsType<PledgeConfirmationResult>(result.ResultData).Pledges);
            Assert.Same(query, _repository.LastInput);
        }

        /// <summary>Another organisation's pledge (or nothing open) answers 404.</summary>
        [Fact]
        public async Task GetConfirmationAsync_AnotherOrganization_ReturnsNotFound()
        {
            _repository.Confirmation = null;

            var result = await Service().GetConfirmationAsync(new PledgeConfirmationQueryDTO { DonorId = 1396, EventId = 27 });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
        }

        /// <summary>A failed read is a 500.</summary>
        [Fact]
        public async Task Reads_RepositoryThrows_ReturnInternalServerError()
        {
            _repository.Throws = true;

            Assert.Equal(ErrorCodes.InternalServerError, (await Service().GetListAsync(new PledgeQueryDTO())).StatusCode);
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().GetStatusAsync(new PledgeStatusQueryDTO())).StatusCode);
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().GetConfirmationAsync(new PledgeConfirmationQueryDTO())).StatusCode);
        }

        /// <summary>Every outcome of the confirmation maps to its status and message.</summary>
        /// <param name="outcome">The outcome code.</param>
        /// <param name="status">The status.</param>
        /// <param name="message">The message.</param>
        [Theory]
        [InlineData(DonationOutcome.Done, ErrorCodes.Success, ErrorMessages.SavedSuccessfully)]
        [InlineData(DonationOutcome.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(DonationOutcome.InvalidReceiver, ErrorCodes.UnprocessableEntity, DonorMessages.ReceiverNotAdmin)]
        [InlineData(DonationOutcome.InvalidReference, ErrorCodes.UnprocessableEntity, DonorMessages.PledgeItemsInvalid)]
        [InlineData(DonationOutcome.Paid, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task ConfirmAsync_Outcome_MapsToStatus(DonationOutcome outcome, int status, string message)
        {
            _repository.Outcome = (int)outcome;
            var input = Confirm();

            var result = await Service().ConfirmAsync(input);

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Same(input, _repository.LastInput);
            Assert.Equal(outcome == DonationOutcome.Done, result.ResultData is PledgeConfirmSaveResult);
        }

        /// <summary>A failed confirmation is a 500, never "saved".</summary>
        [Fact]
        public async Task ConfirmAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().ConfirmAsync(Confirm());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }
    }
}
