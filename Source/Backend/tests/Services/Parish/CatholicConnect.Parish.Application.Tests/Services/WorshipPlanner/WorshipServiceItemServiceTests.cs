namespace CatholicConnect.Parish.Application.Tests.Services.WorshipPlanner
{
    /// <summary>
    /// Tests for <see cref="WorshipServiceItemService"/>: the items and the form lists of a service (empty without a database call for a non-positive service),
    /// one item found or not (NotFound without a database call for a non-positive id), the add Created with the new id, the update and delete outcomes, every
    /// refused outcome mapped by MapRefusal (404 NotFound; 409 order number exists or item in use; 422 team not of the service or song not of the parish; a
    /// failed save otherwise), the unauthenticated refusal without a database call, the logged exception paths with the context's parish and user, the null
    /// inputs and the repository that takes the user and the parish from the context.
    /// </summary>
    public class WorshipServiceItemServiceTests
    {
        private readonly FakeWorshipServiceItemRepository _repository = new();
        private readonly MessageLogger<WorshipServiceItemService> _logger = new();

        /// <summary>Gets every refused outcome of Parish.usp_WorshipServiceItem_Manage with the status code and message MapRefusal gives it.</summary>
        public static TheoryData<WorshipPlannerSaveStatus, int, string> Refusals { get; } = new()
        {
            { WorshipPlannerSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound },
            { WorshipPlannerSaveStatus.Exists, ErrorCodes.Conflict, ParishMessages.WorshipItemOrderExists },
            { WorshipPlannerSaveStatus.InUse, ErrorCodes.Conflict, ParishMessages.WorshipItemInUse },
            { WorshipPlannerSaveStatus.ReferenceInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.WorshipItemTeamInvalid },
            { WorshipPlannerSaveStatus.SongInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.WorshipItemSongInvalid },
            { WorshipPlannerSaveStatus.StartTaken, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed },
            { WorshipPlannerSaveStatus.RoleInvalid, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed }
        };

        /// <summary>Gets the refusals the procedure gives a save of the form: not found, the order number exists, the team or a song is not valid.</summary>
        public static TheoryData<WorshipPlannerSaveStatus, int, string> SaveRefusals { get; } = new()
        {
            { WorshipPlannerSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound },
            { WorshipPlannerSaveStatus.Exists, ErrorCodes.Conflict, ParishMessages.WorshipItemOrderExists },
            { WorshipPlannerSaveStatus.ReferenceInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.WorshipItemTeamInvalid },
            { WorshipPlannerSaveStatus.SongInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.WorshipItemSongInvalid }
        };

        /// <summary>Creates the service over the fakes.</summary>
        /// <param name="user">The user, or null for the signed-in test user.</param>
        /// <returns>The service.</returns>
        private WorshipServiceItemService Service(UserContextData? user = null)
        {
            return new WorshipServiceItemService(_repository, user ?? TestUsers.SignedIn(), _logger);
        }

        /// <summary>The items read passes the service on and answers its items.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetItemsAsync_Service_ReturnsSuccessWithTheItems()
        {
            var result = await Service().GetItemsAsync(3);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Items, result.ResultData);
            Assert.Equal(3, _repository.ReceivedArgument);
            Assert.Equal([nameof(IWorshipServiceItemRepository.GetListAsync)], _repository.Calls);
        }

        /// <summary>A non-positive service answers an empty list and empty form lists without a database call.</summary>
        /// <param name="serviceId">The service.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public async Task ListsAndOptions_NonPositiveService_ReturnEmptyWithoutReading(int serviceId)
        {
            var service = Service();

            var items = await service.GetItemsAsync(serviceId);
            var options = await service.GetOptionsAsync(serviceId);

            Assert.Equal(ErrorCodes.Success, items.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, items.StatusMessage);
            Assert.Empty(Assert.IsType<List<WorshipServiceItemListResult>>(items.ResultData));
            Assert.Equal(ErrorCodes.Success, options.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, options.StatusMessage);
            var lists = Assert.IsType<WorshipServiceItemOptionsResult>(options.ResultData);
            Assert.Empty(lists.Teams);
            Assert.Empty(lists.Songs);
            Assert.Empty(_repository.Calls);
        }

        /// <summary>The item read answers the item with its songs, or NotFound when it is not an item of a service of the parish.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetItemAsync_FoundAndNotFound_ReturnTheirStatus()
        {
            var item = _repository.Item;
            var found = await Service().GetItemAsync(9);
            _repository.Item = null;
            var missing = await Service().GetItemAsync(9);

            Assert.Equal(ErrorCodes.Success, found.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, found.StatusMessage);
            Assert.Same(item, found.ResultData);
            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, missing.StatusMessage);
            Assert.Null(missing.ResultData);
            Assert.Equal(9, _repository.ReceivedArgument);
        }

        /// <summary>The options read passes the service on and answers the team and song lists.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetOptionsAsync_Service_ReturnsSuccessWithTheLists()
        {
            var result = await Service().GetOptionsAsync(3);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Options, result.ResultData);
            Assert.Equal(3, _repository.ReceivedArgument);
            Assert.Equal([nameof(IWorshipServiceItemRepository.GetOptionsAsync)], _repository.Calls);
        }

        /// <summary>A non-positive id answers NotFound without a database call in the read and the delete.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public async Task GetAndDelete_NonPositiveId_ReturnNotFoundWithoutReading(int id)
        {
            var service = Service();

            ResultArgs[] results = [await service.GetItemAsync(id), await service.DeleteItemAsync(id)];

            Assert.All(results, result => Assert.Equal(ErrorCodes.NotFound, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage));
            Assert.All(results, result => Assert.Null(result.ResultData));
            Assert.Empty(_repository.Calls);
            Assert.Empty(_logger.Entries);
        }

        /// <summary>A saved item answers Created with "Saved successfully." and the new identifier.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task AddItemAsync_Saved_ReturnsCreatedWithTheId()
        {
            _repository.Outcome = new WorshipPlannerSaveResult { Result = 21 };
            var input = new WorshipServiceItemDTO { ServiceId = 3, Title = "Entrance Hymn", SongIds = [5] };

            var result = await Service().AddItemAsync(input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(21, result.ResultData);
            Assert.Same(input, _repository.ReceivedArgument);
            Assert.Equal([nameof(IWorshipServiceItemRepository.AddAsync)], _repository.Calls);
        }

        /// <summary>A refused add answers the status and message of MapRefusal, without an identifier and without a log.</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Refusals))]
        public async Task AddItemAsync_Refused_ReturnsTheStatusAndMessage(WorshipPlannerSaveStatus status, int code, string message)
        {
            _repository.Outcome = new WorshipPlannerSaveResult { Result = (int)status };

            var result = await Service().AddItemAsync(new WorshipServiceItemDTO { ServiceId = 3 });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Empty(_logger.Entries);
        }

        /// <summary>The refusals a save of the form meets answer 404, 409 or 422 with the schedule item texts, for the add and the update.</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(SaveRefusals))]
        public async Task Saves_BusinessRefusal_ReturnTheirStatus(WorshipPlannerSaveStatus status, int code, string message)
        {
            _repository.Outcome = new WorshipPlannerSaveResult { Result = (int)status };
            var service = Service();

            ResultArgs[] results = [await service.AddItemAsync(new WorshipServiceItemDTO { ServiceId = 3 }), await service.UpdateItemAsync(new WorshipServiceItemUpdateDTO { Id = 9 })];

            Assert.All(results, result => Assert.Equal(code, result.StatusCode));
            Assert.All(results, result => Assert.Equal(message, result.StatusMessage));
            Assert.All(results, result => Assert.Null(result.ResultData));
        }

        /// <summary>A done update answers Success with "Updated successfully." and passes the form.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task UpdateItemAsync_Done_ReturnsUpdatedAndPassesTheForm()
        {
            var input = new WorshipServiceItemUpdateDTO { Id = 9, Title = "Gloria" };

            var result = await Service().UpdateItemAsync(input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Same(input, _repository.ReceivedArgument);
            Assert.Equal([nameof(IWorshipServiceItemRepository.UpdateAsync)], _repository.Calls);
        }

        /// <summary>A refused update answers the status and message of MapRefusal.</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Refusals))]
        public async Task UpdateItemAsync_Refused_ReturnsTheStatusAndMessage(WorshipPlannerSaveStatus status, int code, string message)
        {
            _repository.Outcome = new WorshipPlannerSaveResult { Result = (int)status };

            var result = await Service().UpdateItemAsync(new WorshipServiceItemUpdateDTO { Id = 9 });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        /// <summary>A done delete answers Success with "Deleted successfully." and passes the identifier.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task DeleteItemAsync_Done_ReturnsDeletedAndPassesTheId()
        {
            var result = await Service().DeleteItemAsync(9);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
            Assert.Equal(9, _repository.ReceivedArgument);
            Assert.Equal([nameof(IWorshipServiceItemRepository.DeleteAsync)], _repository.Calls);
        }

        /// <summary>An item used by a live rehearsal answers Conflict with the in-use message.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task DeleteItemAsync_InUse_ReturnsConflict()
        {
            _repository.Outcome = new WorshipPlannerSaveResult { Result = (int)WorshipPlannerSaveStatus.InUse };

            var result = await Service().DeleteItemAsync(9);

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(ParishMessages.WorshipItemInUse, result.StatusMessage);
            Assert.Equal("This Schedule Item Is Used By A Rehearsal And Cannot Be Deleted.", result.StatusMessage);
        }

        /// <summary>A refused delete answers the status and message of MapRefusal.</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Refusals))]
        public async Task DeleteItemAsync_Refused_ReturnsTheStatusAndMessage(WorshipPlannerSaveStatus status, int code, string message)
        {
            _repository.Outcome = new WorshipPlannerSaveResult { Result = (int)status };

            var result = await Service().DeleteItemAsync(9);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        /// <summary>Every method refuses a request without a user, without a database call.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task EveryMethod_NoUser_ReturnsUnAuthorizedWithoutReading()
        {
            var service = Service(TestUsers.Anonymous());

            ResultArgs[] results =
            [
                await service.GetItemsAsync(3), await service.GetItemAsync(9), await service.GetOptionsAsync(3), await service.AddItemAsync(new WorshipServiceItemDTO { ServiceId = 3 }),
                await service.UpdateItemAsync(new WorshipServiceItemUpdateDTO { Id = 9 }), await service.DeleteItemAsync(9)
            ];

            Assert.All(results, result => Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage));
            Assert.All(results, result => Assert.Null(result.ResultData));
            Assert.Empty(_repository.Calls);
            Assert.Empty(_logger.Entries);
        }

        /// <summary>Every method answers InternalServerError when the repository throws, and logs the error with its template and the context's parish and user.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task EveryMethod_RepositoryThrows_ReturnsInternalServerErrorAndLogs()
        {
            _repository.Throws = true;
            var service = Service();

            ResultArgs[] results =
            [
                await service.GetItemsAsync(3), await service.GetItemAsync(9), await service.GetOptionsAsync(3), await service.AddItemAsync(new WorshipServiceItemDTO { ServiceId = 3 }),
                await service.UpdateItemAsync(new WorshipServiceItemUpdateDTO { Id = 9 }), await service.DeleteItemAsync(9)
            ];

            Assert.All(results, result => Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage));
            Assert.All(results, result => Assert.Null(result.ResultData));
            Assert.Equal(
                [
                    ParishLogMessages.GetWorshipPlannerFailed, ParishLogMessages.GetWorshipPlannerFailed, ParishLogMessages.GetWorshipPlannerFailed,
                    ParishLogMessages.SaveWorshipPlannerFailed, ParishLogMessages.SaveWorshipPlannerFailed, ParishLogMessages.DeleteWorshipPlannerFailed
                ],
                _logger.Entries.Select(entry => entry.Template));
            Assert.Equal("Error while saving the worship planner of parish 12 by user 7", _logger.Entries[3].Message);
            Assert.Equal("Error while deleting worship planner item 9 by user 7", _logger.Entries[5].Message);
            Assert.All(_logger.Entries, entry => Assert.IsType<InvalidOperationException>(entry.Exception));
        }

        /// <summary>The methods that take a form refuse a null one, without a database call.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Methods_NullInput_Throw()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().AddItemAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().UpdateItemAsync(null!));
            Assert.Empty(_repository.Calls);
        }

        /// <summary>The repository takes the user and the parish from the context: no method of its interface takes a parish, a user or an audit value.</summary>
        [Fact]
        public void Repository_TakesTheUserAndParishFromTheContext()
        {
            Assert.Contains(typeof(WorshipServiceItemRepository).GetConstructors().Single().GetParameters(), parameter => parameter.ParameterType == typeof(UserContextData));
            Assert.All(
                typeof(IWorshipServiceItemRepository).GetMethods().SelectMany(method => method.GetParameters()),
                parameter => Assert.False(parameter.Name is "parishId" or "userId" or "createdBy" or "updatedBy"));
        }

        /// <summary>MapRefusal maps every refused outcome to its status and message.</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        [Theory]
        [MemberData(nameof(Refusals))]
        public void MapRefusal_EveryRefusal_MapsToItsStatusAndMessage(WorshipPlannerSaveStatus status, int code, string message)
        {
            var (statusCode, statusMessage) = WorshipServiceItemService.MapRefusal(status);

            Assert.Equal(code, statusCode);
            Assert.Equal(message, statusMessage);
        }

        /// <summary>MapRefusal answers a failed save for Done (not a refusal) and for an unknown outcome.</summary>
        /// <param name="status">The procedure outcome.</param>
        [Theory]
        [InlineData(WorshipPlannerSaveStatus.Done)]
        [InlineData((WorshipPlannerSaveStatus)(-50))]
        public void MapRefusal_DoneOrUnknown_IsAFailedSave(WorshipPlannerSaveStatus status)
        {
            var (statusCode, statusMessage) = WorshipServiceItemService.MapRefusal(status);

            Assert.Equal(ErrorCodes.InternalServerError, statusCode);
            Assert.Equal(ErrorMessages.SaveFailed, statusMessage);
        }

        /// <summary>Every value of WorshipPlannerSaveStatus is covered by the refusal rows or is Done.</summary>
        [Fact]
        public void Refusals_CoverEveryOutcome()
        {
            WorshipPlannerSaveStatus[] covered = [.. Refusals.Select(row => (WorshipPlannerSaveStatus)row[0]), WorshipPlannerSaveStatus.Done];

            Assert.Equal(Enum.GetValues<WorshipPlannerSaveStatus>().Order(), covered.Order());
        }

        /// <summary>The refusal messages are the catalog texts.</summary>
        [Fact]
        public void RefusalMessages_AreTheCatalogTexts()
        {
            Assert.Equal("This Order No Already Exists In The Service.", ParishMessages.WorshipItemOrderExists);
            Assert.Equal("This Schedule Item Is Used By A Rehearsal And Cannot Be Deleted.", ParishMessages.WorshipItemInUse);
            Assert.Equal("The Selected Team Is Not A Team Of This Service.", ParishMessages.WorshipItemTeamInvalid);
            Assert.Equal("A Selected Song Is Not A Song Of The Parish.", ParishMessages.WorshipItemSongInvalid);
        }
    }
}
