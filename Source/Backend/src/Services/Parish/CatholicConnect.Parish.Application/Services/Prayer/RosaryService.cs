namespace CatholicConnect.Parish.Application.Services.Prayer
{
    /// <summary>
    /// Business service of the Rosary guide of the Parish microservice (Prayer page, feature 131).
    /// Service Responsibility:
    /// - Answers UnAuthorized without a signed-in user, returns the church-wide Rosary texts and logs and hides any exception.
    /// </summary>
    public class RosaryService(IRosaryRepository repository, UserContextData userContext, ILogger<RosaryService> logger): IRosaryService
    {
        #region GET Methods

        /// <summary>
        /// Returns the mysteries and the prayers of the Rosary.
        /// </summary>
        /// <remarks>
        /// Purpose: The Rosary tab of the Prayer page.
        /// Request Flow: RosaryController.GetRosary() -> IRosaryService.GetRosaryAsync() -> IRosaryRepository.GetRosaryAsync().
        /// Validation Details: None.
        /// Business Logic: A caller without a user is refused; the texts are the same for every parish.
        /// Repository Interaction: Calls IRosaryRepository.GetRosaryAsync().
        /// Response Details: Status 200 with the RosaryResult, 401 or 500.
        /// </remarks>
        /// <returns>A ResultArgs holding a RosaryResult.</returns>
        public async Task<ResultArgs> GetRosaryAsync()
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
                    result.ResultData = await repository.GetRosaryAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetRosaryFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods
    }
}
