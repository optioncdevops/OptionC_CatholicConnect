namespace CatholicConnect.Event.Application.Tests.Services.Event
{
    /// <summary>
    /// Tests for <see cref="EventService"/>: every outcome of the list, read, options, coordinator, add, update, status, greetings and delete operations with
    /// its exact status code and message, the unauthenticated refusal and the exception path.
    /// </summary>
    public class EventServiceTests
    {
        private readonly FakeEventRepository _repository = new();

        private EventService Service(UserContextData? user = null)
        {
            return new EventService(_repository, user ?? TestUsers.SignedIn(), NullLogger<EventService>.Instance);
        }

        private static EventSaveResult Outcome(EventSaveStatus status)
        {
            return new EventSaveResult { Result = (int)status };
        }

        [Fact]
        public async Task GetEventListAsync_Page_ReturnsSuccessWithThePage()
        {
            _repository.Page = new PagedResult<EventListSummaryResult> { Items = [new EventListSummaryResult { Id = 3, Name = "Fair" }], TotalCount = 1 };
            var query = new EventQueryDTO { Tab = 2 };

            var result = await Service().GetEventListAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Page, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetEventListAsync_PageWithSummary_KeepsCoverImageChecklistAndParticipantCount()
        {
            _repository.Page = new PagedResult<EventListSummaryResult>
            {
                Items = [new EventListSummaryResult { Id = 3, Name = "Fair", CoverImageId = 12, ChecklistTotal = 8, ChecklistDone = 3, ParticipantCount = 41 }],
                TotalCount = 1
            };

            var result = await Service().GetEventListAsync(new EventQueryDTO { Tab = 0 });

            var page = Assert.IsType<PagedResult<EventListSummaryResult>>(result.ResultData);
            var row = Assert.Single(page.Items);
            Assert.Equal(12, row.CoverImageId);
            Assert.Equal(8, row.ChecklistTotal);
            Assert.Equal(3, row.ChecklistDone);
            Assert.Equal(41, row.ParticipantCount);
        }

        [Fact]
        public async Task GetEventListAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(TestUsers.Anonymous()).GetEventListAsync(new EventQueryDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetEventListAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetEventListAsync(new EventQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetEventByIdAsync_Found_ReturnsSuccess()
        {
            _repository.Row = new EventDetailResult { Id = 3, Name = "Fair" };

            var result = await Service().GetEventByIdAsync(3);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Row, result.ResultData);
            Assert.Equal(3, _repository.ReceivedId);
        }

        [Fact]
        public async Task GetEventByIdAsync_NotFoundOrOtherParish_ReturnsNotFoundWithNoRecordFound()
        {
            var result = await Service().GetEventByIdAsync(99);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task GetEventByIdAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetEventByIdAsync(3);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetEventByIdAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetEventByIdAsync(3);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetCoordinatorListAsync_Page_ReturnsSuccessWithThePage()
        {
            var query = new CoordinatorQueryDTO { Search = "an" };

            var result = await Service().GetCoordinatorListAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Coordinators, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetCoordinatorListAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetCoordinatorListAsync(new CoordinatorQueryDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetCoordinatorListAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetCoordinatorListAsync(new CoordinatorQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task GetEventOptionsAsync_Lists_ReturnsSuccessWithTheLists()
        {
            var result = await Service().GetEventOptionsAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Options, result.ResultData);
        }

        [Fact]
        public async Task GetEventOptionsAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetEventOptionsAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetEventOptionsAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetEventOptionsAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task AddEventAsync_NewId_ReturnsCreatedWithTheIdAndSavedSuccessfully()
        {
            _repository.Outcome = new EventSaveResult { Result = 42 };
            var input = new EventDTO { Name = "Fair" };

            var result = await Service().AddEventAsync(input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(42, result.ResultData);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Theory]
        [InlineData(EventSaveStatus.NameExists, ErrorCodes.Conflict, EventMessages.EventNameExists)]
        [InlineData(EventSaveStatus.LookupInvalid, ErrorCodes.UnprocessableEntity, EventMessages.EventLookupInvalid)]
        [InlineData(EventSaveStatus.CoordinatorInvalid, ErrorCodes.UnprocessableEntity, EventMessages.EventCoordinatorInvalid)]
        [InlineData(EventSaveStatus.DateInvalid, ErrorCodes.UnprocessableEntity, EventMessages.EventDateInvalid)]
        [InlineData(EventSaveStatus.NotStarted, ErrorCodes.UnprocessableEntity, EventMessages.EventNotStarted)]
        [InlineData(EventSaveStatus.CurrencyInvalid, ErrorCodes.UnprocessableEntity, EventMessages.CurrencyInvalid)]
        [InlineData(EventSaveStatus.NotFound, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task AddEventAsync_RuleFailure_MapsTheStatusAndMessage(EventSaveStatus status, int code, string message)
        {
            _repository.Outcome = Outcome(status);

            var result = await Service().AddEventAsync(new EventDTO());

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task AddEventAsync_NoUser_ReturnsUnAuthorizedWithoutSaving()
        {
            var result = await Service(TestUsers.Anonymous()).AddEventAsync(new EventDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task AddEventAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().AddEventAsync(new EventDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateEventAsync_Done_ReturnsSuccessWithUpdatedSuccessfully()
        {
            var input = new EventDTO { Name = "Fair" };

            var result = await Service().UpdateEventAsync(5, input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Equal(5, _repository.ReceivedId);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Theory]
        [InlineData(EventSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(EventSaveStatus.NameExists, ErrorCodes.Conflict, EventMessages.EventNameExists)]
        [InlineData(EventSaveStatus.Completed, ErrorCodes.Conflict, EventMessages.EventCompleted)]
        [InlineData(EventSaveStatus.LookupInvalid, ErrorCodes.UnprocessableEntity, EventMessages.EventLookupInvalid)]
        [InlineData(EventSaveStatus.CoordinatorInvalid, ErrorCodes.UnprocessableEntity, EventMessages.EventCoordinatorInvalid)]
        [InlineData(EventSaveStatus.DateInvalid, ErrorCodes.UnprocessableEntity, EventMessages.EventDateInvalid)]
        [InlineData(EventSaveStatus.NotStarted, ErrorCodes.UnprocessableEntity, EventMessages.EventNotStarted)]
        [InlineData(EventSaveStatus.CurrencyInvalid, ErrorCodes.UnprocessableEntity, EventMessages.CurrencyInvalid)]
        [InlineData(EventSaveStatus.CurrencyLocked, ErrorCodes.Conflict, EventMessages.EventCurrencyLocked)]
        [InlineData(EventSaveStatus.ImageLimit, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task UpdateEventAsync_Outcome_MapsTheStatusAndMessage(EventSaveStatus status, int code, string message)
        {
            _repository.Outcome = Outcome(status);

            var result = await Service().UpdateEventAsync(5, new EventDTO());

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        /// <summary>An event that has started (Ongoing or Past, not Completed) is edited like an upcoming one: the procedure is called once and decides.</summary>
        [Theory]
        [InlineData("Ongoing")]
        [InlineData("Past")]
        public async Task UpdateEventAsync_EventHasStarted_UpdatesIt(string phase)
        {
            _repository.Row = new EventDetailResult { Id = 5, Phase = phase };

            var result = await Service().UpdateEventAsync(5, new EventDTO { Name = "Fair" });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(1, _repository.Calls);
        }

        /// <summary>A Completed event answers with the Completed message from the procedure.</summary>
        [Fact]
        public async Task UpdateEventAsync_CompletedPastEvent_ReturnsCompletedConflict()
        {
            _repository.Row = new EventDetailResult { Id = 5, Phase = "Past", IsCompleted = true };
            _repository.Outcome = Outcome(EventSaveStatus.Completed);

            var result = await Service().UpdateEventAsync(5, new EventDTO());

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(EventMessages.EventCompleted, result.StatusMessage);
            Assert.Equal(1, _repository.Calls);
        }

        [Fact]
        public async Task UpdateEventAsync_UpcomingEvent_UpdatesIt()
        {
            _repository.Row = new EventDetailResult { Id = 5, Phase = EventPhase.Upcoming };

            var result = await Service().UpdateEventAsync(5, new EventDTO { Name = "Fair" });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(1, _repository.Calls);
        }

        [Theory]
        [InlineData("Ongoing")]
        [InlineData("Past")]
        public async Task DeleteEventAsync_EventHasStarted_ReturnsConflictWithoutCallingTheProcedure(string phase)
        {
            _repository.Row = new EventDetailResult { Id = 8, Phase = phase };

            var result = await Service().DeleteEventAsync(8);

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(EventMessages.EventNotUpcoming, result.StatusMessage);
            Assert.Equal(1, _repository.Calls);
        }

        [Fact]
        public async Task UpdateEventAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).UpdateEventAsync(5, new EventDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task UpdateEventAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().UpdateEventAsync(5, new EventDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task UpdateEventStatusAsync_Done_ReturnsSuccess()
        {
            var input = new EventStatusDTO { StatusId = 3 };

            var result = await Service().UpdateEventStatusAsync(5, input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Equal(5, _repository.ReceivedId);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Theory]
        [InlineData(EventSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(EventSaveStatus.LookupInvalid, ErrorCodes.UnprocessableEntity, EventMessages.EventLookupInvalid)]
        [InlineData(EventSaveStatus.NotStarted, ErrorCodes.UnprocessableEntity, EventMessages.EventNotStarted)]
        [InlineData(EventSaveStatus.OngoingNotStarted, ErrorCodes.UnprocessableEntity, EventMessages.EventOngoingNotStarted)]
        [InlineData(EventSaveStatus.Completed, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task UpdateEventStatusAsync_Outcome_MapsTheStatusAndMessage(EventSaveStatus status, int code, string message)
        {
            _repository.Outcome = Outcome(status);

            var result = await Service().UpdateEventStatusAsync(5, new EventStatusDTO { StatusId = 3 });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateEventStatusAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).UpdateEventStatusAsync(5, new EventStatusDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task UpdateEventStatusAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().UpdateEventStatusAsync(5, new EventStatusDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task UpdateGreetingsAsync_Done_ReturnsSuccess()
        {
            var input = new EventGreetingsDTO { Greeting1 = "Hi" };

            var result = await Service().UpdateGreetingsAsync(5, input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Theory]
        [InlineData(EventSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(EventSaveStatus.Completed, ErrorCodes.Conflict, EventMessages.EventCompleted)]
        [InlineData(EventSaveStatus.NameExists, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task UpdateGreetingsAsync_Outcome_MapsTheStatusAndMessage(EventSaveStatus status, int code, string message)
        {
            _repository.Outcome = Outcome(status);

            var result = await Service().UpdateGreetingsAsync(5, new EventGreetingsDTO());

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateGreetingsAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).UpdateGreetingsAsync(5, new EventGreetingsDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task UpdateGreetingsAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().UpdateGreetingsAsync(5, new EventGreetingsDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task DeleteEventAsync_Done_ReturnsSuccessWithDeletedSuccessfully()
        {
            var result = await Service().DeleteEventAsync(8);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
            Assert.Equal(8, _repository.ReceivedId);
        }

        [Theory]
        [InlineData(EventSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(EventSaveStatus.Completed, ErrorCodes.Conflict, EventMessages.EventCompleted)]
        [InlineData(EventSaveStatus.InUse, ErrorCodes.Conflict, EventMessages.EventInUse)]
        [InlineData(EventSaveStatus.NameExists, ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)]
        public async Task DeleteEventAsync_Outcome_MapsTheStatusAndMessage(EventSaveStatus status, int code, string message)
        {
            _repository.Outcome = Outcome(status);

            var result = await Service().DeleteEventAsync(8);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task ArchiveEventAsync_Done_ReturnsSuccessWithArchivedSuccessfully()
        {
            _repository.Outcome = new EventSaveResult { Result = 1 };

            var result = await Service().ArchiveEventAsync(8);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(EventMessages.EventArchivedSuccessfully, result.StatusMessage);
            Assert.Equal(8, _repository.ReceivedId);
        }

        [Fact]
        public async Task RestoreEventAsync_Done_ReturnsSuccessWithRestoredSuccessfully()
        {
            _repository.Outcome = new EventSaveResult { Result = 1 };

            var result = await Service().RestoreEventAsync(8);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(EventMessages.EventRestoredSuccessfully, result.StatusMessage);
        }

        [Fact]
        public async Task ArchiveEventAsync_NotFound_Returns404()
        {
            _repository.Outcome = Outcome(EventSaveStatus.NotFound);

            var result = await Service().ArchiveEventAsync(8);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task ArchiveEventAsync_NoUser_ReturnsUnAuthorizedWithoutCallingTheRepository()
        {
            var result = await Service(TestUsers.Anonymous()).ArchiveEventAsync(8);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task RestoreEventAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().RestoreEventAsync(8);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Theory]
        [InlineData(5)]
        [InlineData(6)]
        [InlineData(7)]
        public async Task ArchivedEventIsRefused_UpdateStatusAndGreetings_AnswerConflictWithTheArchivedMessage(int action)
        {
            _repository.Outcome = Outcome(EventSaveStatus.Archived);
            _repository.Row = new EventDetailResult { Id = 8, Phase = EventPhase.Upcoming };

            var result = action switch
            {
                5 => await Service().UpdateEventAsync(8, new EventDTO()),
                6 => await Service().UpdateEventStatusAsync(8, new EventStatusDTO()),
                _ => await Service().UpdateGreetingsAsync(8, new EventGreetingsDTO())
            };

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(EventMessages.EventArchived, result.StatusMessage);
        }

        [Fact]
        public async Task CopyEventAsync_NewId_ReturnsCreatedWithTheIdAndCopiedSuccessfully()
        {
            _repository.Outcome = new EventSaveResult { Result = 77 };

            var result = await Service().CopyEventAsync(8);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(EventMessages.EventCopied, result.StatusMessage);
            Assert.Equal(77, result.ResultData);
            Assert.Equal(8, _repository.ReceivedId);
        }

        [Theory]
        [InlineData(EventSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(EventSaveStatus.LookupInvalid, ErrorCodes.UnprocessableEntity, EventMessages.EventLookupInvalid)]
        [InlineData(EventSaveStatus.NameExists, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task CopyEventAsync_Outcome_MapsTheStatusAndMessage(EventSaveStatus status, int code, string message)
        {
            _repository.Outcome = Outcome(status);

            var result = await Service().CopyEventAsync(8);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task CopyEventAsync_NoUser_ReturnsUnAuthorizedWithoutCallingTheRepository()
        {
            var result = await Service(TestUsers.Anonymous()).CopyEventAsync(8);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task CopyEventAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().CopyEventAsync(8);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task DeleteEventAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).DeleteEventAsync(8);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task DeleteEventAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().DeleteEventAsync(8);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }
    }
}
