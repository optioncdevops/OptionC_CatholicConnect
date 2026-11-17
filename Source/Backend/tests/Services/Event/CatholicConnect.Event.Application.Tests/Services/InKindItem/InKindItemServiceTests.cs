namespace CatholicConnect.Event.Application.Tests.Services.InKindItem
{
    /// <summary>
    /// Tests for <see cref="InKindItemService"/>: every outcome of every method to its exact status code and message (decisions P8-6 to P8-9), the unauthenticated
    /// refusal and the exception path.
    /// </summary>
    public class InKindItemServiceTests
    {
        private readonly FakeInKindItemRepository _repository = new();

        private InKindItemService Service(UserContextData? user = null)
        {
            return new InKindItemService(_repository, user ?? TestUsers.SignedIn(), NullLogger<InKindItemService>.Instance);
        }

        private static InKindItemDTO Item()
        {
            return new InKindItemDTO { Name = "Folding Chairs", RequiredQuantity = 50 };
        }

        private static InKindGiftDTO Gift()
        {
            return new InKindGiftDTO { DonorName = "Ann Lee", DonorRole = "Parishioner", Quantity = 10, GiftDate = "2026-11-01" };
        }

        [Fact]
        public async Task GetInKindItemListAsync_EventOfTheParish_ReturnsTheList()
        {
            _repository.List = new InKindItemListResult { EventName = "Retreat", ItemCount = 1, Items = [new InKindItemResult { Id = 4 }] };

            var result = await Service().GetInKindItemListAsync(3);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.List, result.ResultData);
            Assert.Equal(3, _repository.ReceivedEventId);
        }

        [Fact]
        public async Task GetInKindItemListAsync_EventNotOfTheParish_ReturnsNotFound()
        {
            _repository.List = null;

            var result = await Service().GetInKindItemListAsync(3);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetInKindItemListAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetInKindItemListAsync(3);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task GetInKindItemListAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetInKindItemListAsync(3);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetInKindItemByIdAsync_Found_ReturnsTheForm()
        {
            var result = await Service().GetInKindItemByIdAsync(3, 4);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Form, result.ResultData);
            Assert.Equal((3, 4), (_repository.ReceivedEventId, _repository.ReceivedId));
        }

        [Fact]
        public async Task GetInKindItemByIdAsync_ItemNotOfTheEvent_ReturnsNotFound()
        {
            _repository.Form = new InKindItemFormResult { Item = null };

            var result = await Service().GetInKindItemByIdAsync(3, 4);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task GetInKindItemByIdAsync_EventNotOfTheParish_ReturnsNotFound()
        {
            _repository.Form = null;

            var result = await Service().GetInKindItemByIdAsync(3, 4);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
        }

        [Fact]
        public async Task GetInKindItemByIdAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetInKindItemByIdAsync(3, 4);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task GetInKindGiftListAsync_ItemOfTheEvent_ReturnsThePage()
        {
            _repository.Page = new InKindGiftPage { ItemName = "Chairs", ReceivedQuantity = 10, Items = [new InKindGiftResult { Id = 5 }] };
            var query = new InKindGiftQueryDTO { EventId = 3, ItemId = 4 };

            var result = await Service().GetInKindGiftListAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Page, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
            Assert.Equal((3, 4), (_repository.ReceivedEventId, _repository.ReceivedItemId));
        }

        [Fact]
        public async Task GetInKindGiftListAsync_ItemNotOfTheEvent_ReturnsNotFound()
        {
            _repository.Page = null;

            var result = await Service().GetInKindGiftListAsync(new InKindGiftQueryDTO { EventId = 3, ItemId = 4 });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetInKindGiftListAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetInKindGiftListAsync(new InKindGiftQueryDTO { EventId = 3, ItemId = 4 });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task GetInKindGiftListAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetInKindGiftListAsync(new InKindGiftQueryDTO { EventId = 3, ItemId = 4 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task GetInKindGiftByIdAsync_Found_ReturnsTheGift()
        {
            _repository.Gift = new InKindGiftResult { Id = 5 };

            var result = await Service().GetInKindGiftByIdAsync(3, 5);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Gift, result.ResultData);
            Assert.Equal((3, 5), (_repository.ReceivedEventId, _repository.ReceivedId));
        }

        [Fact]
        public async Task GetInKindGiftByIdAsync_NotFound_ReturnsNotFound()
        {
            var result = await Service().GetInKindGiftByIdAsync(3, 5);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetInKindGiftByIdAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetInKindGiftByIdAsync(3, 5);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task AddInKindItemAsync_Saved_ReturnsCreatedWithTheId()
        {
            _repository.Outcome = new ContentSaveResult { Result = 9 };
            var input = Item();

            var result = await Service().AddInKindItemAsync(3, input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(9, result.ResultData);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Theory]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-1, ErrorCodes.Conflict, EventMessages.InKindItemNameExists)]
        [InlineData(-6, ErrorCodes.Conflict, EventMessages.EventCompleted)]
        [InlineData(-8, ErrorCodes.Conflict, EventMessages.InKindItemLimit)]
        [InlineData(-9, ErrorCodes.Conflict, EventMessages.InKindGiftsDisabled)]
        [InlineData(-28, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task AddInKindItemAsync_Refused_ReturnsTheMappedAnswer(int outcome, long statusCode, string message)
        {
            _repository.Outcome = new ContentSaveResult { Result = outcome };

            var result = await Service().AddInKindItemAsync(3, Item());

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task AddInKindItemAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).AddInKindItemAsync(3, Item());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task AddInKindItemAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().AddInKindItemAsync(3, Item());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task AddInKindGiftAsync_Saved_ReturnsCreatedWithTheId()
        {
            _repository.Outcome = new ContentSaveResult { Result = 9 };
            var input = Gift();

            var result = await Service().AddInKindGiftAsync(3, 4, input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(9, result.ResultData);
            Assert.Same(input, _repository.ReceivedArgument);
            Assert.Equal((3, 4), (_repository.ReceivedEventId, _repository.ReceivedItemId));
        }

        [Theory]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-5, ErrorCodes.UnprocessableEntity, EventMessages.InKindGiftDateInvalid)]
        [InlineData(-6, ErrorCodes.Conflict, EventMessages.EventCompleted)]
        [InlineData(-9, ErrorCodes.Conflict, EventMessages.InKindGiftsDisabled)]
        [InlineData(-28, ErrorCodes.Conflict, EventMessages.InKindItemInactive)]
        [InlineData(-1, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task AddInKindGiftAsync_Refused_ReturnsTheMappedAnswer(int outcome, long statusCode, string message)
        {
            _repository.Outcome = new ContentSaveResult { Result = outcome };

            var result = await Service().AddInKindGiftAsync(3, 4, Gift());

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task AddInKindGiftAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).AddInKindGiftAsync(3, 4, Gift());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task AddInKindGiftAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().AddInKindGiftAsync(3, 4, Gift());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-1, ErrorCodes.Conflict, EventMessages.InKindItemNameExists)]
        [InlineData(-6, ErrorCodes.Conflict, EventMessages.EventCompleted)]
        [InlineData(-9, ErrorCodes.Conflict, EventMessages.InKindGiftsDisabled)]
        [InlineData(-8, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task UpdateInKindItemAsync_Outcome_ReturnsTheMappedAnswer(int outcome, long statusCode, string message)
        {
            _repository.Outcome = new ContentSaveResult { Result = outcome };

            var result = await Service().UpdateInKindItemAsync(3, 4, Item());

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal((3, 4), (_repository.ReceivedEventId, _repository.ReceivedId));
        }

        [Fact]
        public async Task UpdateInKindItemAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().UpdateInKindItemAsync(3, 4, Item());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-6, ErrorCodes.Conflict, EventMessages.EventCompleted)]
        [InlineData(-9, ErrorCodes.Conflict, EventMessages.InKindGiftsDisabled)]
        [InlineData(-4, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task SetInKindItemActiveAsync_Outcome_ReturnsTheMappedAnswer(int outcome, long statusCode, string message)
        {
            _repository.Outcome = new ContentSaveResult { Result = outcome };

            var result = await Service().SetInKindItemActiveAsync(3, 4, false);

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal((3, 4), (_repository.ReceivedEventId, _repository.ReceivedId));
            Assert.False(_repository.ReceivedIsActive);
        }

        [Fact]
        public async Task SetInKindItemActiveAsync_Activate_PassesTheFlag()
        {
            await Service().SetInKindItemActiveAsync(3, 4, true);

            Assert.True(_repository.ReceivedIsActive);
        }

        [Fact]
        public async Task SetInKindItemActiveAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).SetInKindItemActiveAsync(3, 4, true);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task SetInKindItemActiveAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().SetInKindItemActiveAsync(3, 4, true);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-5, ErrorCodes.UnprocessableEntity, EventMessages.InKindGiftDateInvalid)]
        [InlineData(-6, ErrorCodes.Conflict, EventMessages.EventCompleted)]
        [InlineData(-9, ErrorCodes.Conflict, EventMessages.InKindGiftsDisabled)]
        [InlineData(-28, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task UpdateInKindGiftAsync_Outcome_ReturnsTheMappedAnswer(int outcome, long statusCode, string message)
        {
            _repository.Outcome = new ContentSaveResult { Result = outcome };

            var result = await Service().UpdateInKindGiftAsync(3, 5, Gift());

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal((3, 5), (_repository.ReceivedEventId, _repository.ReceivedId));
        }

        [Fact]
        public async Task UpdateInKindGiftAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().UpdateInKindGiftAsync(3, 5, Gift());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, ErrorMessages.DeleteSuccess)]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-4, ErrorCodes.Conflict, EventMessages.InKindItemInUse)]
        [InlineData(-6, ErrorCodes.Conflict, EventMessages.EventCompleted)]
        [InlineData(-9, ErrorCodes.Conflict, EventMessages.InKindGiftsDisabled)]
        [InlineData(-8, ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)]
        public async Task DeleteInKindItemAsync_Outcome_ReturnsTheMappedAnswer(int outcome, long statusCode, string message)
        {
            _repository.Outcome = new ContentSaveResult { Result = outcome };

            var result = await Service().DeleteInKindItemAsync(3, 4);

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal((3, 4), (_repository.ReceivedEventId, _repository.ReceivedId));
        }

        [Fact]
        public async Task DeleteInKindItemAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().DeleteInKindItemAsync(3, 4);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, ErrorMessages.DeleteSuccess)]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-6, ErrorCodes.Conflict, EventMessages.EventCompleted)]
        [InlineData(-9, ErrorCodes.Conflict, EventMessages.InKindGiftsDisabled)]
        [InlineData(-4, ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)]
        public async Task DeleteInKindGiftAsync_Outcome_ReturnsTheMappedAnswer(int outcome, long statusCode, string message)
        {
            _repository.Outcome = new ContentSaveResult { Result = outcome };

            var result = await Service().DeleteInKindGiftAsync(3, 5);

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal((3, 5), (_repository.ReceivedEventId, _repository.ReceivedId));
        }

        [Fact]
        public async Task DeleteInKindGiftAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).DeleteInKindGiftAsync(3, 5);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task DeleteInKindGiftAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().DeleteInKindGiftAsync(3, 5);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }
    }
}
