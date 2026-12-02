namespace CatholicConnect.Parish.Application.Tests.Services.StoreSetting
{
    /// <summary>
    /// Tests for <see cref="StoreSettingService"/>: the read (found, a parish that is gone answers not found), the save with "Saved successfully." and every refused outcome
    /// (the parish is gone 404, prices without a currency 422); the unauthenticated refusal without a database call; and the logged exception paths.
    /// </summary>
    public class StoreSettingServiceTests
    {
        private readonly FakeStoreSettingRepository _repository = new();
        private readonly MessageLogger<StoreSettingService> _logger = new();

        /// <summary>Gets users that are not signed in (no user, or a non-positive one).</summary>
        public static TheoryData<int> NoUsers { get; } = [0, -1];

        /// <summary>Creates the service over the fake.</summary>
        /// <param name="user">The user, or null for the signed-in test user.</param>
        /// <returns>The service.</returns>
        private StoreSettingService Service(UserContextData? user = null)
        {
            return new StoreSettingService(_repository, user ?? TestUsers.SignedIn(), _logger);
        }

        /// <summary>The read answers the settings.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetStoreSettingAsync_Found_AnswersTheSettings()
        {
            var result = await Service().GetStoreSettingAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Setting, result.ResultData);
        }

        /// <summary>A parish that is gone is not found.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetStoreSettingAsync_ParishGone_NotFound()
        {
            _repository.Setting = null;

            var result = await Service().GetStoreSettingAsync();

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        /// <summary>The save passes the form on and answers "Saved successfully.".</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task SaveStoreSettingAsync_Done_ReturnsSavedSuccessfully()
        {
            var form = new StoreSettingDTO { StoreName = "Parish Store", IsEnabled = true };

            var result = await Service().SaveStoreSettingAsync(form);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Same(form, _repository.ReceivedArgument);
        }

        /// <summary>Every refused outcome answers its status and message.</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The status code.</param>
        /// <param name="message">The message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(StoreSaveStatus.NotFound, ErrorCodes.NotFound, "No record found.")]
        [InlineData(StoreSaveStatus.CategoryInvalid, ErrorCodes.UnprocessableEntity, "Currency Is Required To Show Prices.")]
        [InlineData(StoreSaveStatus.NameExists, ErrorCodes.InternalServerError, "Failed to save record.")]
        public async Task SaveStoreSettingAsync_Refused_ReturnsTheMappedAnswer(StoreSaveStatus status, int code, string message)
        {
            _repository.Outcome = new StoreOutcomeResult { Result = (int)status };

            var result = await Service().SaveStoreSettingAsync(new StoreSettingDTO { StoreName = "Parish Store" });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        /// <summary>The messages of the refusals are the catalog constants.</summary>
        [Fact]
        public void Messages_AreTheCatalogConstants()
        {
            Assert.Equal("No record found.", ErrorMessages.NoRecordFound);
            Assert.Equal("Currency Is Required To Show Prices.", ParishMessages.StoreCurrencyRequired);
            Assert.Equal("Failed to save record.", ErrorMessages.SaveFailed);
        }

        /// <summary>Both methods answer Unauthorized without a database call when no user is signed in.</summary>
        /// <param name="userId">The user.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(NoUsers))]
        public async Task EveryMethod_NoUser_ReturnsUnauthorizedWithoutACall(int userId)
        {
            var service = Service(new UserContextData { UserId = userId, ParishId = 12 });

            ResultArgs[] results = [await service.GetStoreSettingAsync(), await service.SaveStoreSettingAsync(new StoreSettingDTO { StoreName = "Parish Store" })];

            Assert.All(results, result => Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode));
            Assert.Empty(_repository.Calls);
        }

        /// <summary>An exception answers InternalServerError and logs the context's values.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task EveryMethod_RepositoryThrows_ReturnsInternalServerErrorAndLogs()
        {
            _repository.Throws = true;
            var service = Service();

            ResultArgs[] results = [await service.GetStoreSettingAsync(), await service.SaveStoreSettingAsync(new StoreSettingDTO { StoreName = "Parish Store" })];

            Assert.All(results, result => Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage));
            Assert.Equal(["Error while reading the Virtual Store settings of parish 12", "Error while saving the Virtual Store settings of parish 12 by user 7"], _logger.Entries.Select(entry => entry.Message));
        }

        /// <summary>A null form is refused before anything happens.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task SaveStoreSettingAsync_NullInput_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().SaveStoreSettingAsync(null!));
        }
    }
}
