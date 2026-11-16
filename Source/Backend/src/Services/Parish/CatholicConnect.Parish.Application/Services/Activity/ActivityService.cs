namespace CatholicConnect.Parish.Application.Services.Activity
{
    /// <summary>
    /// Business-logic implementation of IActivityService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the activities, maps the typed procedure outcomes to catalog messages and explicit status codes, and logs failures; the
    ///   parish and the user are the token's, the parent kind the controller's (the legacy took the parish from the browser and deleted any activity whose
    ///   DioceseId was 0).
    /// </summary>
    public class ActivityService(IActivityRepository repository, UserContextData userContext, ILogger<ActivityService> logger): IActivityService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the activities of one parent.
        /// </summary>
        /// <remarks>
        /// Purpose: The activities grid of the church or of a council, association, community, base community or program.
        /// Request Flow: {Kind}ActivityController.GetActivities() -> ActivityService.GetActivitiesAsync() -> IActivityRepository.GetListAsync().
        /// Validation Details: ActivityQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the query on as given; a parent not of the parish has no rows.
        /// Repository Interaction: Calls IActivityRepository.GetListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="kind">The parent kind.</param>
        /// <param name="query">The parent, the paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetActivitiesAsync(ActivityParentKind kind, ActivityQueryDTO query)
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
                    result.ResultData = await repository.GetListAsync(kind, query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetActivitiesFailed, kind, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one activity with its organisers.
        /// </summary>
        /// <remarks>
        /// Purpose: The edit form.
        /// Request Flow: {Kind}ActivityController.GetActivity() -> ActivityService.GetActivityAsync() -> IActivityRepository.GetByIdAsync().
        /// Validation Details: A non-positive id is not found without a database call; the request must carry a user.
        /// Business Logic: An activity of another parish or kind is not found.
        /// Repository Interaction: Calls IActivityRepository.GetByIdAsync().
        /// Response Details: Success with the activity; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="kind">The parent kind.</param>
        /// <param name="id">The activity identifier.</param>
        /// <returns>ResultArgs containing the activity.</returns>
        public async Task<ResultArgs> GetActivityAsync(ActivityParentKind kind, int id)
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
                    var activity = id > 0 ? await repository.GetByIdAsync(kind, id) : null;
                    result.ResultData = activity;
                    (result.StatusCode, result.StatusMessage) = activity is null ? (ErrorCodes.NotFound, ErrorMessages.NoRecordFound) : (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetActivitiesFailed, kind, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the parent and the Headed By choices of the activity form.
        /// </summary>
        /// <remarks>
        /// Purpose: The form header (the parent's name, establishment date and status) and the Headed By select.
        /// Request Flow: {Kind}ActivityController.GetActivityOptions() -> ActivityService.GetOptionsAsync() -> IActivityRepository.GetOptionsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A parent that is not a live one of the parish and kind is not found.
        /// Repository Interaction: Calls IActivityRepository.GetOptionsAsync().
        /// Response Details: Success with the parent and the choices; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="kind">The parent kind.</param>
        /// <param name="parentId">The parent (ignored for the church).</param>
        /// <returns>ResultArgs containing the parent and the choices.</returns>
        public async Task<ResultArgs> GetOptionsAsync(ActivityParentKind kind, int? parentId)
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
                    var options = await repository.GetOptionsAsync(kind, parentId);
                    result.ResultData = options.Parent is null ? null : options;
                    (result.StatusCode, result.StatusMessage) = options.Parent is null ? (ErrorCodes.NotFound, ErrorMessages.NoRecordFound) : (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetActivitiesFailed, kind, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the activities of every kind of the parish in a date range.
        /// </summary>
        /// <remarks>
        /// Purpose: The month calendar of the Activities page (legacy GetActivitiesCalendarAsync, which returned every activity of the parish).
        /// Request Flow: ActivityController.GetActivityCalendar() -> ActivityService.GetCalendarAsync() -> IActivityRepository.GetCalendarAsync().
        /// Validation Details: ActivityCalendarQueryDTOValidator ran before the action (at most 62 days); the request must carry a user.
        /// Business Logic: The activities of a deleted parent are left out.
        /// Repository Interaction: Calls IActivityRepository.GetCalendarAsync().
        /// Response Details: Success with the activities; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The first and the last day.</param>
        /// <returns>ResultArgs containing the activities.</returns>
        public async Task<ResultArgs> GetCalendarAsync(ActivityCalendarQueryDTO query)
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
                AppLogger.LogError(logger, ex, ParishLogMessages.GetActivitiesFailed, ActivityParentKind.Church, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an activity.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: {Kind}ActivityController.SaveActivity() -> ActivityService.AddActivityAsync() -> IActivityRepository.AddAsync().
        /// Validation Details: ActivityDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome (MapRefusal).
        /// Repository Interaction: Calls IActivityRepository.AddAsync().
        /// Response Details: Created with "Saved Successfully." and the new id; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="kind">The parent kind.</param>
        /// <param name="input">The form with the parent.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        public async Task<ResultArgs> AddActivityAsync(ActivityParentKind kind, ActivityDTO input)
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
                    var saved = await repository.AddAsync(kind, input);
                    if (saved.Result > 0)
                    {
                        result.StatusCode = ErrorCodes.Created;
                        result.StatusMessage = ErrorMessages.SavedSuccessfully;
                        result.ResultData = saved.Result;
                    }
                    else
                    {
                        (result.StatusCode, result.StatusMessage) = MapRefusal((ActivitySaveStatus)saved.Result);
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveActivityFailed, kind, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an activity.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: {Kind}ActivityController.UpdateActivity() -> ActivityService.UpdateActivityAsync() -> IActivityRepository.UpdateAsync().
        /// Validation Details: ActivityUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome (MapRefusal); the parent is the row's.
        /// Repository Interaction: Calls IActivityRepository.UpdateAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="kind">The parent kind.</param>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateActivityAsync(ActivityParentKind kind, ActivityUpdateDTO input)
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
                    var saved = await repository.UpdateAsync(kind, input);
                    (result.StatusCode, result.StatusMessage) = (ActivitySaveStatus)saved.Result == ActivitySaveStatus.Done
                        ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)
                        : MapRefusal((ActivitySaveStatus)saved.Result);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveActivityFailed, kind, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes an activity.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of an activities grid.
        /// Request Flow: {Kind}ActivityController.DeleteActivity() -> ActivityService.DeleteActivityAsync() -> IActivityRepository.DeleteAsync().
        /// Validation Details: A non-positive id is not found without a database call; the request must carry a user.
        /// Business Logic: Maps the procedure outcome (MapRefusal); refused while the parent is inactive.
        /// Repository Interaction: Calls IActivityRepository.DeleteAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="kind">The parent kind.</param>
        /// <param name="id">The activity identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteActivityAsync(ActivityParentKind kind, int id)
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
                    var status = id > 0 ? (ActivitySaveStatus)(await repository.DeleteAsync(kind, id)).Result : ActivitySaveStatus.NotFound;
                    (result.StatusCode, result.StatusMessage) = status == ActivitySaveStatus.Done ? (ErrorCodes.Success, ErrorMessages.DeleteSuccess) : MapRefusal(status);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.DeleteActivityFailed, id, kind, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Maps a refused outcome of Parish.usp_Activity_Manage to its status code and catalog message.
        /// </summary>
        /// <param name="status">The procedure outcome.</param>
        /// <returns>The status code and message.</returns>
        public static (int StatusCode, string StatusMessage) MapRefusal(ActivitySaveStatus status)
        {
            return status switch
            {
                ActivitySaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                ActivitySaveStatus.Exists => (ErrorCodes.Conflict, ParishMessages.ActivityExists),
                ActivitySaveStatus.ParentInactive => (ErrorCodes.Conflict, ParishMessages.ActivityParentInactive),
                ActivitySaveStatus.StartsBeforeEstablishment => (ErrorCodes.UnprocessableEntity, ParishMessages.ActivityBeforeEstablishment),
                ActivitySaveStatus.NoOrganizer => (ErrorCodes.UnprocessableEntity, ParishMessages.ActivityOrganizerRequired),
                ActivitySaveStatus.OrganizerInvalid => (ErrorCodes.UnprocessableEntity, ParishMessages.ActivityOrganizerInvalid),
                ActivitySaveStatus.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
            };
        }

        #endregion Helpers
    }
}
