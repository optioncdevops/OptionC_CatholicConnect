namespace CatholicConnect.Parish.Application.Tests.Services.Activity
{
    /// <summary>
    /// Tests for <see cref="ActivityService"/>: the reads (found, not found, an id 0 without a database call, options without a live parent), the calendar, the
    /// writes with the parent kind passed on, every outcome of MapRefusal, the unauthenticated refusal, the exception paths and the null inputs.
    /// </summary>
    public class ActivityServiceTests
    {
        private readonly FakeActivityRepository _repository = new();

        private ActivityService Service(UserContextData? user = null)
        {
            return new ActivityService(_repository, user ?? TestUsers.SignedIn(), NullLogger<ActivityService>.Instance);
        }

        [Fact]
        public async Task GetActivitiesAsync_Page_ReturnsSuccessAndPassesTheKind()
        {
            var query = new ActivityQueryDTO { ParentId = 3, Search = "Re" };

            var result = await Service().GetActivitiesAsync(ActivityParentKind.Association, query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Page, result.ResultData);
            Assert.Equal(ActivityParentKind.Association, _repository.ReceivedKind);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetActivityAsync_FoundAndNotFound_ReturnTheirStatus()
        {
            var found = await Service().GetActivityAsync(ActivityParentKind.Council, 3);
            var activity = _repository.Activity;
            _repository.Activity = null;
            var missing = await Service().GetActivityAsync(ActivityParentKind.Council, 3);

            Assert.Equal(ErrorCodes.Success, found.StatusCode);
            Assert.Same(activity, found.ResultData);
            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, missing.StatusMessage);
            Assert.Equal(ActivityParentKind.Council, _repository.ReceivedKind);
            Assert.Equal(3, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetAndDelete_IdZero_ReturnNotFoundWithoutReading()
        {
            var activity = await Service().GetActivityAsync(ActivityParentKind.Church, 0);
            var deleted = await Service().DeleteActivityAsync(ActivityParentKind.Church, 0);

            Assert.Equal(ErrorCodes.NotFound, activity.StatusCode);
            Assert.Equal(ErrorCodes.NotFound, deleted.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, deleted.StatusMessage);
            Assert.Empty(_repository.Calls);
        }

        [Fact]
        public async Task GetOptionsAsync_ALiveParent_ReturnsSuccessWithTheLists()
        {
            var result = await Service().GetOptionsAsync(ActivityParentKind.Program, 6);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Options, result.ResultData);
            Assert.Equal(ActivityParentKind.Program, _repository.ReceivedKind);
            Assert.Equal(6, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetOptionsAsync_NoParent_ReturnsNotFoundWithoutData()
        {
            _repository.Options = new ActivityOptionsResult { Parent = null };

            var result = await Service().GetOptionsAsync(ActivityParentKind.Community, 99);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task GetCalendarAsync_Range_ReturnsSuccessWithoutAKind()
        {
            var query = new ActivityCalendarQueryDTO { FromDate = new DateTime(2026, 11, 1), ToDate = new DateTime(2026, 11, 30) };

            var result = await Service().GetCalendarAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Calendar, result.ResultData);
            Assert.Equal([nameof(IActivityRepository.GetCalendarAsync)], _repository.Calls);
            Assert.Null(_repository.ReceivedKind);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task AddActivityAsync_Saved_ReturnsCreatedWithTheId()
        {
            _repository.Outcome = new ActivitySaveResult { Result = 21 };
            var input = new ActivityDTO { Title = "Parish Retreat", ParentId = 5 };

            var result = await Service().AddActivityAsync(ActivityParentKind.BaseCommunity, input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(21, result.ResultData);
            Assert.Equal(ActivityParentKind.BaseCommunity, _repository.ReceivedKind);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task AddActivityAsync_Refused_ReturnsTheMappedStatusWithoutData()
        {
            _repository.Outcome = new ActivitySaveResult { Result = (int)ActivitySaveStatus.Exists };

            var result = await Service().AddActivityAsync(ActivityParentKind.Church, new ActivityDTO());

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(ParishMessages.ActivityExists, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task AddActivityAsync_NotFound_ReturnsNotFound()
        {
            _repository.Outcome = new ActivitySaveResult { Result = (int)ActivitySaveStatus.NotFound };

            var result = await Service().AddActivityAsync(ActivityParentKind.Council, new ActivityDTO { ParentId = 3 });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateAndDelete_Done_ReturnTheirMessagesAndPassTheKind()
        {
            var input = new ActivityUpdateDTO { Id = 9 };

            var updated = await Service().UpdateActivityAsync(ActivityParentKind.Program, input);
            Assert.Same(input, _repository.ReceivedArgument);
            var deleted = await Service().DeleteActivityAsync(ActivityParentKind.Program, 9);

            Assert.Equal(ErrorCodes.Success, updated.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, updated.StatusMessage);
            Assert.Equal(ErrorCodes.Success, deleted.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, deleted.StatusMessage);
            Assert.Equal(ActivityParentKind.Program, _repository.ReceivedKind);
            Assert.Equal(9, _repository.ReceivedArgument);
            Assert.Equal([nameof(IActivityRepository.UpdateAsync), nameof(IActivityRepository.DeleteAsync)], _repository.Calls);
        }

        [Fact]
        public async Task UpdateAndDelete_ParentInactive_ReturnConflict()
        {
            _repository.Outcome = new ActivitySaveResult { Result = (int)ActivitySaveStatus.ParentInactive };

            var updated = await Service().UpdateActivityAsync(ActivityParentKind.Council, new ActivityUpdateDTO { Id = 9 });
            var deleted = await Service().DeleteActivityAsync(ActivityParentKind.Council, 9);

            Assert.Equal(ErrorCodes.Conflict, updated.StatusCode);
            Assert.Equal(ParishMessages.ActivityParentInactive, updated.StatusMessage);
            Assert.Equal(ErrorCodes.Conflict, deleted.StatusCode);
            Assert.Equal(ParishMessages.ActivityParentInactive, deleted.StatusMessage);
        }

        [Fact]
        public async Task UpdateActivityAsync_OrganizerInvalid_ReturnsUnprocessable()
        {
            _repository.Outcome = new ActivitySaveResult { Result = (int)ActivitySaveStatus.OrganizerInvalid };

            var result = await Service().UpdateActivityAsync(ActivityParentKind.Association, new ActivityUpdateDTO { Id = 9 });

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(ParishMessages.ActivityOrganizerInvalid, result.StatusMessage);
        }

        [Fact]
        public async Task EveryMethod_NoUser_ReturnsUnAuthorizedWithoutReading()
        {
            var service = Service(TestUsers.Anonymous());

            ResultArgs[] results =
            [
                await service.GetActivitiesAsync(ActivityParentKind.Church, new ActivityQueryDTO()), await service.GetActivityAsync(ActivityParentKind.Church, 3),
                await service.GetOptionsAsync(ActivityParentKind.Church, null), await service.GetCalendarAsync(new ActivityCalendarQueryDTO()),
                await service.AddActivityAsync(ActivityParentKind.Church, new ActivityDTO()), await service.UpdateActivityAsync(ActivityParentKind.Church, new ActivityUpdateDTO()),
                await service.DeleteActivityAsync(ActivityParentKind.Church, 3)
            ];

            Assert.All(results, result => Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage));
            Assert.Empty(_repository.Calls);
        }

        [Fact]
        public async Task EveryMethod_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;
            var service = Service();

            ResultArgs[] results =
            [
                await service.GetActivitiesAsync(ActivityParentKind.Church, new ActivityQueryDTO()), await service.GetActivityAsync(ActivityParentKind.Church, 3),
                await service.GetOptionsAsync(ActivityParentKind.Church, null), await service.GetCalendarAsync(new ActivityCalendarQueryDTO()),
                await service.AddActivityAsync(ActivityParentKind.Church, new ActivityDTO()), await service.UpdateActivityAsync(ActivityParentKind.Church, new ActivityUpdateDTO()),
                await service.DeleteActivityAsync(ActivityParentKind.Church, 3)
            ];

            Assert.All(results, result => Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage));
        }

        [Fact]
        public async Task Methods_NullInput_Throw()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetActivitiesAsync(ActivityParentKind.Church, null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetCalendarAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().AddActivityAsync(ActivityParentKind.Church, null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().UpdateActivityAsync(ActivityParentKind.Church, null!));
        }

        [Theory]
        [InlineData(ActivitySaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(ActivitySaveStatus.Exists, ErrorCodes.Conflict, ParishMessages.ActivityExists)]
        [InlineData(ActivitySaveStatus.ParentInactive, ErrorCodes.Conflict, ParishMessages.ActivityParentInactive)]
        [InlineData(ActivitySaveStatus.StartsBeforeEstablishment, ErrorCodes.UnprocessableEntity, ParishMessages.ActivityBeforeEstablishment)]
        [InlineData(ActivitySaveStatus.NoOrganizer, ErrorCodes.UnprocessableEntity, ParishMessages.ActivityOrganizerRequired)]
        [InlineData(ActivitySaveStatus.OrganizerInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.ActivityOrganizerInvalid)]
        [InlineData(ActivitySaveStatus.Done, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        [InlineData((ActivitySaveStatus)(-50), ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public void MapRefusal_EveryOutcome_MapsToItsStatusAndMessage(ActivitySaveStatus status, int code, string message)
        {
            var (statusCode, statusMessage) = ActivityService.MapRefusal(status);

            Assert.Equal(code, statusCode);
            Assert.Equal(message, statusMessage);
        }
    }
}
