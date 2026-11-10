namespace CatholicConnect.ParishAcutis.Application.Services.SupportData
{
    /// <summary>
    /// Business-logic implementation of ISupportDataService for the ParishAcutis microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the Data Acquisition screen, maps the typed procedure outcomes to catalog messages and explicit status codes,
    ///   and logs failures; the creator and updater are the signed-in user (in the repository), never a value of the request.
    /// </summary>
    public class SupportDataService(ISupportDataRepository repository, UserContextData userContext, ILogger<SupportDataService> logger): ISupportDataService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of a Data Acquisition list.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the grid of the selected node (server-side paging, search and sort).
        /// Request Flow: SupportDataController.GetSupportData() -> SupportDataService.GetSupportDataListAsync() -> ISupportDataRepository.GetSupportDataListAsync().
        /// Validation Details: SupportDataQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the node, paging, search, sort and country filter on as given (the validator owns the limits).
        /// Repository Interaction: Calls ISupportDataRepository.GetSupportDataListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The node, paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetSupportDataListAsync(SupportDataQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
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
                    result.ResultData = await repository.GetSupportDataListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.GetSupportDataFailed, query.SupportDataId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one row of a Data Acquisition list.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit modal.
        /// Request Flow: SupportDataController.GetSupportDataById() -> SupportDataService.GetSupportDataByIdAsync() -> ISupportDataRepository.GetSupportDataByIdAsync().
        /// Validation Details: SupportDataKeyDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: A deleted role, or a role the node does not show, answers NotFound with "No Record Found.".
        /// Repository Interaction: Calls ISupportDataRepository.GetSupportDataByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="key">The node and the row identifier.</param>
        /// <returns>ResultArgs containing the row.</returns>
        public async Task<ResultArgs> GetSupportDataByIdAsync(SupportDataKeyDTO key)
        {
            ArgumentNullException.ThrowIfNull(key);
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
                    var row = await repository.GetSupportDataByIdAsync(key);
                    result.StatusCode = row is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = row is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = row;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.GetSupportDataByIdFailed, key.Id, key.SupportDataId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the countries of the State modal select.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Country select of the State modal and the country filter of the State list.
        /// Request Flow: SupportDataController.GetCountryOptions() -> SupportDataService.GetCountryOptionListAsync() -> ISupportDataRepository.GetCountryOptionListAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A bounded reference list returned whole.
        /// Repository Interaction: Calls ISupportDataRepository.GetCountryOptionListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the countries; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the countries.</returns>
        public async Task<ResultArgs> GetCountryOptionListAsync()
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
                    result.ResultData = await repository.GetCountryOptionListAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.GetCountryOptionsFailed);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a row to a Data Acquisition list.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add modal.
        /// Request Flow: SupportDataController.SaveSupportData() -> SupportDataService.AddSupportDataAsync() -> ISupportDataRepository.AddSupportDataAsync().
        /// Validation Details: SupportDataDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome: Created with the new id and "Saved Successfully.", Conflict with the "{node} Already Exists." text for a
        /// duplicate name, UnprocessableEntity for a country that is not valid.
        /// Repository Interaction: Calls ISupportDataRepository.AddSupportDataAsync().
        /// Response Details: Created; UnAuthorized; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The node, the name and, for a state, the country.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> AddSupportDataAsync(SupportDataDTO input)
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
                    var saved = await repository.AddSupportDataAsync(input);
                    (result.StatusCode, result.StatusMessage) = saved.Result > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : (SupportDataSaveStatus)saved.Result switch
                    {
                        SupportDataSaveStatus.NameExists => (ErrorCodes.Conflict, (SupportDataNode)input.SupportDataId switch
                        {
                            SupportDataNode.DioceseRole => ParishAcutisMessages.DioceseRoleExists,
                            SupportDataNode.ParishRole => ParishAcutisMessages.ParishRoleExists,
                            SupportDataNode.Country => ParishAcutisMessages.CountryExists,
                            SupportDataNode.State => ParishAcutisMessages.StateExists,
                            _ => ErrorMessages.SaveFailed
                        }),
                        SupportDataSaveStatus.InvalidCountry => (ErrorCodes.UnprocessableEntity, ParishAcutisMessages.CountryInvalid),
                        SupportDataSaveStatus.SystemRole or SupportDataSaveStatus.OtherRoleType or SupportDataSaveStatus.InUse or SupportDataSaveStatus.CountryLocked or SupportDataSaveStatus.NotFound or SupportDataSaveStatus.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    result.ResultData = saved.Result > 0 ? saved.Result : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.SaveSupportDataFailed, input.SupportDataId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Renames a row of a Data Acquisition list.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit modal.
        /// Request Flow: SupportDataController.UpdateSupportData() -> SupportDataService.UpdateSupportDataAsync() -> ISupportDataRepository.UpdateSupportDataAsync().
        /// Validation Details: SupportDataUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome: Success with "Updated Successfully.", NotFound, Forbidden for a system role, UnprocessableEntity for a role of
        /// another type or a country that is not valid, Conflict for a duplicate name or for a state in use that would move to another country.
        /// Repository Interaction: Calls ISupportDataRepository.UpdateSupportDataAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Forbidden; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The node, the identifier, the new name and, for a state, the country.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateSupportDataAsync(SupportDataUpdateDTO input)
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
                    var saved = await repository.UpdateSupportDataAsync(input);
                    (result.StatusCode, result.StatusMessage) = (SupportDataSaveStatus)saved.Result switch
                    {
                        SupportDataSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        SupportDataSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        SupportDataSaveStatus.NameExists => (ErrorCodes.Conflict, (SupportDataNode)input.SupportDataId switch
                        {
                            SupportDataNode.DioceseRole => ParishAcutisMessages.DioceseRoleExists,
                            SupportDataNode.ParishRole => ParishAcutisMessages.ParishRoleExists,
                            SupportDataNode.Country => ParishAcutisMessages.CountryExists,
                            SupportDataNode.State => ParishAcutisMessages.StateExists,
                            _ => ErrorMessages.SaveFailed
                        }),
                        SupportDataSaveStatus.SystemRole => (ErrorCodes.Forbidden, ParishAcutisMessages.SystemRoleReadOnly),
                        SupportDataSaveStatus.OtherRoleType => (ErrorCodes.UnprocessableEntity, ParishAcutisMessages.RoleOtherType),
                        SupportDataSaveStatus.InvalidCountry => (ErrorCodes.UnprocessableEntity, ParishAcutisMessages.CountryInvalid),
                        SupportDataSaveStatus.CountryLocked => (ErrorCodes.Conflict, ParishAcutisMessages.StateCountryLocked),
                        SupportDataSaveStatus.InUse => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.UpdateSupportDataFailed, input.Id, input.SupportDataId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a row of a Data Acquisition list.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid.
        /// Request Flow: SupportDataController.DeleteSupportData() -> SupportDataService.DeleteSupportDataAsync() -> ISupportDataRepository.DeleteSupportDataAsync().
        /// Validation Details: SupportDataKeyDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Answers the truth: Success with "Deleted Successfully.", NotFound, Forbidden for a system role, UnprocessableEntity for a role of another
        /// type, Conflict with the "{node} Is In Use" text for a row that other records refer to.
        /// Repository Interaction: Calls ISupportDataRepository.DeleteSupportDataAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Forbidden; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="key">The node and the row identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteSupportDataAsync(SupportDataKeyDTO key)
        {
            ArgumentNullException.ThrowIfNull(key);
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
                    var deleted = await repository.DeleteSupportDataAsync(key);
                    (result.StatusCode, result.StatusMessage) = (SupportDataSaveStatus)deleted.Result switch
                    {
                        SupportDataSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.DeleteSuccess),
                        SupportDataSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        SupportDataSaveStatus.SystemRole => (ErrorCodes.Forbidden, ParishAcutisMessages.SystemRoleReadOnly),
                        SupportDataSaveStatus.OtherRoleType => (ErrorCodes.UnprocessableEntity, ParishAcutisMessages.RoleOtherType),
                        SupportDataSaveStatus.InUse => (ErrorCodes.Conflict, (SupportDataNode)key.SupportDataId switch
                        {
                            SupportDataNode.DioceseRole or SupportDataNode.ParishRole => ParishAcutisMessages.RoleInUse,
                            SupportDataNode.Country => ParishAcutisMessages.CountryInUse,
                            SupportDataNode.State => ParishAcutisMessages.StateInUse,
                            _ => ErrorMessages.DeleteFailed
                        }),
                        SupportDataSaveStatus.NameExists or SupportDataSaveStatus.InvalidCountry or SupportDataSaveStatus.CountryLocked => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.DeleteSupportDataFailed, key.Id, key.SupportDataId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
