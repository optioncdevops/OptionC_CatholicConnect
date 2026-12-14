namespace CatholicConnect.Parish.Application.Services.Prayer
{
    /// <summary>
    /// Business service of the rosary gatherings of the Rosary tab (member page, feature 131).
    /// Service Responsibility:
    /// - Answers UnAuthorized without a signed-in user and logs and hides any exception; the right to read is checked by FeatureAccessFilter before the action runs.
    /// </summary>
    public class RosaryGatheringService(IRosaryGatheringRepository repository, UserContextData userContext, ILogger<RosaryGatheringService> logger): IRosaryGatheringService
    {
        #region GET Methods

        /// <summary>
        /// Returns the rosary gatherings of the caller's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Pray With The Parish card of the Rosary tab.
        /// Request Flow: RosaryGatheringController.GetRosaryGatherings() -> IRosaryGatheringService.GetRosaryGatheringsAsync() -> IRosaryGatheringRepository.GetRosaryGatheringsAsync().
        /// Validation Details: None.
        /// Business Logic: A caller without a user is refused; the list is passed on as it arrived.
        /// Repository Interaction: Calls IRosaryGatheringRepository.GetRosaryGatheringsAsync().
        /// Response Details: Status 200 with the list, 401 or 500.
        /// </remarks>
        /// <returns>A ResultArgs holding a list of RosaryGatheringResult.</returns>
        public async Task<ResultArgs> GetRosaryGatheringsAsync()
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
                    result.ResultData = await repository.GetRosaryGatheringsAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetRosaryGatheringsFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods
    }
}
