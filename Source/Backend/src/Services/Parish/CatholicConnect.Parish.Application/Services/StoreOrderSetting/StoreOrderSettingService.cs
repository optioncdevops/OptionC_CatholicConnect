namespace CatholicConnect.Parish.Application.Services.StoreOrderSetting
{
    /// <summary>
    /// Business-logic implementation of IStoreOrderSettingService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the order settings of the Virtual Store (feature 118): reads the settings of the parish, saves them through the order procedure, maps the
    ///   typed procedure outcomes to catalog messages and explicit status codes and logs failures; the parish and the user are the token's.
    /// </summary>
    public class StoreOrderSettingService(IStoreOrderSettingRepository repository, UserContextData userContext, ILogger<StoreOrderSettingService> logger): IStoreOrderSettingService
    {
        #region GET Methods

        /// <summary>
        /// Returns the order settings of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Order Settings page.
        /// Request Flow: StoreOrderSettingController.GetOrderSettings() -> StoreOrderSettingService.GetOrderSettingsAsync() -> IStoreOrderSettingRepository.GetAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A parish that never saved the settings gets the defaults (ordering off).
        /// Repository Interaction: Calls IStoreOrderSettingRepository.GetAsync().
        /// Response Details: Success with the settings; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the settings.</returns>
        public async Task<ResultArgs> GetOrderSettingsAsync()
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetStoreOrderSettingFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves the order settings of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Order Settings page.
        /// Request Flow: StoreOrderSettingController.SaveOrderSettings() -> StoreOrderSettingService.SaveOrderSettingsAsync() -> IStoreOrderSettingRepository.SaveAsync().
        /// Validation Details: StoreOrderSettingDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The procedure creates the row of the parish or updates it; turning ordering off never touches the orders already placed.
        /// Repository Interaction: Calls IStoreOrderSettingRepository.SaveAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; NotFound; UnprocessableEntity (a value out of range); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The settings.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SaveOrderSettingsAsync(StoreOrderSettingDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var outcome = await repository.SaveAsync(input);
                    (result.StatusCode, result.StatusMessage) = outcome.Result > 0 ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully) : StoreOrderService.MapRefusal(outcome.Result);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveStoreOrderSettingFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods
    }
}
