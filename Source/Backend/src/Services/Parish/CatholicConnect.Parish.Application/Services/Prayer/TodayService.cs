namespace CatholicConnect.Parish.Application.Services.Prayer
{
    /// <summary>
    /// Business service of the Today tab of the Parish microservice (Prayer page, feature 131).
    /// Service Responsibility:
    /// - Answers UnAuthorized without a signed-in user, returns the Today tab and logs and hides any exception.
    /// </summary>
    public class TodayService(ITodayRepository repository, UserContextData userContext, ILogger<TodayService> logger): ITodayService
    {
        #region GET Methods

        /// <summary>
        /// Returns the Today tab.
        /// </summary>
        /// <remarks>
        /// Purpose: The Today tab of the Prayer page.
        /// Request Flow: TodayController.GetToday() -> ITodayService.GetTodayAsync() -> ITodayRepository.GetTodayAsync().
        /// Validation Details: None.
        /// Business Logic: A caller without a user is refused; the procedure scopes everything to the parish and the caller.
        /// Repository Interaction: Calls ITodayRepository.GetTodayAsync().
        /// Response Details: Status 200 with the TodayResult, 401 or 500.
        /// </remarks>
        /// <returns>A ResultArgs holding a TodayResult.</returns>
        public async Task<ResultArgs> GetTodayAsync()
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
                    result.ResultData = await repository.GetTodayAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetTodayFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods
    }
}
