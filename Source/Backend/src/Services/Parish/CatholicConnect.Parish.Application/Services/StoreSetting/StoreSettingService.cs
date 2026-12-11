namespace CatholicConnect.Parish.Application.Services.StoreSetting
{
    /// <summary>
    /// Business-logic implementation of IStoreSettingService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the Virtual Store settings (the Admin of the parish by default, the feature Store Settings), maps the typed procedure outcomes to
    ///   catalog messages and explicit status codes, and logs failures; the parish and the user are the token's.
    /// </summary>
    public class StoreSettingService(IStoreSettingRepository repository, UserContextData userContext, ILogger<StoreSettingService> logger): IStoreSettingService
    {
        #region GET Methods

        /// <summary>
        /// Returns the store settings of the parish with the seven opening hours.
        /// </summary>
        /// <remarks>
        /// Purpose: The Store Settings tab.
        /// Request Flow: StoreSettingController.GetStoreSetting() -> StoreSettingService.GetStoreSettingAsync() -> IStoreSettingRepository.GetAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A parish that never saved the settings gets the defaults.
        /// Repository Interaction: Calls IStoreSettingRepository.GetAsync().
        /// Response Details: Success with the settings; UnAuthorized; NotFound (the parish is gone); InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the settings.</returns>
        public async Task<ResultArgs> GetStoreSettingAsync()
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
                    var setting = await repository.GetAsync();
                    result.ResultData = setting;
                    (result.StatusCode, result.StatusMessage) = setting is null ? (ErrorCodes.NotFound, ErrorMessages.NoRecordFound) : (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetStoreSettingFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves the store settings and the opening hours of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Store Settings tab.
        /// Request Flow: StoreSettingController.SaveStoreSetting() -> StoreSettingService.SaveStoreSettingAsync() -> IStoreSettingRepository.SaveAsync().
        /// Validation Details: StoreSettingDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Turning the store off never deletes items; prices need a currency; maps the procedure outcome.
        /// Repository Interaction: Calls IStoreSettingRepository.SaveAsync().
        /// Response Details: Success with "Saved Successfully."; UnAuthorized; NotFound (the parish is gone); UnprocessableEntity (prices without a currency); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The settings and the hours.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SaveStoreSettingAsync(StoreSettingDTO input)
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
                    var status = (StoreSaveStatus)(await repository.SaveAsync(input)).Result;
                    (result.StatusCode, result.StatusMessage) = status switch
                    {
                        StoreSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.SavedSuccessfully),
                        StoreSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        StoreSaveStatus.CategoryInvalid => (ErrorCodes.UnprocessableEntity, ParishMessages.StoreCurrencyRequired),
                        StoreSaveStatus.SystemUnit or StoreSaveStatus.NameExists or StoreSaveStatus.CodeExists or StoreSaveStatus.StatusInvalid or StoreSaveStatus.QuantityInvalid or StoreSaveStatus.NotDeletable
                            or StoreSaveStatus.Changed or StoreSaveStatus.UnitInvalid or StoreSaveStatus.ImagesTooMany or StoreSaveStatus.DateInvalid or StoreSaveStatus.NotReversible
                            or StoreSaveStatus.ReasonCodeInvalid or StoreSaveStatus.InsufficientStock or StoreSaveStatus.ReasonRequired => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveStoreSettingFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods
    }
}
