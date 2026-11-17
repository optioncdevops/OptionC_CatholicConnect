namespace CatholicConnect.Donor.Application.Tests.Services.Commitment
{
    /// <summary>
    /// Tests of CommitmentService: the reads, the 404 of an event the caller cannot pledge to, and the mapping of every outcome of the save and
    /// the delete (another donor's pledge, a group the caller has not joined, items of another event or inactive, a paid money pledge; a failure
    /// is never reported as saved).
    /// </summary>
    public class CommitmentServiceTests
    {
        private readonly FakeCommitmentRepository _repository = new();

        private CommitmentService Service()
        {
            return new CommitmentService(_repository, new UserContextData { UserId = 1396, OrganizationId = 1040, RoleId = 3 }, NullLogger<CommitmentService>.Instance);
        }

        private static PledgeSaveDTO Save()
        {
            return new PledgeSaveDTO { EventId = 27, Lines = [new PledgeLineDTO { ItemId = 32, Quantity = 5, CommittedOn = DateTime.Today }] };
        }

        /// <summary>My Commitments lists item and money pledges.</summary>
        [Fact]
        public async Task GetMineAsync_ReturnsThePage()
        {
            var result = await Service().GetMineAsync(new CommitmentQueryDTO());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(2, Assert.IsType<PagedResult<CommitmentResult>>(result.ResultData).TotalCount);
        }

        /// <summary>The event picker answers the events.</summary>
        [Fact]
        public async Task GetEventPickerAsync_ReturnsTheEvents()
        {
            var result = await Service().GetEventPickerAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Single(Assert.IsType<List<CommitmentEventResult>>(result.ResultData));
        }

        /// <summary>The pledge form of an event the caller can pledge to.</summary>
        [Fact]
        public async Task GetPledgeFormAsync_Known_ReturnsTheForm()
        {
            var result = await Service().GetPledgeFormAsync(27);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.IsType<PledgeFormResult>(result.ResultData);
            Assert.Equal(27, _repository.LastInput);
        }

        /// <summary>An event of another organisation (or deleted, or not fund-raising) answers 404.</summary>
        [Fact]
        public async Task GetPledgeFormAsync_NotTheCallersEvent_ReturnsNotFound()
        {
            _repository.Form = null;

            var result = await Service().GetPledgeFormAsync(15);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        /// <summary>A failed read is a 500.</summary>
        [Fact]
        public async Task Reads_RepositoryThrows_ReturnInternalServerError()
        {
            _repository.Throws = true;

            Assert.Equal(ErrorCodes.InternalServerError, (await Service().GetMineAsync(new CommitmentQueryDTO())).StatusCode);
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().GetEventPickerAsync()).StatusCode);
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().GetPledgeFormAsync(27)).StatusCode);
        }

        /// <summary>Every outcome of the save maps to its status and message.</summary>
        /// <param name="outcome">The outcome code.</param>
        /// <param name="status">The status.</param>
        /// <param name="message">The message.</param>
        [Theory]
        [InlineData(DonationOutcome.Done, ErrorCodes.Success, ErrorMessages.SavedSuccessfully)]
        [InlineData(DonationOutcome.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(DonationOutcome.InvalidReference, ErrorCodes.UnprocessableEntity, DonorMessages.PledgeItemsInvalid)]
        [InlineData(DonationOutcome.Paid, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task SavePledgesAsync_Outcome_MapsToStatus(DonationOutcome outcome, int status, string message)
        {
            _repository.Outcome = (int)outcome;
            var input = Save();

            var result = await Service().SavePledgesAsync(input);

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Same(input, _repository.LastInput);
            Assert.Equal(outcome == DonationOutcome.Done, result.ResultData is CommitmentSaveResult);
        }

        /// <summary>A group the caller has not joined is refused by the procedure (NotFound) and answers 404, nothing saved.</summary>
        [Fact]
        public async Task SavePledgesAsync_GroupNotJoined_ReturnsNotFound()
        {
            _repository.Outcome = (int)DonationOutcome.NotFound;
            var input = Save();
            input.DonorTypeId = 2;
            input.GroupId = 99;

            var result = await Service().SavePledgesAsync(input);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Null(result.ResultData);
        }

        /// <summary>A failed save is a 500, never "saved".</summary>
        [Fact]
        public async Task SavePledgesAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().SavePledgesAsync(Save());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        /// <summary>Every outcome of the delete maps to its status and message: another donor's pledge 404, a paid money pledge 422.</summary>
        /// <param name="outcome">The outcome code.</param>
        /// <param name="status">The status.</param>
        /// <param name="message">The message.</param>
        [Theory]
        [InlineData(DonationOutcome.Done, ErrorCodes.Success, ErrorMessages.DeleteSuccess)]
        [InlineData(DonationOutcome.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(DonationOutcome.Paid, ErrorCodes.UnprocessableEntity, DonorMessages.PledgePaid)]
        [InlineData(DonationOutcome.InvalidReceiver, ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)]
        public async Task DeleteMineAsync_Outcome_MapsToStatus(DonationOutcome outcome, int status, string message)
        {
            _repository.Outcome = (int)outcome;

            var result = await Service().DeleteMineAsync(new CommitmentDeleteDTO { DonationId = 281 });

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        /// <summary>A failed delete is a 500.</summary>
        [Fact]
        public async Task DeleteMineAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            Assert.Equal(ErrorCodes.InternalServerError, (await Service().DeleteMineAsync(new CommitmentDeleteDTO { CommitmentId = 9 })).StatusCode);
        }
    }
}
