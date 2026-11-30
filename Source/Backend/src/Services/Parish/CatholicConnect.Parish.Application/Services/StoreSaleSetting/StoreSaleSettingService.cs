namespace CatholicConnect.Parish.Application.Services.StoreSaleSetting
{
    /// <summary>
    /// Business-logic implementation of IStoreSaleSettingService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the sales settings of the Virtual Store (feature 118): reads the settings of the signed-in parish and saves them through the sales
    ///   procedure, maps the typed procedure outcome to catalog messages and explicit status codes and logs failures; the parish and the user are the token's.
    /// </summary>
    public class StoreSaleSettingService(IStoreSaleSettingRepository repository, UserContextData userContext, ILogger<StoreSaleSettingService> logger): IStoreSaleSettingService
    {
        #region GET Methods

        /// <summary>
        /// Returns the sales settings of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Sales Settings page.
        /// Request Flow: StoreSaleSettingController.GetSalesSettings() -> StoreSaleSettingService.GetSalesSettingsAsync() -> IStoreSaleSettingRepository.GetAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: None; the defaults are answered when the parish has no row yet.
        /// Repository Interaction: Calls IStoreSaleSettingRepository.GetAsync().
        /// Response Details: Success with the settings; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the settings.</returns>
        public async Task<ResultArgs> GetSalesSettingsAsync()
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
                AppLogger.LogError(logger, ex, ParishLogMessages.GetStoreSalesSettingFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves the sales settings of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Sales Settings page.
        /// Request Flow: StoreSaleSettingController.SaveSalesSettings() -> StoreSaleSettingService.SaveSalesSettingsAsync() -> IStoreSaleSettingRepository.SaveAsync().
        /// Validation Details: StoreSalesSettingDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome to a status code and a catalog message (StoreSaleService.MapRefusal).
        /// Repository Interaction: Calls IStoreSaleSettingRepository.SaveAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; NotFound; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The settings.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SaveSalesSettingsAsync(StoreSalesSettingDTO input)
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
                    (result.StatusCode, result.StatusMessage) = outcome.Result > 0 ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully) : StoreSaleService.MapRefusal(outcome.Result);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveStoreSalesSettingFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods
    }
}
