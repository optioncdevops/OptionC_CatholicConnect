namespace CatholicConnect.Diocese.Application.Services.DioceseLeadership
{
    /// <summary>
    /// Business-logic implementation of IDioceseLeadershipService for the Diocese microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the leadership history, maps the procedure results to messages and logs failures.
    /// </summary>
    public class DioceseLeadershipService(IDioceseLeadershipRepository repository, UserContextData userContext, ILogger<DioceseLeadershipService> logger): IDioceseLeadershipService
    {
        #region GET Methods

        /// <summary>
        /// Returns the whole leadership history of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the leadership history of the Diocese Details page.
        /// Request Flow: DioceseLeadershipController.GetDioceseLeadership() -> DioceseLeadershipService.GetDioceseLeadershipAsync() -> IDioceseLeadershipRepository.GetDioceseLeadershipAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: The diocese is the user's own; an empty list is a normal answer.
        /// Repository Interaction: Calls IDioceseLeadershipRepository.GetDioceseLeadershipAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the rows; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the history rows.</returns>
        public async Task<ResultArgs> GetDioceseLeadershipAsync()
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
                    result.ResultData = await repository.GetDioceseLeadershipAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetDioceseLeadershipFailed, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a past holder of an office to the leadership history.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form of the leadership history.
        /// Request Flow: DioceseLeadershipController.SaveDioceseLeadership() -> DioceseLeadershipService.AddDioceseLeadershipAsync() -> IDioceseLeadershipRepository.AddDioceseLeadershipAsync().
        /// Validation Details: DioceseLeadershipDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: A positive result is the new id (Created, "Saved Successfully."); dates that do not fit are UnprocessableEntity; a period that overlaps another holder of the same office is Conflict.
        /// Repository Interaction: Calls IDioceseLeadershipRepository.AddDioceseLeadershipAsync().
        /// Response Details: Created with the new id; UnAuthorized; UnprocessableEntity; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The office and the values of the past holder.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> AddDioceseLeadershipAsync(DioceseLeadershipDTO input)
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
                    int saved = await repository.AddDioceseLeadershipAsync(input);
                    (result.StatusCode, result.StatusMessage) = saved > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : (DioceseLeadershipStatus)saved switch
                    {
                        DioceseLeadershipStatus.DatesInvalid => (ErrorCodes.UnprocessableEntity, DioceseMessages.LeadershipDatesInvalid),
                        DioceseLeadershipStatus.PeriodOverlaps => (ErrorCodes.Conflict, DioceseMessages.LeadershipPeriodOverlaps),
                        DioceseLeadershipStatus.CurrentHolder or DioceseLeadershipStatus.NotFound or DioceseLeadershipStatus.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    result.ResultData = saved > 0 ? saved : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.SaveDioceseLeadershipFailed, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a history row.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form of the leadership history.
        /// Request Flow: DioceseLeadershipController.UpdateDioceseLeadership() -> DioceseLeadershipService.UpdateDioceseLeadershipAsync() -> IDioceseLeadershipRepository.UpdateDioceseLeadershipAsync().
        /// Validation Details: DioceseLeadershipUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Done is "Updated Successfully."; NotFound is "No Record Found."; dates that do not fit are UnprocessableEntity; an overlap is Conflict; an end date given to the current holder is UnprocessableEntity.
        /// Repository Interaction: Calls IDioceseLeadershipRepository.UpdateDioceseLeadershipAsync().
        /// Response Details: Success; UnAuthorized; NotFound; UnprocessableEntity; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateDioceseLeadershipAsync(DioceseLeadershipUpdateDTO input)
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
                    var status = (DioceseLeadershipStatus)await repository.UpdateDioceseLeadershipAsync(input);
                    (result.StatusCode, result.StatusMessage) = status switch
                    {
                        DioceseLeadershipStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        DioceseLeadershipStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        DioceseLeadershipStatus.DatesInvalid => (ErrorCodes.UnprocessableEntity, DioceseMessages.LeadershipDatesInvalid),
                        DioceseLeadershipStatus.PeriodOverlaps => (ErrorCodes.Conflict, DioceseMessages.LeadershipPeriodOverlaps),
                        DioceseLeadershipStatus.CurrentHolder => (ErrorCodes.UnprocessableEntity, DioceseMessages.LeadershipCurrentHolderEdit),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.UpdateDioceseLeadershipFailed, input.Id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a past history row (soft delete).
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the leadership history.
        /// Request Flow: DioceseLeadershipController.DeleteDioceseLeadership() -> DioceseLeadershipService.DeleteDioceseLeadershipAsync() -> IDioceseLeadershipRepository.DeleteDioceseLeadershipAsync().
        /// Validation Details: DioceseLeadershipKeyDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Done is "Deleted Successfully."; NotFound is "No Record Found."; the current holder cannot be deleted (UnprocessableEntity).
        /// Repository Interaction: Calls IDioceseLeadershipRepository.DeleteDioceseLeadershipAsync().
        /// Response Details: Success; UnAuthorized; NotFound; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The history row identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteDioceseLeadershipAsync(int id)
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
                    var status = (DioceseLeadershipStatus)await repository.DeleteDioceseLeadershipAsync(id);
                    (result.StatusCode, result.StatusMessage) = status switch
                    {
                        DioceseLeadershipStatus.Done => (ErrorCodes.Success, ErrorMessages.DeleteSuccess),
                        DioceseLeadershipStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        DioceseLeadershipStatus.CurrentHolder => (ErrorCodes.UnprocessableEntity, DioceseMessages.LeadershipCurrentHolderDelete),
                        DioceseLeadershipStatus.DatesInvalid or DioceseLeadershipStatus.PeriodOverlaps => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.DeleteDioceseLeadershipFailed, id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
