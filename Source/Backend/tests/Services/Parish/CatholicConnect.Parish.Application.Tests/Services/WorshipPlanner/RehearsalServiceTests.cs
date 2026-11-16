namespace CatholicConnect.Parish.Application.Tests.Services.WorshipPlanner
{
    /// <summary>
    /// Tests for <see cref="RehearsalService"/>: the rehearsals and the schedule items of a service (empty without a database call for a non-positive service),
    /// one rehearsal found or not (NotFound without a database call for a non-positive id), the add Created with the new id, the update and delete outcomes,
    /// every refused outcome mapped by MapRefusal (404 NotFound; 422 schedule item not of the service; a failed save otherwise), the unauthenticated refusal
    /// without a database call, the logged exception paths with the context's parish and user, the null inputs and the repository that takes the user and the
    /// parish from the context.
    /// </summary>
    public class RehearsalServiceTests
    {
        private readonly FakeRehearsalRepository _repository = new();
        private readonly MessageLogger<RehearsalService> _logger = new();

        /// <summary>Gets every refused outcome of Parish.usp_Rehearsal_Manage with the status code and message MapRefusal gives it.</summary>
        public static TheoryData<WorshipPlannerSaveStatus, int, string> Refusals { get; } = new()
        {
            { WorshipPlannerSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound },
            { WorshipPlannerSaveStatus.ReferenceInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.RehearsalItemInvalid },
            { WorshipPlannerSaveStatus.Exists, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed },
            { WorshipPlannerSaveStatus.StartTaken, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed },
            { WorshipPlannerSaveStatus.SongInvalid, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed },
            { WorshipPlannerSaveStatus.RoleInvalid, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed },
            { WorshipPlannerSaveStatus.InUse, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed }
        };

        /// <summary>Creates the service over the fakes.</summary>
        /// <param name="user">The user, or null for the signed-in test user.</param>
        /// <returns>The service.</returns>
        private RehearsalService Service(UserContextData? user = null)
        {
            return new RehearsalService(_repository, user ?? TestUsers.SignedIn(), _logger);
        }

        /// <summary>The rehearsals read passes the service on and answers its rehearsals.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetRehearsalsAsync_Service_ReturnsSuccessWithTheRehearsals()
        {
            var result = await Service().GetRehearsalsAsync(3);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Rehearsals, result.ResultData);
            Assert.Equal(3, _repository.ReceivedArgument);
            Assert.Equal([nameof(IRehearsalRepository.GetListAsync)], _repository.Calls);
        }

        /// <summary>The options read passes the service on and answers its schedule items.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetOptionsAsync_Service_ReturnsSuccessWithTheItems()
        {
            var result = await Service().GetOptionsAsync(3);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Options, result.ResultData);
            Assert.Equal(3, _repository.ReceivedArgument);
            Assert.Equal([nameof(IRehearsalRepository.GetOptionsAsync)], _repository.Calls);
        }

        /// <summary>A non-positive service answers empty lists without a database call.</summary>
        /// <param name="serviceId">The service.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public async Task ListAndOptions_NonPositiveService_ReturnEmptyWithoutReading(int serviceId)
        {
            var service = Service();

            var rehearsals = await service.GetRehearsalsAsync(serviceId);
            var options = await service.GetOptionsAsync(serviceId);

            Assert.Equal(ErrorCodes.Success, rehearsals.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, rehearsals.StatusMessage);
            Assert.Empty(Assert.IsType<List<RehearsalListResult>>(rehearsals.ResultData));
            Assert.Equal(ErrorCodes.Success, options.StatusCode);
            Assert.Empty(Assert.IsType<List<WorshipItemOptionResult>>(options.ResultData));
            Assert.Empty(_repository.Calls);
        }

        /// <summary>The read answers the rehearsal, or NotFound when it is not a rehearsal of a service of the parish.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetRehearsalAsync_FoundAndNotFound_ReturnTheirStatus()
        {
            var rehearsal = _repository.Rehearsal;
            var found = await Service().GetRehearsalAsync(11);
            _repository.Rehearsal = null;
            var missing = await Service().GetRehearsalAsync(11);

            Assert.Equal(ErrorCodes.Success, found.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, found.StatusMessage);
            Assert.Same(rehearsal, found.ResultData);
            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, missing.StatusMessage);
            Assert.Null(missing.ResultData);
            Assert.Equal(11, _repository.ReceivedArgument);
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

            ResultArgs[] results = [await service.GetRehearsalAsync(id), await service.DeleteRehearsalAsync(id)];

            Assert.All(results, result => Assert.Equal(ErrorCodes.NotFound, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage));
            Assert.All(results, result => Assert.Null(result.ResultData));
            Assert.Empty(_repository.Calls);
            Assert.Empty(_logger.Entries);
        }

        /// <summary>A saved rehearsal answers Created with "Saved Successfully." and the new identifier.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task AddRehearsalAsync_Saved_ReturnsCreatedWithTheId()
        {
            _repository.Outcome = new WorshipPlannerSaveResult { Result = 31 };
            var input = new RehearsalDTO { ServiceId = 3, ItemId = 9, Title = "Choir Practice" };

            var result = await Service().AddRehearsalAsync(input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(31, result.ResultData);
            Assert.Same(input, _repository.ReceivedArgument);
            Assert.Equal([nameof(IRehearsalRepository.AddAsync)], _repository.Calls);
        }

        /// <summary>A refused add answers the status and message of MapRefusal, without an identifier and without a log.</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Refusals))]
        public async Task AddRehearsalAsync_Refused_ReturnsTheStatusAndMessage(WorshipPlannerSaveStatus status, int code, string message)
        {
            _repository.Outcome = new WorshipPlannerSaveResult { Result = (int)status };

            var result = await Service().AddRehearsalAsync(new RehearsalDTO { ServiceId = 3 });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Empty(_logger.Entries);
        }

        /// <summary>A schedule item that is not an item of the service answers 422 with the rehearsal text, for the add and the update.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Saves_ItemNotOfTheService_Return422()
        {
            _repository.Outcome = new WorshipPlannerSaveResult { Result = (int)WorshipPlannerSaveStatus.ReferenceInvalid };
            var service = Service();

            ResultArgs[] results = [await service.AddRehearsalAsync(new RehearsalDTO { ServiceId = 3 }), await service.UpdateRehearsalAsync(new RehearsalUpdateDTO { Id = 11 })];

            Assert.All(results, result => Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode));
            Assert.All(results, result => Assert.Equal("The Selected Schedule Is Not An Item Of This Service.", result.StatusMessage));
        }

        /// <summary>A done update answers Success with "Updated Successfully." and passes the form.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task UpdateRehearsalAsync_Done_ReturnsUpdatedAndPassesTheForm()
        {
            var input = new RehearsalUpdateDTO { Id = 11, ItemId = 9 };

            var result = await Service().UpdateRehearsalAsync(input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Same(input, _repository.ReceivedArgument);
            Assert.Equal([nameof(IRehearsalRepository.UpdateAsync)], _repository.Calls);
        }

        /// <summary>A refused update answers the status and message of MapRefusal.</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Refusals))]
        public async Task UpdateRehearsalAsync_Refused_ReturnsTheStatusAndMessage(WorshipPlannerSaveStatus status, int code, string message)
        {
            _repository.Outcome = new WorshipPlannerSaveResult { Result = (int)status };

            var result = await Service().UpdateRehearsalAsync(new RehearsalUpdateDTO { Id = 11 });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        /// <summary>A done delete answers Success with "Deleted Successfully." and passes the identifier.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task DeleteRehearsalAsync_Done_ReturnsDeletedAndPassesTheId()
        {
            var result = await Service().DeleteRehearsalAsync(11);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
            Assert.Equal(11, _repository.ReceivedArgument);
            Assert.Equal([nameof(IRehearsalRepository.DeleteAsync)], _repository.Calls);
        }

        /// <summary>A refused delete answers the status and message of MapRefusal.</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Refusals))]
        public async Task DeleteRehearsalAsync_Refused_ReturnsTheStatusAndMessage(WorshipPlannerSaveStatus status, int code, string message)
        {
            _repository.Outcome = new WorshipPlannerSaveResult { Result = (int)status };

            var result = await Service().DeleteRehearsalAsync(11);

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
                await service.GetRehearsalsAsync(3), await service.GetRehearsalAsync(11), await service.GetOptionsAsync(3), await service.AddRehearsalAsync(new RehearsalDTO { ServiceId = 3 }),
                await service.UpdateRehearsalAsync(new RehearsalUpdateDTO { Id = 11 }), await service.DeleteRehearsalAsync(11)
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
                await service.GetRehearsalsAsync(3), await service.GetRehearsalAsync(11), await service.GetOptionsAsync(3), await service.AddRehearsalAsync(new RehearsalDTO { ServiceId = 3 }),
                await service.UpdateRehearsalAsync(new RehearsalUpdateDTO { Id = 11 }), await service.DeleteRehearsalAsync(11)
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
            Assert.Equal("Error while reading the worship planner of parish 12", _logger.Entries[0].Message);
            Assert.Equal("Error while saving the worship planner of parish 12 by user 7", _logger.Entries[4].Message);
            Assert.Equal("Error while deleting worship planner item 11 by user 7", _logger.Entries[5].Message);
            Assert.All(_logger.Entries, entry => Assert.IsType<InvalidOperationException>(entry.Exception));
        }

        /// <summary>The methods that take a form refuse a null one, without a database call.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Methods_NullInput_Throw()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().AddRehearsalAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().UpdateRehearsalAsync(null!));
            Assert.Empty(_repository.Calls);
        }

        /// <summary>The repository takes the user and the parish from the context: no method of its interface takes a parish, a user or an audit value.</summary>
        [Fact]
        public void Repository_TakesTheUserAndParishFromTheContext()
        {
            Assert.Contains(typeof(RehearsalRepository).GetConstructors().Single().GetParameters(), parameter => parameter.ParameterType == typeof(UserContextData));
            Assert.All(
                typeof(IRehearsalRepository).GetMethods().SelectMany(method => method.GetParameters()),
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
            var (statusCode, statusMessage) = RehearsalService.MapRefusal(status);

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
            var (statusCode, statusMessage) = RehearsalService.MapRefusal(status);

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
    }
}
