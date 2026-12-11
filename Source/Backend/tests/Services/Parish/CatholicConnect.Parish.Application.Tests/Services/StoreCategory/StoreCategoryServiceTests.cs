namespace CatholicConnect.Parish.Application.Tests.Services.StoreCategory
{
    /// <summary>
    /// Tests for <see cref="StoreCategoryService"/>: the list, the read (found, not found, a non-positive id without a database call) and the options; the add, update and
    /// delete with the standard messages and every refused outcome of MapRefusal (the name exists 409, the category holds items 409, not found 404); the unauthenticated
    /// refusal without a database call; and the logged exception paths with the context's values.
    /// </summary>
    public class StoreCategoryServiceTests
    {
        private readonly FakeStoreCategoryRepository _repository = new();
        private readonly MessageLogger<StoreCategoryService> _logger = new();

        /// <summary>Gets users that are not signed in (no user, or a non-positive one).</summary>
        public static TheoryData<int> NoUsers { get; } = [0, -1];

        /// <summary>Gets identifiers that are not positive.</summary>
        public static TheoryData<int> NonPositive { get; } = [0, -1];

        /// <summary>Gets every refused outcome of the procedure with the status code and message MapRefusal gives it.</summary>
        public static TheoryData<StoreSaveStatus, int, string> Refusals { get; } = new()
        {
            { StoreSaveStatus.NameExists, ErrorCodes.Conflict, ParishMessages.StoreCategoryNameExists },
            { StoreSaveStatus.CategoryInvalid, ErrorCodes.Conflict, ParishMessages.StoreCategoryHasItems },
            { StoreSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound }
        };

        /// <summary>Creates the service over the fake.</summary>
        /// <param name="user">The user, or null for the signed-in test user.</param>
        /// <returns>The service.</returns>
        private StoreCategoryService Service(UserContextData? user = null)
        {
            return new StoreCategoryService(_repository, user ?? TestUsers.SignedIn(), _logger);
        }

        /// <summary>The list passes the query on and answers the page.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetStoreCategoriesAsync_PassesTheQueryOn()
        {
            var query = new StoreCategoryQueryDTO { Search = "Bo", SortBy = StoreLimits.SortByOrder, PageSize = 25 };

            var result = await Service().GetStoreCategoriesAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Page, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
            Assert.Equal([nameof(FakeStoreCategoryRepository.GetListAsync)], _repository.Calls);
        }

        /// <summary>The read answers the category, or not found.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetStoreCategoryAsync_FoundAndNotFound()
        {
            var found = await Service().GetStoreCategoryAsync(5);

            Assert.Equal(ErrorCodes.Success, found.StatusCode);
            Assert.Same(_repository.Category, found.ResultData);
            Assert.Equal(5, _repository.ReceivedArgument);

            _repository.Category = null;
            var missing = await Service().GetStoreCategoryAsync(6);

            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, missing.StatusMessage);
            Assert.Null(missing.ResultData);
        }

        /// <summary>A non-positive identifier is not found without a database call.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(NonPositive))]
        public async Task GetStoreCategoryAsync_NonPositiveId_NotFoundWithoutACall(int id)
        {
            var result = await Service().GetStoreCategoryAsync(id);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Empty(_repository.Calls);
        }

        /// <summary>The options answer the categories in use.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetStoreCategoryOptionsAsync_AnswersTheCategories()
        {
            var result = await Service().GetStoreCategoryOptionsAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Options, result.ResultData);
        }

        /// <summary>An add answers Created with "Saved successfully." and the new identifier.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task AddStoreCategoryAsync_Done_ReturnsCreatedWithTheId()
        {
            _repository.Outcome = new StoreOutcomeResult { Result = 9 };
            var form = new StoreCategoryDTO { Name = "Books" };

            var result = await Service().AddStoreCategoryAsync(form);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(9, result.ResultData);
            Assert.Same(form, _repository.ReceivedArgument);
        }

        /// <summary>An add that the procedure refuses answers the mapped status and message and no identifier.</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The status code.</param>
        /// <param name="message">The message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Refusals))]
        public async Task AddStoreCategoryAsync_Refused_ReturnsTheMappedAnswer(StoreSaveStatus status, int code, string message)
        {
            _repository.Outcome = new StoreOutcomeResult { Result = (int)status };

            var result = await Service().AddStoreCategoryAsync(new StoreCategoryDTO { Name = "Books" });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        /// <summary>An update answers "Updated successfully.", or the mapped refusal.</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The status code.</param>
        /// <param name="message">The message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Refusals))]
        public async Task UpdateStoreCategoryAsync_Refused_ReturnsTheMappedAnswer(StoreSaveStatus status, int code, string message)
        {
            _repository.Outcome = new StoreOutcomeResult { Result = (int)status };

            var result = await Service().UpdateStoreCategoryAsync(new StoreCategoryUpdateDTO { Id = 5, Name = "Books" });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        /// <summary>A done update answers Success with "Updated successfully.".</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task UpdateStoreCategoryAsync_Done_ReturnsUpdatedSuccessfully()
        {
            var result = await Service().UpdateStoreCategoryAsync(new StoreCategoryUpdateDTO { Id = 5, Name = "Books" });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
        }

        /// <summary>A done update that switches In Use answers "Activated Successfully." or "Deactivated Successfully.".</summary>
        /// <param name="wasInUse">The current In Use value.</param>
        /// <param name="isInUse">The new In Use value.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(false, true, "Activated Successfully.")]
        [InlineData(true, false, "Deactivated Successfully.")]
        public async Task UpdateStoreCategoryAsync_StatusChanged_ReturnsActivatedOrDeactivated(bool wasInUse, bool isInUse, string message)
        {
            _repository.Category = new StoreCategoryResult { Id = 5, Name = "Books", IsInUse = wasInUse };

            var result = await Service().UpdateStoreCategoryAsync(new StoreCategoryUpdateDTO { Id = 5, Name = "Books", IsInUse = isInUse });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        /// <summary>A delete answers "Deleted successfully.", the category-holds-items refusal, or not found.</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The status code.</param>
        /// <param name="message">The message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Refusals))]
        public async Task DeleteStoreCategoryAsync_Refused_ReturnsTheMappedAnswer(StoreSaveStatus status, int code, string message)
        {
            _repository.Outcome = new StoreOutcomeResult { Result = (int)status };

            var result = await Service().DeleteStoreCategoryAsync(5);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        /// <summary>A done delete answers "Deleted successfully.".</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task DeleteStoreCategoryAsync_Done_ReturnsDeletedSuccessfully()
        {
            var result = await Service().DeleteStoreCategoryAsync(5);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
        }

        /// <summary>A non-positive identifier is not found without a database call.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(NonPositive))]
        public async Task DeleteStoreCategoryAsync_NonPositiveId_NotFoundWithoutACall(int id)
        {
            var result = await Service().DeleteStoreCategoryAsync(id);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Empty(_repository.Calls);
        }

        /// <summary>A procedure outcome that is not a known refusal answers InternalServerError with the save-failed message.</summary>
        [Fact]
        public void MapRefusal_UnknownOutcome_IsAServerError()
        {
            var (code, message) = StoreCategoryService.MapRefusal(StoreSaveStatus.Done);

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
                await service.GetStoreCategoriesAsync(new StoreCategoryQueryDTO()), await service.GetStoreCategoryAsync(5), await service.GetStoreCategoryOptionsAsync(),
                await service.AddStoreCategoryAsync(new StoreCategoryDTO { Name = "Books" }), await service.UpdateStoreCategoryAsync(new StoreCategoryUpdateDTO { Id = 5, Name = "Books" }),
                await service.DeleteStoreCategoryAsync(5)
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
                await service.GetStoreCategoriesAsync(new StoreCategoryQueryDTO()), await service.GetStoreCategoryAsync(5), await service.GetStoreCategoryOptionsAsync(),
                await service.AddStoreCategoryAsync(new StoreCategoryDTO { Name = "Books" }), await service.UpdateStoreCategoryAsync(new StoreCategoryUpdateDTO { Id = 5, Name = "Books" }),
                await service.DeleteStoreCategoryAsync(5)
            ];

            Assert.All(results, result => Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage));
            Assert.All(results, result => Assert.Null(result.ResultData));
            Assert.Equal(
                [
                    "Error while reading the Virtual Store categories of parish 12", "Error while reading the Virtual Store categories of parish 12", "Error while reading the Virtual Store categories of parish 12",
                    "Error while saving a Virtual Store category of parish 12 by user 7", "Error while saving a Virtual Store category of parish 12 by user 7", "Error while deleting Virtual Store category 5 by user 7"
                ],
                _logger.Entries.Select(entry => entry.Message));
        }

        /// <summary>A null input is refused before anything happens.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task NullInputs_Throw()
        {
            var service = Service();

            await Assert.ThrowsAsync<ArgumentNullException>(() => service.GetStoreCategoriesAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => service.AddStoreCategoryAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => service.UpdateStoreCategoryAsync(null!));
        }
    }
}
