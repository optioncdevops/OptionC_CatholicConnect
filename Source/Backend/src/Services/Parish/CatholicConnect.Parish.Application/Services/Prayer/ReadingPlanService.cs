namespace CatholicConnect.Parish.Application.Services.Prayer
{
    /// <summary>
    /// Business service of the member reading plan of the Parish microservice (Prayer page, feature 131).
    /// Service Responsibility:
    /// - Answers UnAuthorized without a signed-in user, maps every outcome of the procedure to a status code and a catalog message, and logs and hides any exception.
    /// </summary>
    public class ReadingPlanService(IReadingPlanRepository repository, UserContextData userContext, ILogger<ReadingPlanService> logger): IReadingPlanService
    {
        #region GET Methods

        /// <summary>
        /// Returns every reading plan that runs today with the caller's progress.
        /// </summary>
        /// <remarks>
        /// Purpose: The reading plan card of the Bible readings tab.
        /// Request Flow: ReadingPlanController.GetReadingPlan() -> IReadingPlanService.GetPlanAsync() -> IReadingPlanRepository.GetPlanAsync().
        /// Validation Details: None.
        /// Business Logic: A caller without a user is refused; the list is empty when none runs.
        /// Repository Interaction: Calls IReadingPlanRepository.GetPlanAsync().
        /// Response Details: Status 200 with the list of ReadingPlanResult, 401 or 500.
        /// </remarks>
        /// <returns>A ResultArgs holding a list of ReadingPlanResult.</returns>
        public async Task<ResultArgs> GetPlanAsync()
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
                    result.ResultData = await repository.GetPlanAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetReadingPlanFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Marks a passage read, or takes the mark away again.
        /// </summary>
        /// <remarks>
        /// Purpose: The checkbox of a passage of the reading plan.
        /// Request Flow: ReadingPlanController.CheckPlanItem() -> IReadingPlanService.CheckItemAsync() -> IReadingPlanRepository.CheckItemAsync().
        /// Validation Details: ReadingPlanItemDTOValidator ran before the action.
        /// Business Logic: A caller without a user is refused; a plan not available to the parish and a passage not in the plan answer 404.
        /// Repository Interaction: Calls IReadingPlanRepository.CheckItemAsync().
        /// Response Details: Status 200 with "Marked as read." or "Marked as unread.", 404, 401 or 500.
        /// </remarks>
        /// <param name="input">The plan and the position.</param>
        /// <returns>A ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> CheckItemAsync(ReadingPlanItemDTO input)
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
                    var outcome = (ReadingPlanOutcome)(await repository.CheckItemAsync(input)).Result;
                    (result.StatusCode, result.StatusMessage) = outcome switch
                    {
                        ReadingPlanOutcome.Read => (ErrorCodes.Success, ParishMessages.ReadingPlanItemRead),
                        ReadingPlanOutcome.Unread => (ErrorCodes.Success, ParishMessages.ReadingPlanItemUnread),
                        ReadingPlanOutcome.NotFound => (ErrorCodes.NotFound, ParishMessages.ReadingPlanItemNotFound),
                        _ => (ErrorCodes.NotFound, ParishMessages.ReadingPlanItemNotFound)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.ChangeReadingPlanFailed, input.Id, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods
    }
}
