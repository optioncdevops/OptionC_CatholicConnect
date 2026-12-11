namespace CatholicConnect.Parish.Application.Tests.Services.StoreUnit
{
    /// <summary>
    /// Tests for <see cref="StoreUnitService"/>: the list and the read (found, not found, a non-positive id without a database call); the add, update and delete with the standard
    /// messages and every refused outcome of MapRefusal (the name exists 409, items use the unit 409, a system unit 409, not found 404); the unauthenticated refusal without a
    /// database call; and the logged exception paths with the context's values.
    /// </summary>
    public class StoreUnitServiceTests
    {
        private readonly FakeStoreUnitRepository _repository = new();
        private readonly MessageLogger<StoreUnitService> _logger = new();

        /// <summary>Gets users that are not signed in (no user, or a non-positive one).</summary>
        public static TheoryData<int> NoUsers { get; } = [0, -1];

        /// <summary>Gets identifiers that are not positive.</summary>
        public static TheoryData<int> NonPositive { get; } = [0, -1];

        /// <summary>Gets every refused outcome of the procedure with the status code and message MapRefusal gives it.</summary>
        public static TheoryData<StoreSaveStatus, int, string> Refusals { get; } = new()
        {
            { StoreSaveStatus.NameExists, ErrorCodes.Conflict, ParishMessages.StoreUnitNameExists },
            { StoreSaveStatus.UnitInUse, ErrorCodes.Conflict, ParishMessages.StoreUnitInUse },
            { StoreSaveStatus.SystemUnit, ErrorCodes.Conflict, ParishMessages.StoreUnitIsSystem },
            { StoreSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound }
        };

        /// <summary>Creates the service over the fake.</summary>
        /// <param name="user">The user, or null for the signed-in test user.</param>
        /// <returns>The service.</returns>
        private StoreUnitService Service(UserContextData? user = null)
        {
            return new StoreUnitService(_repository, user ?? TestUsers.SignedIn(), _logger);
        }

        /// <summary>The list passes the query on and answers the page.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetStoreUnitsAsync_PassesTheQueryOn()
        {
            var query = new StoreUnitQueryDTO { Search = "Bo", SortBy = StoreLimits.SortByItems, PageSize = 25 };

            var result = await Service().GetStoreUnitsAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Page, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
            Assert.Equal([nameof(FakeStoreUnitRepository.GetListAsync)], _repository.Calls);
        }

        /// <summary>The read answers the unit, or not found.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetStoreUnitAsync_FoundAndNotFound()
        {
            var found = await Service().GetStoreUnitAsync(105);

            Assert.Equal(ErrorCodes.Success, found.StatusCode);
            Assert.Same(_repository.Unit, found.ResultData);
            Assert.Equal(105, _repository.ReceivedArgument);

            _repository.Unit = null;
            var missing = await Service().GetStoreUnitAsync(106);

            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, missing.StatusMessage);
            Assert.Null(missing.ResultData);
        }

        /// <summary>A non-positive identifier is not found without a database call.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(NonPositive))]
        public async Task GetStoreUnitAsync_NonPositiveId_NotFoundWithoutACall(int id)
        {
            var result = await Service().GetStoreUnitAsync(id);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Empty(_repository.Calls);
        }

        /// <summary>An add answers Created with "Saved successfully." and the new identifier.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task AddStoreUnitAsync_Done_ReturnsCreatedWithTheId()
        {
            _repository.Outcome = new StoreOutcomeResult { Result = 109 };
            var form = new StoreUnitDTO { Name = "Bottle" };

            var result = await Service().AddStoreUnitAsync(form);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(109, result.ResultData);
            Assert.Same(form, _repository.ReceivedArgument);
        }

        /// <summary>An add that the procedure refuses answers the mapped status and message and no identifier.</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The status code.</param>
        /// <param name="message">The message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Refusals))]
        public async Task AddStoreUnitAsync_Refused_ReturnsTheMappedAnswer(StoreSaveStatus status, int code, string message)
        {
            _repository.Outcome = new StoreOutcomeResult { Result = (int)status };

            var result = await Service().AddStoreUnitAsync(new StoreUnitDTO { Name = "Bottle" });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        /// <summary>An update answers the mapped refusal.</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The status code.</param>
        /// <param name="message">The message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Refusals))]
        public async Task UpdateStoreUnitAsync_Refused_ReturnsTheMappedAnswer(StoreSaveStatus status, int code, string message)
        {
            _repository.Outcome = new StoreOutcomeResult { Result = (int)status };

            var result = await Service().UpdateStoreUnitAsync(new StoreUnitUpdateDTO { Id = 105, Name = "Bottle" });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        /// <summary>A done update answers Success with "Updated successfully.".</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task UpdateStoreUnitAsync_Done_ReturnsUpdatedSuccessfully()
        {
            var result = await Service().UpdateStoreUnitAsync(new StoreUnitUpdateDTO { Id = 105, Name = "Bottle" });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
        }

        /// <summary>A done update that switches Active answers "Activated Successfully." or "Deactivated Successfully.".</summary>
        /// <param name="wasActive">The current Active value.</param>
        /// <param name="isActive">The new Active value.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(false, true, "Activated Successfully.")]
        [InlineData(true, false, "Deactivated Successfully.")]
        public async Task UpdateStoreUnitAsync_StatusChanged_ReturnsActivatedOrDeactivated(bool wasActive, bool isActive, string message)
        {
            _repository.Unit = new StoreUnitResult { Id = 105, Name = "Bottle", IsActive = wasActive };

            var result = await Service().UpdateStoreUnitAsync(new StoreUnitUpdateDTO { Id = 105, Name = "Bottle", IsActive = isActive });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        /// <summary>A delete answers the mapped refusal.</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The status code.</param>
        /// <param name="message">The message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Refusals))]
        public async Task DeleteStoreUnitAsync_Refused_ReturnsTheMappedAnswer(StoreSaveStatus status, int code, string message)
        {
            _repository.Outcome = new StoreOutcomeResult { Result = (int)status };

            var result = await Service().DeleteStoreUnitAsync(105);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        /// <summary>A done delete answers "Deleted successfully.".</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task DeleteStoreUnitAsync_Done_ReturnsDeletedSuccessfully()
        {
            var result = await Service().DeleteStoreUnitAsync(105);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
        }

        /// <summary>A non-positive identifier is not found without a database call.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(NonPositive))]
        public async Task DeleteStoreUnitAsync_NonPositiveId_NotFoundWithoutACall(int id)
        {
            var result = await Service().DeleteStoreUnitAsync(id);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Empty(_repository.Calls);
        }

        /// <summary>A procedure outcome that is not a known refusal answers InternalServerError with the save-failed message.</summary>
        [Fact]
        public void MapRefusal_UnknownOutcome_IsAServerError()
        {
            var (code, message) = StoreUnitService.MapRefusal(StoreSaveStatus.Done);

            Assert.Equal(ErrorCodes.InternalServerError, code);
            Assert.Equal(ErrorMessages.SaveFailed, message);
        }

        /// <summary>Every method answers Unauthorized without a database call when no user is signed in.</summary>
        /// <param name="userId">The user.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(NoUsers))]
        public async Task EveryMethod_NoUser_ReturnsUnauthorizedWithoutACall(int userId)
        {
            var service = Service(new UserContextData { UserId = userId, ParishId = 12 });

            ResultArgs[] results =
            [
                await service.GetStoreUnitsAsync(new StoreUnitQueryDTO()), await service.GetStoreUnitAsync(105), await service.AddStoreUnitAsync(new StoreUnitDTO { Name = "Bottle" }),
                await service.UpdateStoreUnitAsync(new StoreUnitUpdateDTO { Id = 105, Name = "Bottle" }), await service.DeleteStoreUnitAsync(105)
            ];

            Assert.All(results, result => Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage));
            Assert.Empty(_repository.Calls);
        }

        /// <summary>An exception answers InternalServerError and logs the context's values; no exception text is returned.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task EveryMethod_RepositoryThrows_ReturnsInternalServerErrorAndLogs()
        {
            _repository.Throws = true;
            var service = Service();

            ResultArgs[] results =
            [
                await service.GetStoreUnitsAsync(new StoreUnitQueryDTO()), await service.GetStoreUnitAsync(105), await service.AddStoreUnitAsync(new StoreUnitDTO { Name = "Bottle" }),
                await service.UpdateStoreUnitAsync(new StoreUnitUpdateDTO { Id = 105, Name = "Bottle" }), await service.DeleteStoreUnitAsync(105)
            ];

            Assert.All(results, result => Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage));
            Assert.All(results, result => Assert.Null(result.ResultData));
            Assert.Equal(
                [
                    "Error while reading the Virtual Store units of parish 12", "Error while reading the Virtual Store units of parish 12",
                    "Error while saving a Virtual Store unit of parish 12 by user 7", "Error while saving a Virtual Store unit of parish 12 by user 7", "Error while deleting Virtual Store unit 105 by user 7"
                ],
                _logger.Entries.Select(entry => entry.Message));
        }

        /// <summary>A null input is refused before anything happens.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task NullInputs_Throw()
        {
            var service = Service();

            await Assert.ThrowsAsync<ArgumentNullException>(() => service.GetStoreUnitsAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => service.AddStoreUnitAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => service.UpdateStoreUnitAsync(null!));
        }
    }
}
