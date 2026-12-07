namespace CatholicConnect.Donor.Application.Tests.Services.InHand
{
    /// <summary>
    /// Tests of InHandService: the form lists from three repositories, the 404 of another organisation's group or event, the offered items only,
    /// and the mapping of every outcome of the save (a failure is never reported as saved, legacy defect 3).
    /// </summary>
    public class InHandServiceTests
    {
        private readonly FakeInHandRepository _repository = new();
        private readonly FakeEventRepository _events = new();
        private readonly FakeCategoryRepository _categories = new();

        private InHandService Service()
        {
            return new InHandService(_repository, _events, _categories, new UserContextData { UserId = 7, OrganizationId = 1047, RoleId = 2 }, NullLogger<InHandService>.Instance);
        }

        private static InHandCreateDTO Cash()
        {
            return new InHandCreateDTO { DonorId = 1396, EventId = 27, DonationTypeId = 1, Amount = 10m };
        }

        /// <summary>The form lists combine the donors and groups, the not-deleted events and the categories.</summary>
        [Fact]
        public async Task GetFormDataAsync_ReturnsTheFourLists()
        {
            var result = await Service().GetFormDataAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var form = Assert.IsType<InHandFormResult>(result.ResultData);
            Assert.Single(form.Donors);
            Assert.Single(form.Groups);
            Assert.False(Assert.Single(form.Events).IsDeleted);
            Assert.Equal(false, _events.LastInput);
            Assert.NotEmpty(form.Categories);
        }

        /// <summary>A failure of any list is a 500.</summary>
        [Fact]
        public async Task GetFormDataAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            Assert.Equal(ErrorCodes.InternalServerError, (await Service().GetFormDataAsync()).StatusCode);
        }

        /// <summary>The members of a group of the organisation.</summary>
        [Fact]
        public async Task GetGroupMembersAsync_Known_ReturnsThem()
        {
            var result = await Service().GetGroupMembersAsync(17);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Single(Assert.IsType<List<InHandPersonResult>>(result.ResultData));
            Assert.Equal(17, _repository.LastInput);
        }

        /// <summary>Another organisation's group answers 404.</summary>
        [Fact]
        public async Task GetGroupMembersAsync_AnotherOrganizationsGroup_ReturnsNotFound()
        {
            _repository.Members = null;

            var result = await Service().GetGroupMembersAsync(99);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        /// <summary>Only the active items of a fund-raising event are offered.</summary>
        [Fact]
        public async Task GetEventItemsAsync_FundRaisingEvent_ReturnsTheActiveItems()
        {
            _events.Event = new EventDetailResult { EventId = 27, IsFundRaising = true, Items = [new EventItemResult { ItemId = 32, ItemName = "Water", RequiredQuantity = 100, IsActive = true }, new EventItemResult { ItemId = 33, ItemName = "Snacks", IsActive = false }] };

            var result = await Service().GetEventItemsAsync(27);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(32, Assert.Single(Assert.IsType<List<InHandItemResult>>(result.ResultData)).ItemId);
        }

        /// <summary>Another organisation's (or a deleted) event and a non-fund-raising event answer 404.</summary>
        [Fact]
        public async Task GetEventItemsAsync_UnknownOrNotFundRaising_ReturnsNotFound()
        {
            Assert.Equal(ErrorCodes.NotFound, (await Service().GetEventItemsAsync(99)).StatusCode);

            _events.Event = new EventDetailResult { EventId = 5, IsFundRaising = false };

            Assert.Equal(ErrorCodes.NotFound, (await Service().GetEventItemsAsync(5)).StatusCode);
        }

        /// <summary>A save answers 201 "Saved successfully." with the header and the account.</summary>
        [Fact]
        public async Task CreateAsync_Done_ReturnsCreated()
        {
            var input = Cash();

            var result = await Service().CreateAsync(input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(82, Assert.IsType<InHandSaveResult>(result.ResultData).InHandId);
            Assert.Same(input, _repository.LastInput);
        }

        /// <summary>A new-donor e-mail that already has an account: 200 with the message that says so.</summary>
        [Fact]
        public async Task CreateAsync_ExistingDonor_ReturnsOkWithTheExistingAccountMessage()
        {
            _repository.Outcome = (int)DonationOutcome.ExistingDonor;

            var result = await Service().CreateAsync(new InHandCreateDTO { IsNewDonor = true, FirstName = "Fiona", LastName = "Fictional", Email = "fiona@e2e.catholicconnect.local", PhoneNumber = "5551234567", EventId = 27, Amount = 5m });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(DonorMessages.InHandExistingDonor, result.StatusMessage);
            Assert.Equal(2200, Assert.IsType<InHandSaveResult>(result.ResultData).DonorId);
        }

        /// <summary>The refusals of the procedure and their statuses.</summary>
        /// <param name="outcome">The outcome code.</param>
        /// <param name="status">The status.</param>
        /// <param name="message">The message.</param>
        [Theory]
        [InlineData(DonationOutcome.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(DonationOutcome.InvalidReference, ErrorCodes.UnprocessableEntity, DonorMessages.InHandItemsInvalid)]
        [InlineData(DonationOutcome.AccountUnavailable, ErrorCodes.UnprocessableEntity, DonorMessages.AccountUnavailable)]
        [InlineData(DonationOutcome.InvalidState, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task CreateAsync_Refused_MapsTheOutcome(DonationOutcome outcome, int status, string message)
        {
            _repository.Outcome = (int)outcome;

            var result = await Service().CreateAsync(Cash());

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        /// <summary>A failed save is never reported as saved (legacy defect 3).</summary>
        [Fact]
        public async Task CreateAsync_RepositoryThrows_ReturnsInternalServerErrorNotSaved()
        {
            _repository.Throws = true;

            var result = await Service().CreateAsync(Cash());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.NotEqual(ErrorMessages.SavedSuccessfully, result.StatusMessage);
        }
    }
}
