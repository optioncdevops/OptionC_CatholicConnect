namespace CatholicConnect.Parish.Application.Services.Prayer
{
    /// <summary>
    /// Business service of the Livestream tab of the Parish microservice (Prayer page, feature 131).
    /// Service Responsibility:
    /// - Answers UnAuthorized without a signed-in user, returns the Livestream tab and logs and hides any exception.
    /// </summary>
    public class LivestreamService(ILivestreamRepository repository, UserContextData userContext, ILogger<LivestreamService> logger): ILivestreamService
    {
        #region GET Methods

        /// <summary>
        /// Returns the Livestream tab.
        /// </summary>
        /// <remarks>
        /// Purpose: The Livestream and videos tab of the Prayer page.
        /// Request Flow: LivestreamController.GetLivestream() -> ILivestreamService.GetLivestreamAsync() -> ILivestreamRepository.GetLivestreamAsync().
        /// Validation Details: None.
        /// Business Logic: A caller without a user is refused; the procedure scopes everything to the parish and the caller.
        /// Repository Interaction: Calls ILivestreamRepository.GetLivestreamAsync().
        /// Response Details: Status 200 with the LivestreamResult, 401 or 500.
        /// </remarks>
        /// <returns>A ResultArgs holding a LivestreamResult.</returns>
        public async Task<ResultArgs> GetLivestreamAsync()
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
                    result.ResultData = await repository.GetLivestreamAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetLivestreamFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods
    }
}
