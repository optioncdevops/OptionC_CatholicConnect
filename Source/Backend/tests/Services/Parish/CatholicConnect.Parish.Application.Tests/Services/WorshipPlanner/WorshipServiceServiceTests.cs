namespace CatholicConnect.Parish.Application.Tests.Services.WorshipPlanner
{
    /// <summary>
    /// Tests for <see cref="WorshipServiceService"/>: the list passes the query on, one service found or not, the default times of a new service (the saved
    /// settings, or every time null), non-positive ids that answer NotFound without a database call, the add and the clone Created with the new id, the update
    /// and delete outcomes, every refused outcome mapped by MapRefusal (404 NotFound, 409 title exists or start taken, a failed save otherwise), the
    /// unauthenticated refusal without a database call, the logged exception paths with the parish and user of the context, the null inputs and the repository
    /// that takes the user and the parish from the context.
    /// </summary>
    public class WorshipServiceServiceTests
    {
        private readonly FakeWorshipServiceRepository _repository = new();
        private readonly FakeWorshipSettingRepository _settings = new();
        private readonly MessageLogger<WorshipServiceService> _logger = new();

        /// <summary>Gets every refused outcome of Parish.usp_WorshipService_Manage with the status code and message MapRefusal gives it.</summary>
        public static TheoryData<WorshipPlannerSaveStatus, int, string> Refusals { get; } = new()
        {
            { WorshipPlannerSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound },
            { WorshipPlannerSaveStatus.Exists, ErrorCodes.Conflict, ParishMessages.WorshipServiceTitleExists },
            { WorshipPlannerSaveStatus.StartTaken, ErrorCodes.Conflict, ParishMessages.WorshipServiceStartTaken },
            { WorshipPlannerSaveStatus.SongInvalid, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed },
            { WorshipPlannerSaveStatus.RoleInvalid, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed },
            { WorshipPlannerSaveStatus.ReferenceInvalid, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed },
            { WorshipPlannerSaveStatus.InUse, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed }
        };

        /// <summary>Gets the refusals the procedure gives a save: not found, the title exists, the start is taken.</summary>
        public static TheoryData<WorshipPlannerSaveStatus, int, string> SaveRefusals { get; } = new()
        {
            { WorshipPlannerSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound },
            { WorshipPlannerSaveStatus.Exists, ErrorCodes.Conflict, ParishMessages.WorshipServiceTitleExists },
            { WorshipPlannerSaveStatus.StartTaken, ErrorCodes.Conflict, ParishMessages.WorshipServiceStartTaken }
        };

        /// <summary>Creates the service over the fakes.</summary>
        /// <param name="user">The user, or null for the signed-in test user.</param>
        /// <returns>The service.</returns>
        private WorshipServiceService Service(UserContextData? user = null)
        {
            return new WorshipServiceService(_repository, _settings, user ?? TestUsers.SignedIn(), _logger);
        }

        /// <summary>The calls of both repositories, in order.</summary>
        /// <returns>The method names.</returns>
        private string[] AllCalls()
        {
            return [.. _repository.Calls, .. _settings.Calls];
        }

        /// <summary>The list passes the query on unchanged and answers the page.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetServicesAsync_Query_ReturnsSuccessWithThePage()
        {
            var query = new WorshipServiceQueryDTO { Search = "Sun", SortBy = WorshipPlannerLimits.SortByTitle, SortDescending = false };

            var result = await Service().GetServicesAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Page, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
            Assert.Equal(WorshipPlannerLimits.SortByTitle, query.SortBy);
            Assert.Equal([nameof(IWorshipServiceRepository.GetListAsync)], _repository.Calls);
        }

        /// <summary>The list leaves the default sort to the procedure: a query without a sort column is passed on without one.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetServicesAsync_NoSort_PassesTheQueryWithoutASort()
        {
            var query = new WorshipServiceQueryDTO();

            await Service().GetServicesAsync(query);

            Assert.Null(Assert.IsType<WorshipServiceQueryDTO>(_repository.ReceivedArgument).SortBy);
        }

        /// <summary>The read answers the service, or NotFound when it is not a live service of the parish.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetServiceAsync_FoundAndNotFound_ReturnTheirStatus()
        {
            var service = _repository.Service;
            var found = await Service().GetServiceAsync(3);
            _repository.Service = null;
            var missing = await Service().GetServiceAsync(3);

            Assert.Equal(ErrorCodes.Success, found.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, found.StatusMessage);
            Assert.Same(service, found.ResultData);
            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, missing.StatusMessage);
            Assert.Null(missing.ResultData);
            Assert.Equal(3, _repository.ReceivedArgument);
            Assert.Equal([nameof(IWorshipServiceRepository.GetByIdAsync), nameof(IWorshipServiceRepository.GetByIdAsync)], _repository.Calls);
        }

        /// <summary>The options answer the saved worship settings of the parish.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetOptionsAsync_SettingsSaved_ReturnsThem()
        {
            var result = await Service().GetOptionsAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_settings.Setting, result.ResultData);
            Assert.Equal([nameof(IWorshipSettingRepository.GetAsync)], _settings.Calls);
            Assert.Empty(_repository.Calls);
        }

        /// <summary>A parish without saved settings gets Success with every time null, not NotFound.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetOptionsAsync_NoSettings_ReturnsEveryTimeNull()
        {
            _settings.Setting = null;

            var result = await Service().GetOptionsAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            var times = Assert.IsType<WorshipSettingResult>(result.ResultData);
            Assert.All(typeof(WorshipSettingResult).GetProperties().Where(property => property.Name != nameof(WorshipSettingResult.OfficeTimings)), property => Assert.Null(property.GetValue(times)));
            Assert.Empty(times.OfficeTimings);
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

            ResultArgs[] results = [await service.GetServiceAsync(id), await service.DeleteServiceAsync(id)];

            Assert.All(results, result => Assert.Equal(ErrorCodes.NotFound, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage));
            Assert.All(results, result => Assert.Null(result.ResultData));
            Assert.Empty(AllCalls());
            Assert.Empty(_logger.Entries);
        }

        /// <summary>A saved service answers Created with "Saved successfully." and the new identifier.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task AddServiceAsync_Saved_ReturnsCreatedWithTheId()
        {
            _repository.Outcome = new WorshipPlannerSaveResult { Result = 15 };
            var input = new WorshipServiceDTO { Title = "Sunday Mass" };

            var result = await Service().AddServiceAsync(input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal("Saved successfully.", result.StatusMessage);
            Assert.Equal(15, result.ResultData);
            Assert.Same(input, _repository.ReceivedArgument);
            Assert.Equal([nameof(IWorshipServiceRepository.AddAsync)], _repository.Calls);
        }

        /// <summary>A refused add answers the status and message of MapRefusal, without an identifier and without a log.</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Refusals))]
        public async Task AddServiceAsync_Refused_ReturnsTheStatusAndMessage(WorshipPlannerSaveStatus status, int code, string message)
        {
            _repository.Outcome = new WorshipPlannerSaveResult { Result = (int)status };

            var result = await Service().AddServiceAsync(new WorshipServiceDTO());

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Empty(_logger.Entries);
        }

        /// <summary>A cloned service answers Created with "Saved successfully." and the new identifier.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task CloneServiceAsync_Cloned_ReturnsCreatedWithTheId()
        {
            _repository.Outcome = new WorshipPlannerSaveResult { Result = 16 };
            var input = new WorshipServiceCloneDTO { SourceId = 3, Title = "Sunday Mass Copy" };

            var result = await Service().CloneServiceAsync(input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(16, result.ResultData);
            Assert.Same(input, _repository.ReceivedArgument);
            Assert.Equal([nameof(IWorshipServiceRepository.CloneAsync)], _repository.Calls);
        }

        /// <summary>A refused clone answers the status and message of MapRefusal, without an identifier.</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Refusals))]
        public async Task CloneServiceAsync_Refused_ReturnsTheStatusAndMessage(WorshipPlannerSaveStatus status, int code, string message)
        {
            _repository.Outcome = new WorshipPlannerSaveResult { Result = (int)status };

            var result = await Service().CloneServiceAsync(new WorshipServiceCloneDTO { SourceId = 3 });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        /// <summary>The refusals a save meets answer 404 or 409 with the worship service texts.</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(SaveRefusals))]
        public async Task Saves_BusinessRefusal_Return404Or409(WorshipPlannerSaveStatus status, int code, string message)
        {
            _repository.Outcome = new WorshipPlannerSaveResult { Result = (int)status };
            var service = Service();

            ResultArgs[] results =
            [
                await service.AddServiceAsync(new WorshipServiceDTO()), await service.CloneServiceAsync(new WorshipServiceCloneDTO { SourceId = 3 }),
                await service.UpdateServiceAsync(new WorshipServiceUpdateDTO { Id = 3 })
            ];

            Assert.All(results, result => Assert.Equal(code, result.StatusCode));
            Assert.All(results, result => Assert.Equal(message, result.StatusMessage));
            Assert.All(results, result => Assert.Null(result.ResultData));
        }

        /// <summary>A done update answers Success with "Updated successfully." and passes the form.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task UpdateServiceAsync_Done_ReturnsUpdatedAndPassesTheForm()
        {
            var input = new WorshipServiceUpdateDTO { Id = 3, IsTemplate = true };

            var result = await Service().UpdateServiceAsync(input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Equal("Updated successfully.", result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Same(input, _repository.ReceivedArgument);
            Assert.Equal([nameof(IWorshipServiceRepository.UpdateAsync)], _repository.Calls);
        }

        /// <summary>A refused update answers the status and message of MapRefusal.</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Refusals))]
        public async Task UpdateServiceAsync_Refused_ReturnsTheStatusAndMessage(WorshipPlannerSaveStatus status, int code, string message)
        {
            _repository.Outcome = new WorshipPlannerSaveResult { Result = (int)status };

            var result = await Service().UpdateServiceAsync(new WorshipServiceUpdateDTO { Id = 3 });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        /// <summary>An update outcome that is neither Done nor a known refusal is a failed save.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task UpdateServiceAsync_UnknownOutcome_IsAFailedSave()
        {
            _repository.Outcome = new WorshipPlannerSaveResult { Result = 7 };

            var result = await Service().UpdateServiceAsync(new WorshipServiceUpdateDTO { Id = 3 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.SaveFailed, result.StatusMessage);
        }

        /// <summary>A done delete answers Success with "Deleted successfully." and passes the identifier.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task DeleteServiceAsync_Done_ReturnsDeletedAndPassesTheId()
        {
            var result = await Service().DeleteServiceAsync(3);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
            Assert.Equal("Deleted successfully.", result.StatusMessage);
            Assert.Equal(3, _repository.ReceivedArgument);
            Assert.Equal([nameof(IWorshipServiceRepository.DeleteAsync)], _repository.Calls);
        }

        /// <summary>A refused delete answers the status and message of MapRefusal.</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Refusals))]
        public async Task DeleteServiceAsync_Refused_ReturnsTheStatusAndMessage(WorshipPlannerSaveStatus status, int code, string message)
        {
            _repository.Outcome = new WorshipPlannerSaveResult { Result = (int)status };

            var result = await Service().DeleteServiceAsync(3);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        /// <summary>Every method refuses a request without a user (also when the context holds a parish), without a database call.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task EveryMethod_NoUser_ReturnsUnAuthorizedWithoutReading()
        {
            foreach (var user in new[] { TestUsers.Anonymous(), new UserContextData { ParishId = 12 } })
            {
                var service = Service(user);

                ResultArgs[] results =
                [
                    await service.GetServicesAsync(new WorshipServiceQueryDTO()), await service.GetServiceAsync(3), await service.GetOptionsAsync(),
                    await service.AddServiceAsync(new WorshipServiceDTO()), await service.CloneServiceAsync(new WorshipServiceCloneDTO { SourceId = 3 }),
                    await service.UpdateServiceAsync(new WorshipServiceUpdateDTO { Id = 3 }), await service.DeleteServiceAsync(3)
                ];

                Assert.All(results, result => Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode));
                Assert.All(results, result => Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage));
                Assert.All(results, result => Assert.Null(result.ResultData));
            }

            Assert.Empty(AllCalls());
            Assert.Empty(_logger.Entries);
        }

        /// <summary>Every method answers InternalServerError when a repository throws, and logs the error with its template and the context's parish and user.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task EveryMethod_RepositoryThrows_ReturnsInternalServerErrorAndLogs()
        {
            _repository.Throws = true;
            _settings.Throws = true;
            var service = Service();

            ResultArgs[] results =
            [
                await service.GetServicesAsync(new WorshipServiceQueryDTO()), await service.GetServiceAsync(3), await service.GetOptionsAsync(),
                await service.AddServiceAsync(new WorshipServiceDTO()), await service.CloneServiceAsync(new WorshipServiceCloneDTO { SourceId = 3 }),
                await service.UpdateServiceAsync(new WorshipServiceUpdateDTO { Id = 3 }), await service.DeleteServiceAsync(3)
            ];

            Assert.All(results, result => Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage));
            Assert.All(results, result => Assert.Null(result.ResultData));
            Assert.Equal(
                [
                    ParishLogMessages.GetWorshipPlannerFailed, ParishLogMessages.GetWorshipPlannerFailed, ParishLogMessages.GetWorshipPlannerFailed,
                    ParishLogMessages.SaveWorshipPlannerFailed, ParishLogMessages.SaveWorshipPlannerFailed, ParishLogMessages.SaveWorshipPlannerFailed,
                    ParishLogMessages.DeleteWorshipPlannerFailed
                ],
                _logger.Entries.Select(entry => entry.Template));
            Assert.All(_logger.Entries, entry => Assert.Equal(LogLevel.Error, entry.Level));
            Assert.All(_logger.Entries, entry => Assert.IsType<InvalidOperationException>(entry.Exception));
            Assert.Equal(
                [
                    "Error while reading the worship planner of parish 12", "Error while reading the worship planner of parish 12",
                    "Error while reading the worship planner of parish 12", "Error while saving the worship planner of parish 12 by user 7",
                    "Error while saving the worship planner of parish 12 by user 7", "Error while saving the worship planner of parish 12 by user 7",
                    "Error while deleting worship planner item 3 by user 7"
                ],
                _logger.Entries.Select(entry => entry.Message));
        }

        /// <summary>The methods that take a form refuse a null one, without a database call.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Methods_NullInput_Throw()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetServicesAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().AddServiceAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().CloneServiceAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().UpdateServiceAsync(null!));
            Assert.Empty(AllCalls());
        }

        /// <summary>The repositories take the user and the parish from the context: no method of their interfaces takes a parish, a user or an audit value.</summary>
        [Fact]
        public void Repositories_TakeTheUserAndParishFromTheContext()
        {
            Assert.Contains(typeof(WorshipServiceRepository).GetConstructors().Single().GetParameters(), parameter => parameter.ParameterType == typeof(UserContextData));
            Assert.Contains(typeof(WorshipSettingRepository).GetConstructors().Single().GetParameters(), parameter => parameter.ParameterType == typeof(UserContextData));
            Assert.All(
                typeof(IWorshipServiceRepository).GetMethods().Concat(typeof(IWorshipSettingRepository).GetMethods()).SelectMany(method => method.GetParameters()),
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
            var (statusCode, statusMessage) = WorshipServiceService.MapRefusal(status);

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
            var (statusCode, statusMessage) = WorshipServiceService.MapRefusal(status);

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

        /// <summary>The outcome codes are the procedure's, and the refusal messages and log templates are the catalog texts.</summary>
        [Fact]
        public void RefusalMessages_AreTheCatalogTexts()
        {
            Assert.Equal(-99, (int)WorshipPlannerSaveStatus.Exists);
            Assert.Equal(-98, (int)WorshipPlannerSaveStatus.StartTaken);
            Assert.Equal(-7, (int)WorshipPlannerSaveStatus.SongInvalid);
            Assert.Equal(-6, (int)WorshipPlannerSaveStatus.RoleInvalid);
            Assert.Equal(-5, (int)WorshipPlannerSaveStatus.ReferenceInvalid);
            Assert.Equal(-4, (int)WorshipPlannerSaveStatus.InUse);
            Assert.Equal(0, (int)WorshipPlannerSaveStatus.NotFound);
            Assert.Equal(1, (int)WorshipPlannerSaveStatus.Done);
            Assert.Equal("Service Title Already Exists.", ParishMessages.WorshipServiceTitleExists);
            Assert.Equal("Another Worship Service Starts At This Date And Time.", ParishMessages.WorshipServiceStartTaken);
            Assert.Equal("No record found.", ErrorMessages.NoRecordFound);
            Assert.Equal("Failed to save record.", ErrorMessages.SaveFailed);
            Assert.Equal("Error while reading the worship planner of parish {ParishId}", ParishLogMessages.GetWorshipPlannerFailed);
            Assert.Equal("Error while saving the worship planner of parish {ParishId} by user {UserId}", ParishLogMessages.SaveWorshipPlannerFailed);
            Assert.Equal("Error while deleting worship planner item {Id} by user {UserId}", ParishLogMessages.DeleteWorshipPlannerFailed);
        }
    }
}
