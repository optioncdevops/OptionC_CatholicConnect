namespace CatholicConnect.Event.Application.Services.SupportData
{
    /// <summary>
    /// Business-logic implementation of ISupportDataService for the Event microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the support data pages, maps the typed procedure outcomes to catalog messages and explicit status codes,
    ///   and logs failures; the parish and the creator and updater are the signed-in user's (in the repository), never a value of the request.
    /// </summary>
    public class SupportDataService(ISupportDataRepository repository, UserContextData userContext, ILogger<SupportDataService> logger): ISupportDataService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of a support data list.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the grid of the selected list (server-side paging, search and sort).
        /// Request Flow: SupportDataController.GetSupportData() -> SupportDataService.GetSupportDataListAsync() -> ISupportDataRepository.GetSupportDataListAsync().
        /// Validation Details: SupportDataQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the node, paging, search and sort on as given (the validator owns the limits).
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
                AppLogger.LogError(logger, ex, EventLogMessages.GetSupportDataFailed, query.NodeId, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one row of a support data list.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form.
        /// Request Flow: SupportDataController.GetSupportDataById() -> SupportDataService.GetSupportDataByIdAsync() -> ISupportDataRepository.GetSupportDataByIdAsync().
        /// Validation Details: SupportDataKeyDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: A row of another parish or of another node answers NotFound with "No Record Found.".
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
                AppLogger.LogError(logger, ex, EventLogMessages.GetSupportDataByIdFailed, key.Id, key.NodeId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the global country list.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Countries grid (read only).
        /// Request Flow: SupportDataController.GetCountries() -> SupportDataService.GetCountryListAsync() -> ISupportDataRepository.GetCountryListAsync().
        /// Validation Details: CountryQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes paging, search and sort on as given.
        /// Repository Interaction: Calls ISupportDataRepository.GetCountryListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetCountryListAsync(CountryQueryDTO query)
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
                    result.ResultData = await repository.GetCountryListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.GetCountriesFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the global state list, optionally of one country.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the States grid (read only).
        /// Request Flow: SupportDataController.GetStates() -> SupportDataService.GetStateListAsync() -> ISupportDataRepository.GetStateListAsync().
        /// Validation Details: StateQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the country filter, paging, search and sort on as given.
        /// Repository Interaction: Calls ISupportDataRepository.GetStateListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The country filter, paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetStateListAsync(StateQueryDTO query)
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
                    result.ResultData = await repository.GetStateListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.GetStatesFailed, query.CountryId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a row to a support data list.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: SupportDataController.SaveSupportData() -> SupportDataService.AddSupportDataAsync() -> ISupportDataRepository.AddSupportDataAsync().
        /// Validation Details: SupportDataDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome: Created with the new id and "Saved Successfully.", Conflict for a duplicate name.
        /// Repository Interaction: Calls ISupportDataRepository.AddSupportDataAsync().
        /// Response Details: Created; UnAuthorized; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The node and the name.</param>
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
                        SupportDataSaveStatus.NameExists => (ErrorCodes.Conflict, EventMessages.SupportDataNameExists),
                        SupportDataSaveStatus.InUse or SupportDataSaveStatus.NotFound or SupportDataSaveStatus.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        SupportDataSaveStatus.SystemRow => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
,
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    result.ResultData = saved.Result > 0 ? saved.Result : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.SaveSupportDataFailed, input.NodeId, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Renames a row of a support data list.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: SupportDataController.UpdateSupportData() -> SupportDataService.UpdateSupportDataAsync() -> ISupportDataRepository.UpdateSupportDataAsync().
        /// Validation Details: SupportDataDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome: Success with "Updated Successfully.", NotFound for a row of another parish or node, Conflict for a duplicate name.
        /// Repository Interaction: Calls ISupportDataRepository.UpdateSupportDataAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The identifier of the row to rename.</param>
        /// <param name="input">The node and the new name.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateSupportDataAsync(int id, SupportDataDTO input)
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
                    var saved = await repository.UpdateSupportDataAsync(id, input);
                    (result.StatusCode, result.StatusMessage) = (SupportDataSaveStatus)saved.Result switch
                    {
                        SupportDataSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        SupportDataSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        SupportDataSaveStatus.NameExists => (ErrorCodes.Conflict, EventMessages.SupportDataNameExists),
                        SupportDataSaveStatus.InUse => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        SupportDataSaveStatus.SystemRow => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
,
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.UpdateSupportDataFailed, id, input.NodeId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a row of a support data list.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid.
        /// Request Flow: SupportDataController.DeleteSupportData() -> SupportDataService.DeleteSupportDataAsync() -> ISupportDataRepository.DeleteSupportDataAsync().
        /// Validation Details: SupportDataKeyDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Answers the truth: Success with "Deleted Successfully.", NotFound, Conflict for a row that other records refer to (decision P1-6).
        /// Repository Interaction: Calls ISupportDataRepository.DeleteSupportDataAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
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
                        SupportDataSaveStatus.InUse => (ErrorCodes.Conflict, EventMessages.SupportDataInUse),
                        SupportDataSaveStatus.SystemRow => (ErrorCodes.Conflict, EventMessages.SupportDataSystemRow),
                        SupportDataSaveStatus.NameExists => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.DeleteSupportDataFailed, key.Id, key.NodeId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
