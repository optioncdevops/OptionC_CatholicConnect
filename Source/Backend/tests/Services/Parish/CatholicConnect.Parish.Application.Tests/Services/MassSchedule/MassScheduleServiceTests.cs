namespace CatholicConnect.Parish.Application.Tests.Services.MassSchedule
{
    /// <summary>
    /// Tests for <see cref="MassScheduleService"/>: the reads (churches, schedule rows, one schedule found or not, options, places), a non-positive church that
    /// answers an empty list and non-positive ids that answer NotFound without a database call, the schedule add with the new id, the place save (an add
    /// Created with the id, a rename Success, an existing name a conflict, a missing place NotFound), the update and delete outcomes, every outcome of MapRefusal,
    /// the unauthenticated refusal without a database call, the logged exception paths with their templates and the null inputs.
    /// </summary>
    public class MassScheduleServiceTests
    {
        private readonly FakeMassScheduleRepository _repository = new();
        private readonly RecordingLogger<MassScheduleService> _logger = new();

        /// <summary>Gets every refused outcome of the procedures with the status code and message MapRefusal gives it.</summary>
        public static TheoryData<MassScheduleSaveStatus, int, string> Refusals { get; } = new()
        {
            { MassScheduleSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound },
            { MassScheduleSaveStatus.Exists, ErrorCodes.Conflict, ParishMessages.MassScheduleExists },
            { MassScheduleSaveStatus.PlaceInUse, ErrorCodes.Conflict, ParishMessages.MassPlaceInUse },
            { MassScheduleSaveStatus.NoTime, ErrorCodes.UnprocessableEntity, ParishMessages.MassScheduleNoTime },
            { MassScheduleSaveStatus.LanguageInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.MassScheduleLanguageInvalid },
            { MassScheduleSaveStatus.DaysInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.MassScheduleDaysInvalid },
            { MassScheduleSaveStatus.PlaceInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.MassSchedulePlaceInvalid },
            { MassScheduleSaveStatus.DateRequired, ErrorCodes.UnprocessableEntity, ParishMessages.MassScheduleDateRequired }
        };

        /// <summary>Creates the service over the fakes.</summary>
        /// <param name="user">The user, or null for the signed-in test user.</param>
        /// <returns>The service.</returns>
        private MassScheduleService Service(UserContextData? user = null)
        {
            return new MassScheduleService(_repository, user ?? TestUsers.SignedIn(), _logger);
        }

        /// <summary>The templates of the entries written at one level, in order.</summary>
        /// <param name="level">The level.</param>
        /// <returns>The templates (an empty text for an entry without one).</returns>
        private string[] Logged(LogLevel level)
        {
            return [.. _logger.Entries.Where(entry => entry.Level == level).Select(entry => entry.Template ?? string.Empty)];
        }

        /// <summary>The churches read answers the parish and its mission parishes.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetChurchesAsync_Churches_ReturnsSuccessWithTheChurches()
        {
            var result = await Service().GetChurchesAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Churches, result.ResultData);
            Assert.Equal([nameof(IMassScheduleRepository.GetChurchesAsync)], _repository.Calls);
        }

        /// <summary>The schedule read passes the church on and answers its rows.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetScheduleAsync_Church_ReturnsSuccessAndPassesTheChurch()
        {
            var result = await Service().GetScheduleAsync(12);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Rows, result.ResultData);
            Assert.Equal(12, _repository.ReceivedArgument);
            Assert.Equal([nameof(IMassScheduleRepository.GetScheduleAsync)], _repository.Calls);
        }

        /// <summary>A non-positive church answers an empty list without a database call.</summary>
        /// <param name="churchId">The church.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public async Task GetScheduleAsync_NonPositiveChurch_ReturnsAnEmptyListWithoutReading(int churchId)
        {
            var result = await Service().GetScheduleAsync(churchId);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Empty(Assert.IsType<List<MassScheduleRowResult>>(result.ResultData));
            Assert.Empty(_repository.Calls);
        }

        /// <summary>The schedule read answers the schedule, or NotFound when it is not of the parish or its mission parishes.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetMassScheduleAsync_FoundAndNotFound_ReturnTheirStatus()
        {
            var schedule = _repository.Schedule;
            var found = await Service().GetMassScheduleAsync(3);
            _repository.Schedule = null;
            var missing = await Service().GetMassScheduleAsync(3);

            Assert.Equal(ErrorCodes.Success, found.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, found.StatusMessage);
            Assert.Same(schedule, found.ResultData);
            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, missing.StatusMessage);
            Assert.Null(missing.ResultData);
            Assert.Equal(3, _repository.ReceivedArgument);
            Assert.Equal([nameof(IMassScheduleRepository.GetByIdAsync), nameof(IMassScheduleRepository.GetByIdAsync)], _repository.Calls);
        }

        /// <summary>The options read answers the lists of the form.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetOptionsAsync_Lists_ReturnsSuccessWithTheLists()
        {
            var result = await Service().GetOptionsAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Options, result.ResultData);
            Assert.Equal([nameof(IMassScheduleRepository.GetOptionsAsync)], _repository.Calls);
        }

        /// <summary>The places read answers the places of the parish.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetPlacesAsync_Places_ReturnsSuccessWithThePlaces()
        {
            var result = await Service().GetPlacesAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Places, result.ResultData);
            Assert.Equal([nameof(IMassScheduleRepository.GetPlacesAsync)], _repository.Calls);
        }

        /// <summary>A non-positive id answers NotFound without a database call in the read and the two deletes.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public async Task GetAndDeletes_NonPositiveId_ReturnNotFoundWithoutReading(int id)
        {
            var service = Service();

            ResultArgs[] results = [await service.GetMassScheduleAsync(id), await service.DeleteMassScheduleAsync(id), await service.DeletePlaceAsync(id)];

            Assert.All(results, result => Assert.Equal(ErrorCodes.NotFound, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage));
            Assert.All(results, result => Assert.Null(result.ResultData));
            Assert.Empty(_repository.Calls);
            Assert.Empty(_logger.Entries);
        }

        /// <summary>A saved schedule answers Created with the new identifier.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task AddMassScheduleAsync_Saved_ReturnsCreatedWithTheId()
        {
            _repository.Outcome = new MassScheduleSaveResult { Result = 12 };
            var input = new MassScheduleDTO { ChurchId = 12, TypeId = 1 };

            var result = await Service().AddMassScheduleAsync(input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal("Saved Successfully.", result.StatusMessage);
            Assert.Equal(12, result.ResultData);
            Assert.Same(input, _repository.ReceivedArgument);
            Assert.Equal([nameof(IMassScheduleRepository.AddAsync)], _repository.Calls);
        }

        /// <summary>A refused add answers the status and message of MapRefusal, without an identifier.</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Refusals))]
        public async Task AddMassScheduleAsync_Refused_ReturnsTheStatusAndMessage(MassScheduleSaveStatus status, int code, string message)
        {
            _repository.Outcome = new MassScheduleSaveResult { Result = (int)status };

            var result = await Service().AddMassScheduleAsync(new MassScheduleDTO());

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Empty(_logger.Entries);
        }

        /// <summary>A new place (id 0) answers Created with the new place identifier.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task SavePlaceAsync_Added_ReturnsCreatedWithTheId()
        {
            _repository.PlaceOutcome = new MassScheduleSaveResult { Result = 8 };
            var input = new MassPlaceDTO { Name = "Main Church" };

            var result = await Service().SavePlaceAsync(input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(8, result.ResultData);
            Assert.Same(input, _repository.ReceivedArgument);
            Assert.Equal([nameof(IMassScheduleRepository.SavePlaceAsync)], _repository.Calls);
        }

        /// <summary>A renamed place (positive id, Done) answers Success with "Updated Successfully." and no identifier.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task SavePlaceAsync_Renamed_ReturnsUpdated()
        {
            _repository.PlaceOutcome = new MassScheduleSaveResult { Result = (int)MassScheduleSaveStatus.Done };
            var input = new MassPlaceDTO { Id = 4, Name = "Chapel" };

            var result = await Service().SavePlaceAsync(input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Equal("Updated Successfully.", result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        /// <summary>A place name that exists answers Conflict with "Place Name Already Exists." and no identifier, for an add and a rename.</summary>
        /// <param name="id">The place identifier.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(0)]
        [InlineData(4)]
        public async Task SavePlaceAsync_Exists_ReturnsConflict(int id)
        {
            _repository.PlaceOutcome = new MassScheduleSaveResult { Result = (int)MassScheduleSaveStatus.Exists };

            var result = await Service().SavePlaceAsync(new MassPlaceDTO { Id = id, Name = "Main Church" });

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(ParishMessages.MassPlaceExists, result.StatusMessage);
            Assert.Equal("Place Name Already Exists.", result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Empty(_logger.Entries);
        }

        /// <summary>A place that is not of the parish answers NotFound and no identifier, for an add and a rename.</summary>
        /// <param name="id">The place identifier.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(0)]
        [InlineData(4)]
        public async Task SavePlaceAsync_NotFound_ReturnsNotFound(int id)
        {
            _repository.PlaceOutcome = new MassScheduleSaveResult { Result = (int)MassScheduleSaveStatus.NotFound };

            var result = await Service().SavePlaceAsync(new MassPlaceDTO { Id = id, Name = "Main Church" });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        /// <summary>A done update answers Success with "Updated Successfully." and passes the form.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task UpdateMassScheduleAsync_Done_ReturnsUpdatedAndPassesTheForm()
        {
            var input = new MassScheduleUpdateDTO { Id = 3 };

            var result = await Service().UpdateMassScheduleAsync(input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Same(input, _repository.ReceivedArgument);
            Assert.Equal([nameof(IMassScheduleRepository.UpdateAsync)], _repository.Calls);
        }

        /// <summary>A refused update answers the status and message of MapRefusal.</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Refusals))]
        public async Task UpdateMassScheduleAsync_Refused_ReturnsTheStatusAndMessage(MassScheduleSaveStatus status, int code, string message)
        {
            _repository.Outcome = new MassScheduleSaveResult { Result = (int)status };

            var result = await Service().UpdateMassScheduleAsync(new MassScheduleUpdateDTO { Id = 3 });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        /// <summary>A done schedule delete answers Success with "Deleted Successfully." and passes the identifier.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task DeleteMassScheduleAsync_Done_ReturnsDeletedAndPassesTheId()
        {
            var result = await Service().DeleteMassScheduleAsync(3);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
            Assert.Equal("Deleted Successfully.", result.StatusMessage);
            Assert.Equal(3, _repository.ReceivedArgument);
            Assert.Equal([nameof(IMassScheduleRepository.DeleteAsync)], _repository.Calls);
        }

        /// <summary>A refused schedule delete answers the status and message of MapRefusal.</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Refusals))]
        public async Task DeleteMassScheduleAsync_Refused_ReturnsTheStatusAndMessage(MassScheduleSaveStatus status, int code, string message)
        {
            _repository.Outcome = new MassScheduleSaveResult { Result = (int)status };

            var result = await Service().DeleteMassScheduleAsync(3);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        /// <summary>A done place delete answers Success with "Deleted Successfully." and passes the identifier.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task DeletePlaceAsync_Done_ReturnsDeletedAndPassesTheId()
        {
            var result = await Service().DeletePlaceAsync(4);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
            Assert.Equal(4, _repository.ReceivedArgument);
            Assert.Equal([nameof(IMassScheduleRepository.DeletePlaceAsync)], _repository.Calls);
        }

        /// <summary>A place used by a live schedule answers Conflict with the in-use message.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task DeletePlaceAsync_InUse_ReturnsConflict()
        {
            _repository.PlaceOutcome = new MassScheduleSaveResult { Result = (int)MassScheduleSaveStatus.PlaceInUse };

            var result = await Service().DeletePlaceAsync(4);

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(ParishMessages.MassPlaceInUse, result.StatusMessage);
        }

        /// <summary>A refused place delete answers the status and message of MapRefusal.</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Refusals))]
        public async Task DeletePlaceAsync_Refused_ReturnsTheStatusAndMessage(MassScheduleSaveStatus status, int code, string message)
        {
            _repository.PlaceOutcome = new MassScheduleSaveResult { Result = (int)status };

            var result = await Service().DeletePlaceAsync(4);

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
                await service.GetChurchesAsync(), await service.GetScheduleAsync(12), await service.GetMassScheduleAsync(3), await service.GetOptionsAsync(),
                await service.GetPlacesAsync(), await service.AddMassScheduleAsync(new MassScheduleDTO()), await service.SavePlaceAsync(new MassPlaceDTO { Name = "Main Church" }),
                await service.UpdateMassScheduleAsync(new MassScheduleUpdateDTO { Id = 3 }), await service.DeleteMassScheduleAsync(3), await service.DeletePlaceAsync(4)
            ];

            Assert.All(results, result => Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage));
            Assert.All(results, result => Assert.Null(result.ResultData));
            Assert.Empty(_repository.Calls);
            Assert.Empty(_logger.Entries);
        }

        /// <summary>Every method answers InternalServerError when the repository throws, and logs the error with its template.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task EveryMethod_RepositoryThrows_ReturnsInternalServerErrorAndLogs()
        {
            _repository.Throws = true;
            var service = Service();

            ResultArgs[] results =
            [
                await service.GetChurchesAsync(), await service.GetScheduleAsync(12), await service.GetMassScheduleAsync(3), await service.GetOptionsAsync(),
                await service.GetPlacesAsync(), await service.AddMassScheduleAsync(new MassScheduleDTO()), await service.SavePlaceAsync(new MassPlaceDTO { Name = "Main Church" }),
                await service.UpdateMassScheduleAsync(new MassScheduleUpdateDTO { Id = 3 }), await service.DeleteMassScheduleAsync(3), await service.DeletePlaceAsync(4)
            ];

            Assert.All(results, result => Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage));
            Assert.All(results, result => Assert.Null(result.ResultData));
            Assert.Equal(
                [
                    ParishLogMessages.GetMassScheduleFailed, ParishLogMessages.GetMassScheduleFailed, ParishLogMessages.GetMassScheduleFailed,
                    ParishLogMessages.GetMassScheduleFailed, ParishLogMessages.GetMassScheduleFailed, ParishLogMessages.SaveMassScheduleFailed,
                    ParishLogMessages.SaveMassScheduleFailed, ParishLogMessages.SaveMassScheduleFailed, ParishLogMessages.DeleteMassScheduleFailed,
                    ParishLogMessages.DeleteMassScheduleFailed
                ],
                Logged(LogLevel.Error));
            Assert.All(_logger.Entries, entry => Assert.IsType<InvalidOperationException>(entry.Exception));
        }

        /// <summary>The methods that take a form refuse a null one, without a database call.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Methods_NullInput_Throw()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().AddMassScheduleAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().SavePlaceAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().UpdateMassScheduleAsync(null!));
            Assert.Empty(_repository.Calls);
        }

        /// <summary>MapRefusal maps every refused outcome to its status and message.</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        [Theory]
        [MemberData(nameof(Refusals))]
        public void MapRefusal_EveryRefusal_MapsToItsStatusAndMessage(MassScheduleSaveStatus status, int code, string message)
        {
            var (statusCode, statusMessage) = MassScheduleService.MapRefusal(status);

            Assert.Equal(code, statusCode);
            Assert.Equal(message, statusMessage);
        }

        /// <summary>MapRefusal answers a failed save for Done (not a refusal) and for an unknown outcome.</summary>
        /// <param name="status">The procedure outcome.</param>
        [Theory]
        [InlineData(MassScheduleSaveStatus.Done)]
        [InlineData((MassScheduleSaveStatus)(-50))]
        public void MapRefusal_DoneOrUnknown_IsAFailedSave(MassScheduleSaveStatus status)
        {
            var (statusCode, statusMessage) = MassScheduleService.MapRefusal(status);

            Assert.Equal(ErrorCodes.InternalServerError, statusCode);
            Assert.Equal(ErrorMessages.SaveFailed, statusMessage);
        }

        /// <summary>Every value of MassScheduleSaveStatus is covered by the refusal rows or is Done.</summary>
        [Fact]
        public void Refusals_CoverEveryOutcome()
        {
            MassScheduleSaveStatus[] covered = [.. Refusals.Select(row => (MassScheduleSaveStatus)row[0]), MassScheduleSaveStatus.Done];

            Assert.Equal(Enum.GetValues<MassScheduleSaveStatus>().Order(), covered.Order());
        }

        /// <summary>The refusal messages and the log templates are the catalog texts.</summary>
        [Fact]
        public void RefusalMessages_AreTheCatalogTexts()
        {
            Assert.Equal("This Mass Schedule Already Exists.", ParishMessages.MassScheduleExists);
            Assert.Equal("The Selected Days Do Not Fit The Schedule Type.", ParishMessages.MassScheduleDaysInvalid);
            Assert.Equal("A Selected Place Is Not Valid.", ParishMessages.MassSchedulePlaceInvalid);
            Assert.Equal("A Selected Language Is Not Valid.", ParishMessages.MassScheduleLanguageInvalid);
            Assert.Equal("Add At Least One Mass Schedule Time.", ParishMessages.MassScheduleNoTime);
            Assert.Equal("Date Is Required.", ParishMessages.MassScheduleDateRequired);
            Assert.Equal("Place Name Already Exists.", ParishMessages.MassPlaceExists);
            Assert.Equal("This Place Is Used By A Mass Schedule And Cannot Be Deleted.", ParishMessages.MassPlaceInUse);
            Assert.Equal("Error while reading the mass schedule of parish {ParishId}", ParishLogMessages.GetMassScheduleFailed);
            Assert.Equal("Error while saving the mass schedule of parish {ParishId} by user {UserId}", ParishLogMessages.SaveMassScheduleFailed);
            Assert.Equal("Error while deleting mass schedule item {Id} by user {UserId}", ParishLogMessages.DeleteMassScheduleFailed);
        }
    }
}
