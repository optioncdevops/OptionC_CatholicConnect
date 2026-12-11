namespace CatholicConnect.Parish.Application.Services.ParishCalendar
{
    /// <summary>
    /// Business-logic implementation of IParishCalendarService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the Parish Calendar, maps the typed procedure outcomes to catalog messages and explicit status codes, and logs
    ///   failures; the parish and the user are the token's.
    /// </summary>
    public class ParishCalendarService(IParishCalendarRepository repository, UserContextData userContext, ILogger<ParishCalendarService> logger): IParishCalendarService
    {
        #region GET Methods

        /// <summary>
        /// Returns every entry of the parish in a date range.
        /// </summary>
        /// <remarks>
        /// Purpose: The month and list views of the Parish Calendar.
        /// Request Flow: ParishCalendarController.GetParishCalendar() -> ParishCalendarService.GetCalendarAsync() -> IParishCalendarRepository.GetCalendarAsync().
        /// Validation Details: ParishCalendarQueryDTOValidator ran before the action (at most 62 days); the request must carry a user.
        /// Business Logic: Read only; the procedure gathers the entries of every source.
        /// Repository Interaction: Calls IParishCalendarRepository.GetCalendarAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the entries; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The first and the last day.</param>
        /// <returns>ResultArgs containing the entries.</returns>
        public async Task<ResultArgs> GetCalendarAsync(ParishCalendarQueryDTO query)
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
                AppLogger.LogError(logger, ex, ParishLogMessages.GetParishCalendarFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the active categories of the calendar.
        /// </summary>
        /// <remarks>
        /// Purpose: The category filters, the colour coding and the Category select of the item form.
        /// Request Flow: ParishCalendarController.GetParishCalendarOptions() -> ParishCalendarService.GetCategoriesAsync() -> IParishCalendarRepository.GetCategoriesAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Parish Events is inactive and not returned.
        /// Repository Interaction: Calls IParishCalendarRepository.GetCategoriesAsync().
        /// Response Details: Success with the categories; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the categories.</returns>
        public async Task<ResultArgs> GetCategoriesAsync()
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
                    result.ResultData = await repository.GetCategoriesAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetParishCalendarFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one calendar item.
        /// </summary>
        /// <remarks>
        /// Purpose: The details dialog and the edit form.
        /// Request Flow: ParishCalendarController.GetCalendarItem() -> ParishCalendarService.GetCalendarItemAsync() -> IParishCalendarRepository.GetByIdAsync().
        /// Validation Details: A non-positive id is not found without a database call; the request must carry a user.
        /// Business Logic: An item of another parish or a deleted one is not found.
        /// Repository Interaction: Calls IParishCalendarRepository.GetByIdAsync().
        /// Response Details: Success with the item; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The item identifier.</param>
        /// <returns>ResultArgs containing the item.</returns>
        public async Task<ResultArgs> GetCalendarItemAsync(int id)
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
                    var item = id > 0 ? await repository.GetByIdAsync(id) : null;
                    result.ResultData = item;
                    (result.StatusCode, result.StatusMessage) = item is null ? (ErrorCodes.NotFound, ErrorMessages.NoRecordFound) : (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetParishCalendarFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a calendar item.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Add Item form.
        /// Request Flow: ParishCalendarController.SaveCalendarItem() -> ParishCalendarService.AddCalendarItemAsync() -> IParishCalendarRepository.AddAsync().
        /// Validation Details: CalendarItemDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome: the parish gone is not found, an inactive or activity category 422, a location conflict 409.
        /// Repository Interaction: Calls IParishCalendarRepository.AddAsync().
        /// Response Details: Created with "Saved Successfully." and the new id; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        public async Task<ResultArgs> AddCalendarItemAsync(CalendarItemDTO input)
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
                        (result.StatusCode, result.StatusMessage) = (CalendarItemSaveStatus)saved.Result switch
                        {
                            CalendarItemSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                            CalendarItemSaveStatus.CategoryInactive => (ErrorCodes.UnprocessableEntity, ParishMessages.CalendarItemCategoryInvalid),
                            CalendarItemSaveStatus.ActivityCategory => (ErrorCodes.UnprocessableEntity, ParishMessages.CalendarItemActivityCategory),
                            CalendarItemSaveStatus.Conflict => (ErrorCodes.Conflict, ParishMessages.CalendarItemConflict),
                            CalendarItemSaveStatus.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                            _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                        };
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveCalendarItemFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a calendar item.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: ParishCalendarController.UpdateCalendarItem() -> ParishCalendarService.UpdateCalendarItemAsync() -> IParishCalendarRepository.UpdateAsync().
        /// Validation Details: CalendarItemUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome: not a live item of the parish is not found, an inactive or activity category 422, a location conflict 409.
        /// Repository Interaction: Calls IParishCalendarRepository.UpdateAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateCalendarItemAsync(CalendarItemUpdateDTO input)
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
                    (result.StatusCode, result.StatusMessage) = (CalendarItemSaveStatus)saved.Result switch
                    {
                        CalendarItemSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        CalendarItemSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        CalendarItemSaveStatus.CategoryInactive => (ErrorCodes.UnprocessableEntity, ParishMessages.CalendarItemCategoryInvalid),
                        CalendarItemSaveStatus.ActivityCategory => (ErrorCodes.UnprocessableEntity, ParishMessages.CalendarItemActivityCategory),
                        CalendarItemSaveStatus.Conflict => (ErrorCodes.Conflict, ParishMessages.CalendarItemConflict),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveCalendarItemFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a calendar item.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete button of the item details.
        /// Request Flow: ParishCalendarController.DeleteCalendarItem() -> ParishCalendarService.DeleteCalendarItemAsync() -> IParishCalendarRepository.DeleteAsync().
        /// Validation Details: A non-positive id is not found without a database call; the request must carry a user.
        /// Business Logic: Soft delete, scoped to the parish.
        /// Repository Interaction: Calls IParishCalendarRepository.DeleteAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The item identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteCalendarItemAsync(int id)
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
                    var status = id > 0 ? (CalendarItemSaveStatus)(await repository.DeleteAsync(id)).Result : CalendarItemSaveStatus.NotFound;
                    (result.StatusCode, result.StatusMessage) = status == CalendarItemSaveStatus.Done ? (ErrorCodes.Success, ErrorMessages.DeleteSuccess) : (ErrorCodes.NotFound, ErrorMessages.NoRecordFound);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.DeleteCalendarItemFailed, id, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
