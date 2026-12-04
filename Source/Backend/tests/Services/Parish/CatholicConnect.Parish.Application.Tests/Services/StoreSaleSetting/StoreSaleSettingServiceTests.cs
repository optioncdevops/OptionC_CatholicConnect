namespace CatholicConnect.Parish.Application.Tests.Services.StoreSaleSetting
{
    /// <summary>
    /// Tests for <see cref="StoreSaleSettingService"/>: the read answers the settings, the save answers "Updated successfully." and maps every refused outcome, a request without a
    /// user is refused without a database call, and a failing call answers 500 and is logged without the exception text.
    /// </summary>
    public class StoreSaleSettingServiceTests
    {
        private readonly FakeStoreSaleSettingRepository _repository = new();
        private readonly MessageLogger<StoreSaleSettingService> _logger = new();

        /// <summary>Creates the service over the fakes.</summary>
        /// <param name="user">The user, or null for the signed-in test user.</param>
        /// <returns>The service.</returns>
        private StoreSaleSettingService Service(UserContextData? user = null)
        {
            return new StoreSaleSettingService(_repository, user ?? TestUsers.SignedIn(), _logger);
        }

        /// <summary>The read answers Success with "Data retrieved successfully." and the settings.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetSalesSettingsAsync_ReturnsTheSettings()
        {
            var result = await Service().GetSalesSettingsAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Settings, result.ResultData);
        }

        /// <summary>The save passes the form on and answers Success with "Updated successfully.".</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task SaveSalesSettingsAsync_Done_ReturnsUpdated()
        {
            var form = new StoreSalesSettingDTO { TaxRate = 8.25m, ReceiptPrefix = "R" };

            var result = await Service().SaveSalesSettingsAsync(form);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal("Updated successfully.", result.StatusMessage);
            Assert.Same(form, _repository.ReceivedArgument);
        }

        /// <summary>A parish that is gone answers 404 and a value out of range answers 422.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task SaveSalesSettingsAsync_Refusals_AreMapped()
        {
            _repository.Outcome = new StoreOutcomeResult { Result = (int)StoreSaveStatus.NotFound };
            var gone = await Service().SaveSalesSettingsAsync(new StoreSalesSettingDTO());
            Assert.Equal(ErrorCodes.NotFound, gone.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, gone.StatusMessage);

            _repository.Outcome = new StoreOutcomeResult { Result = (int)StoreSaveStatus.QuantityInvalid };
            var range = await Service().SaveSalesSettingsAsync(new StoreSalesSettingDTO());
            Assert.Equal(ErrorCodes.UnprocessableEntity, range.StatusCode);
            Assert.Equal(ParishMessages.StoreQuantityOutOfRange, range.StatusMessage);
        }

        /// <summary>A request without a user is refused with UnAuthorized and no database call.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Actions_NoUser_AreUnauthorizedWithoutACall()
        {
            var service = Service(new UserContextData { UserId = 0, ParishId = 12 });

            var read = await service.GetSalesSettingsAsync();
            var save = await service.SaveSalesSettingsAsync(new StoreSalesSettingDTO());

            Assert.All([read, save], result =>
            {
                Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
                Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            });
            Assert.Empty(_repository.Calls);
        }

        /// <summary>A failing read or save answers 500 with the standard text and logs the failure with the parish.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Actions_RepositoryThrows_Answer500AndLog()
        {
            _repository.Throws = true;

            var read = await Service().GetSalesSettingsAsync();
            var save = await Service().SaveSalesSettingsAsync(new StoreSalesSettingDTO());

            Assert.All([read, save], result =>
            {
                Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
                Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            });
            Assert.Equal(["Error while reading the Virtual Store sales settings of parish 12", "Error while saving the Virtual Store sales settings of parish 12 by user 7"], _logger.Entries.Select(entry => entry.Message));
        }
    }
}
