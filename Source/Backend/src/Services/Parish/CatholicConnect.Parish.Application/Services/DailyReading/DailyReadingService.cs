namespace CatholicConnect.Parish.Application.Services.DailyReading
{
    /// <summary>
    /// Business-logic implementation of IDailyReadingService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the daily readings, maps the typed procedure outcomes to catalog messages and explicit status codes, and logs failures;
    ///   the parish and the user are the token's (the legacy controller was anonymous, read and deleted by bare id and checked the title across every parish).
    /// </summary>
    public class DailyReadingService(IDailyReadingRepository repository, UserContextData userContext, ILogger<DailyReadingService> logger): IDailyReadingService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the daily readings.
        /// </summary>
        /// <remarks>
        /// Purpose: The Daily Reading grid.
        /// Request Flow: DailyReadingController.GetDailyReadings() -> DailyReadingService.GetReadingsAsync() -> IDailyReadingRepository.GetListAsync().
        /// Validation Details: DailyReadingQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the query on as given.
        /// Repository Interaction: Calls IDailyReadingRepository.GetListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetReadingsAsync(DailyReadingQueryDTO query)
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
                    result.ResultData = await repository.GetListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetDailyReadingsFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one daily reading.
        /// </summary>
        /// <remarks>
        /// Purpose: The edit form.
        /// Request Flow: DailyReadingController.GetDailyReading() -> DailyReadingService.GetReadingAsync() -> IDailyReadingRepository.GetByIdAsync().
        /// Validation Details: A non-positive id is not found without a database call; the request must carry a user.
        /// Business Logic: A reading of another parish is not found.
        /// Repository Interaction: Calls IDailyReadingRepository.GetByIdAsync().
        /// Response Details: Success with the reading; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The reading identifier.</param>
        /// <returns>ResultArgs containing the reading.</returns>
        public async Task<ResultArgs> GetReadingAsync(int id)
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
                    var reading = id > 0 ? await repository.GetByIdAsync(id) : null;
                    result.ResultData = reading;
                    (result.StatusCode, result.StatusMessage) = reading is null ? (ErrorCodes.NotFound, ErrorMessages.NoRecordFound) : (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetDailyReadingsFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a daily reading.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: DailyReadingController.SaveDailyReading() -> DailyReadingService.AddReadingAsync() -> IDailyReadingRepository.AddAsync().
        /// Validation Details: DailyReadingDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome (MapRefusal); the title is unique in the parish (the legacy checked every parish).
        /// Repository Interaction: Calls IDailyReadingRepository.AddAsync().
        /// Response Details: Created with "Saved Successfully." and the new id; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        public async Task<ResultArgs> AddReadingAsync(DailyReadingDTO input)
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
                    var saved = await repository.AddAsync(input);
                    if (saved.Result > 0)
                    {
                        result.StatusCode = ErrorCodes.Created;
                        result.StatusMessage = ErrorMessages.SavedSuccessfully;
                        result.ResultData = saved.Result;
                    }
                    else
                    {
                        (result.StatusCode, result.StatusMessage) = MapRefusal((WorshipContentSaveStatus)saved.Result);
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveDailyReadingFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a daily reading.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: DailyReadingController.UpdateDailyReading() -> DailyReadingService.UpdateReadingAsync() -> IDailyReadingRepository.UpdateAsync().
        /// Validation Details: DailyReadingUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome (MapRefusal).
        /// Repository Interaction: Calls IDailyReadingRepository.UpdateAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateReadingAsync(DailyReadingUpdateDTO input)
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
                    var saved = await repository.UpdateAsync(input);
                    (result.StatusCode, result.StatusMessage) = (WorshipContentSaveStatus)saved.Result == WorshipContentSaveStatus.Done
                        ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)
                        : MapRefusal((WorshipContentSaveStatus)saved.Result);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveDailyReadingFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a daily reading.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid.
        /// Request Flow: DailyReadingController.DeleteDailyReading() -> DailyReadingService.DeleteReadingAsync() -> IDailyReadingRepository.DeleteAsync().
        /// Validation Details: A non-positive id is not found without a database call; the request must carry a user.
        /// Business Logic: Maps the procedure outcome (MapRefusal); only a reading of the parish is deleted.
        /// Repository Interaction: Calls IDailyReadingRepository.DeleteAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The reading identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteReadingAsync(int id)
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
                    var status = id > 0 ? (WorshipContentSaveStatus)(await repository.DeleteAsync(id)).Result : WorshipContentSaveStatus.NotFound;
                    (result.StatusCode, result.StatusMessage) = status == WorshipContentSaveStatus.Done ? (ErrorCodes.Success, ErrorMessages.DeleteSuccess) : MapRefusal(status);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.DeleteDailyReadingFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Maps a refused outcome of Parish.usp_DailyReading_Manage to its status code and catalog message.
        /// </summary>
        /// <param name="status">The procedure outcome.</param>
        /// <returns>The status code and message.</returns>
        public static (int StatusCode, string StatusMessage) MapRefusal(WorshipContentSaveStatus status)
        {
            return status switch
            {
                WorshipContentSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                WorshipContentSaveStatus.Exists => (ErrorCodes.Conflict, ParishMessages.DailyReadingTitleExists),
                WorshipContentSaveStatus.CategoryInvalid => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                WorshipContentSaveStatus.InUse => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                WorshipContentSaveStatus.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
            };
        }

        #endregion Helpers
    }
}
