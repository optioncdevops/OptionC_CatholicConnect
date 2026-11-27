namespace CatholicConnect.ParishAcutis.Application.Services.LiturgyReading
{
    /// <summary>
    /// Business-logic implementation of ILiturgyReadingService for the ParishAcutis microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the Liturgy Calendar screens, maps the typed procedure outcomes to catalog messages and explicit status codes, and logs failures;
    ///   the creator and updater are the signed-in user (in the repository), never a value of the request.
    /// </summary>
    public class LiturgyReadingService(ILiturgyReadingRepository repository, UserContextData userContext, ILogger<LiturgyReadingService> logger): ILiturgyReadingService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the readings for the grid.
        /// </summary>
        /// <remarks>
        /// Purpose: The reading grid (server-side paging, search, sort and date range).
        /// Request Flow: LiturgyReadingController.GetReadings() -> LiturgyReadingService.GetReadingListAsync() -> ILiturgyReadingRepository.GetReadingListAsync().
        /// Validation Details: LiturgyReadingQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes paging, search, sort and the date range on as given (the validator owns the limits); the first reading and the gospel arrive cut for the grid.
        /// Repository Interaction: Calls ILiturgyReadingRepository.GetReadingListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">Paging, search, sort and date range values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetReadingListAsync(LiturgyReadingQueryDTO query)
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
                    result.ResultData = await repository.GetReadingListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.GetReadingsFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the readings of the visible window of the calendar.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the calendar view for the visible dates.
        /// Request Flow: LiturgyReadingController.GetCalendar() -> LiturgyReadingService.GetCalendarAsync() -> ILiturgyReadingRepository.GetCalendarAsync().
        /// Validation Details: LiturgyCalendarQueryDTOValidator ran before the action (both dates, in order, at most 62 days); the request must carry a user.
        /// Business Logic: A bounded list returned whole: the identifier, the date and the title only.
        /// Repository Interaction: Calls ILiturgyReadingRepository.GetCalendarAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the events (an empty list for a window with no reading); UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The window of dates.</param>
        /// <returns>ResultArgs containing the events.</returns>
        public async Task<ResultArgs> GetCalendarAsync(LiturgyCalendarQueryDTO query)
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
                    result.ResultData = await repository.GetCalendarAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.GetCalendarFailed, query.From, query.To, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one reading with its nine content columns.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the reading popup and the edit form.
        /// Request Flow: LiturgyReadingController.GetReading() -> LiturgyReadingService.GetReadingByIdAsync() -> ILiturgyReadingRepository.GetReadingByIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A deleted or unknown reading answers NotFound with "No Record Found.".
        /// Repository Interaction: Calls ILiturgyReadingRepository.GetReadingByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The reading identifier.</param>
        /// <returns>ResultArgs containing the reading.</returns>
        public async Task<ResultArgs> GetReadingByIdAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (id <= 0)
                {
                    result.StatusCode = ErrorCodes.BadRequest;
                    result.StatusMessage = ErrorMessages.BadRequest;
                }
                else
                {
                    var reading = await repository.GetReadingByIdAsync(id);
                    result.StatusCode = reading is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = reading is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = reading;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.GetReadingFailed, id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a reading.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: LiturgyReadingController.SaveReading() -> LiturgyReadingService.AddReadingAsync() -> ILiturgyReadingRepository.AddReadingAsync().
        /// Validation Details: LiturgyReadingDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome: Created with the new id and "Saved Successfully.", Conflict when a reading already exists for the date.
        /// Repository Interaction: Calls ILiturgyReadingRepository.AddReadingAsync().
        /// Response Details: Created; UnAuthorized; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The values of the new reading.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> AddReadingAsync(LiturgyReadingDTO input)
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
                    var saved = await repository.AddReadingAsync(input);
                    (result.StatusCode, result.StatusMessage) = saved.Result > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : (LiturgyReadingSaveStatus)saved.Result switch
                    {
                        LiturgyReadingSaveStatus.DateExists => (ErrorCodes.Conflict, ParishAcutisMessages.ReadingDateExists),
                        LiturgyReadingSaveStatus.NotFound or LiturgyReadingSaveStatus.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    result.ResultData = saved.Result > 0 ? saved.Result : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.SaveReadingFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a reading.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: LiturgyReadingController.UpdateReading() -> LiturgyReadingService.UpdateReadingAsync() -> ILiturgyReadingRepository.UpdateReadingAsync().
        /// Validation Details: LiturgyReadingUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome: Success with "Updated Successfully.", NotFound, Conflict when another reading already has the date.
        /// Repository Interaction: Calls ILiturgyReadingRepository.UpdateReadingAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateReadingAsync(LiturgyReadingUpdateDTO input)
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
                    var saved = await repository.UpdateReadingAsync(input);
                    (result.StatusCode, result.StatusMessage) = (LiturgyReadingSaveStatus)saved.Result switch
                    {
                        LiturgyReadingSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        LiturgyReadingSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        LiturgyReadingSaveStatus.DateExists => (ErrorCodes.Conflict, ParishAcutisMessages.ReadingDateExists),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.UpdateReadingFailed, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft delete) a reading.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid and the popup.
        /// Request Flow: LiturgyReadingController.DeleteReading() -> LiturgyReadingService.DeleteReadingAsync() -> ILiturgyReadingRepository.DeleteReadingAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Answers the truth: Success with "Deleted Successfully." when deleted, NotFound when there is no such reading or it is already deleted.
        /// Repository Interaction: Calls ILiturgyReadingRepository.DeleteReadingAsync().
        /// Response Details: Success; UnAuthorized; NotFound; InternalServerError (logged).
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
                else if (id <= 0)
                {
                    result.StatusCode = ErrorCodes.BadRequest;
                    result.StatusMessage = ErrorMessages.BadRequest;
                }
                else
                {
                    var deleted = await repository.DeleteReadingAsync(id);
                    (result.StatusCode, result.StatusMessage) = (LiturgyReadingSaveStatus)deleted.Result switch
                    {
                        LiturgyReadingSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.DeleteSuccess),
                        LiturgyReadingSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        LiturgyReadingSaveStatus.DateExists => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.DeleteReadingFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
