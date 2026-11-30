namespace CatholicConnect.Parish.Application.Tests.Services.StoreOrderSetting
{
    /// <summary>
    /// Tests for <see cref="StoreOrderSettingService"/>: the read with the unauthenticated refusal without a database call and the logged exception path; the save with the exact
    /// messages, every refused outcome mapped to its status code and catalog message, and the logged exception path.
    /// </summary>
    public class StoreOrderSettingServiceTests
    {
        private readonly FakeStoreOrderSettingRepository _repository = new();
        private readonly MessageLogger<StoreOrderSettingService> _logger = new();

        /// <summary>Gets users that are not signed in (no user, or a non-positive one).</summary>
        public static TheoryData<int> NoUsers { get; } = [0, -1];

        /// <summary>Creates the service over the fakes.</summary>
        /// <param name="user">The user, or null for the signed-in test user.</param>
        /// <returns>The service.</returns>
        private StoreOrderSettingService Service(UserContextData? user = null)
        {
            return new StoreOrderSettingService(_repository, user ?? TestUsers.SignedIn(), _logger);
        }

        /// <summary>The read answers Success with "Data Retrieved Successfully." and the settings (ordering off by default).</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetOrderSettingsAsync_ReturnsTheSettings()
        {
            var result = await Service().GetOrderSettingsAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Settings, result.ResultData);
            Assert.False(_repository.Settings.OrderingEnabled);
        }

        /// <summary>A request without a user is refused with UnAuthorized and no database call.</summary>
        /// <param name="userId">The non-positive user.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(NoUsers))]
        public async Task Actions_NoUser_AreUnauthorizedWithoutACall(int userId)
        {
            var service = Service(new UserContextData { UserId = userId, ParishId = 12 });

            var read = await service.GetOrderSettingsAsync();
            var saved = await service.SaveOrderSettingsAsync(new StoreOrderSettingDTO());

            Assert.All([read, saved], result =>
            {
                Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
                Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            });
            Assert.Empty(_repository.Calls);
        }

        /// <summary>The save answers Success with "Updated Successfully." and passes the settings to the repository.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task SaveOrderSettingsAsync_Done_ReturnsUpdated()
        {
            var input = new StoreOrderSettingDTO { OrderingEnabled = true, ReservationHours = 72, MaxOpenOrdersPerMember = 3, MaxLinesPerOrder = 10, PickupInstructions = "Parish Office" };

            var result = await Service().SaveOrderSettingsAsync(input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal("Updated Successfully.", result.StatusMessage);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        /// <summary>A refused save is mapped to its status code and catalog message.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task SaveOrderSettingsAsync_Refusals_AreMapped()
        {
            _repository.Outcome = new StoreOutcomeResult { Result = (int)StoreSaveStatus.QuantityInvalid };
            var outOfRange = await Service().SaveOrderSettingsAsync(new StoreOrderSettingDTO());
            Assert.Equal(ErrorCodes.UnprocessableEntity, outOfRange.StatusCode);
            Assert.Equal(ParishMessages.StoreQuantityOutOfRange, outOfRange.StatusMessage);

            _repository.Outcome = new StoreOutcomeResult { Result = (int)StoreSaveStatus.NotFound };
            var gone = await Service().SaveOrderSettingsAsync(new StoreOrderSettingDTO());
            Assert.Equal(ErrorCodes.NotFound, gone.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, gone.StatusMessage);
        }

        /// <summary>A failing read or save answers 500 with the standard text and logs the failure with the parish (and the user for the save).</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Actions_RepositoryThrows_Answer500AndLog()
        {
            _repository.Throws = true;

            var read = await Service().GetOrderSettingsAsync();
            var saved = await Service().SaveOrderSettingsAsync(new StoreOrderSettingDTO());

            Assert.All([read, saved], result =>
            {
                Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
                Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            });
            Assert.Equal(
                ["Error while reading the Virtual Store order settings of parish 12", "Error while saving the Virtual Store order settings of parish 12 by user 7"],
                _logger.Entries.Select(entry => entry.Message));
        }
    }
}
