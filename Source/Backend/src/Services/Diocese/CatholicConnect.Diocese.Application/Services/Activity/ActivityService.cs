namespace CatholicConnect.Diocese.Application.Services.Activity
{
    /// <summary>
    /// Business-logic implementation of IActivityService for the Diocese microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the activity screens of every owner kind, maps the procedure results to messages (ActivityStatusMap) and logs failures.
    /// </summary>
    public class ActivityService(IActivityRepository repository, UserContextData userContext, ILogger<ActivityService> logger): IActivityService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the activities of one ministry or program.
        /// </summary>
        /// <remarks>
        /// Purpose: The Activities tab list.
        /// Request Flow: Activity controller GetActivities() -> ActivityService.GetActivityListAsync() -> IActivityRepository.GetActivityListAsync().
        /// Validation Details: ActivityQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the owner kind, the owner, paging, search and sort on as given; an owner of another diocese or kind gives an empty page.
        /// Repository Interaction: Calls IActivityRepository.GetActivityListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="kind">The kind of owner (the controller's).</param>
        /// <param name="query">The owner and the paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetActivityListAsync(ActivityOwnerKind kind, ActivityQueryDTO query)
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
                    result.ResultData = await repository.GetActivityListAsync(kind, query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetActivitiesFailed, kind, query.OwnerId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one activity with its organizers.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the activity form.
        /// Request Flow: Activity controller GetActivity() -> ActivityService.GetActivityByIdAsync() -> IActivityRepository.GetActivityByIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: An activity of another diocese or owner kind, or a deleted one, answers NotFound with "No Record Found.".
        /// Repository Interaction: Calls IActivityRepository.GetActivityByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="kind">The kind of owner (the controller's).</param>
        /// <param name="id">The activity identifier.</param>
        /// <returns>ResultArgs containing the activity.</returns>
        public async Task<ResultArgs> GetActivityByIdAsync(ActivityOwnerKind kind, int id)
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
                    var activity = await repository.GetActivityByIdAsync(kind, id);
                    result.StatusCode = activity is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = activity is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = activity;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetActivityFailed, id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the owner and the people that may head an activity.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Headed By list and the date limits of the activity form.
        /// Request Flow: Activity controller GetActivityOptions() -> ActivityService.GetActivityOptionsAsync() -> IActivityRepository.GetActivityOptionsAsync().
        /// Validation Details: ActivityPersonQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: An owner that is not a live one of the diocese and kind answers NotFound.
        /// Repository Interaction: Calls IActivityRepository.GetActivityOptionsAsync().
        /// Response Details: Success with "Data Retrieved Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="kind">The kind of owner (the controller's).</param>
        /// <param name="query">The owner, the search prefix and the number of rows.</param>
        /// <returns>ResultArgs containing the lists.</returns>
        public async Task<ResultArgs> GetActivityOptionsAsync(ActivityOwnerKind kind, ActivityPersonQueryDTO query)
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
                    var options = await repository.GetActivityOptionsAsync(kind, query);
                    result.StatusCode = options.Owner is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = options.Owner is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = options.Owner is null ? null : options;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetActivityOptionsFailed, kind, query.OwnerId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an activity with its organizers.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: Activity controller SaveActivity() -> ActivityService.AddActivityAsync() -> IActivityRepository.AddActivityAsync().
        /// Validation Details: ActivityDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: A positive result is the new id (Created, "Saved Successfully."); a refusal is mapped by ActivityStatusMap.
        /// Repository Interaction: Calls IActivityRepository.AddActivityAsync().
        /// Response Details: Created with the new id; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="kind">The kind of owner (the controller's).</param>
        /// <param name="input">The values of the new activity.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> AddActivityAsync(ActivityOwnerKind kind, ActivityDTO input)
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
                    int saved = await repository.AddActivityAsync(kind, input);
                    (result.StatusCode, result.StatusMessage) = ActivityStatusMap.DescribeAdd(saved);
                    result.ResultData = saved > 0 ? saved : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.SaveActivityFailed, kind, input.OwnerId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an activity and replaces its organizers.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: Activity controller UpdateActivity() -> ActivityService.UpdateActivityAsync() -> IActivityRepository.UpdateActivityAsync().
        /// Validation Details: ActivityUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Done is "Updated Successfully."; a refusal is mapped by ActivityStatusMap.
        /// Repository Interaction: Calls IActivityRepository.UpdateActivityAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="kind">The kind of owner (the controller's).</param>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateActivityAsync(ActivityOwnerKind kind, ActivityUpdateDTO input)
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
                    var status = await repository.UpdateActivityAsync(kind, input);
                    (result.StatusCode, result.StatusMessage) = ActivityStatusMap.DescribeUpdate(status);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.UpdateActivityFailed, input.Id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes an activity (soft delete).
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the Activities tab.
        /// Request Flow: Activity controller DeleteActivity() -> ActivityService.DeleteActivityAsync() -> IActivityRepository.DeleteActivityAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Done is "Deleted Successfully."; NotFound is "No Record Found."; an inactive owner answers UnprocessableEntity.
        /// Repository Interaction: Calls IActivityRepository.DeleteActivityAsync().
        /// Response Details: Success; UnAuthorized; NotFound; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="kind">The kind of owner (the controller's).</param>
        /// <param name="id">The activity identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteActivityAsync(ActivityOwnerKind kind, int id)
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
                    var status = await repository.DeleteActivityAsync(kind, id);
                    (result.StatusCode, result.StatusMessage) = ActivityStatusMap.DescribeDelete(status);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.DeleteActivityFailed, id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
