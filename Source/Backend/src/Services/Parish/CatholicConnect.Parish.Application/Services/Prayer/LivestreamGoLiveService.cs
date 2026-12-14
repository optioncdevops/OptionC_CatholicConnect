namespace CatholicConnect.Parish.Application.Services.Prayer
{
    /// <summary>
    /// Business service of the staff Go Live action of a livestream event (Prayer Content, feature 132).
    /// Service Responsibility:
    /// - Answers UnAuthorized without a signed-in user, maps the outcomes of the procedure to a status code and a catalog message, and logs and hides any exception.
    /// </summary>
    public class LivestreamGoLiveService(ILivestreamGoLiveRepository repository, UserContextData userContext, ILogger<LivestreamGoLiveService> logger): ILivestreamGoLiveService
    {
        #region POST Methods

        /// <summary>
        /// Tells the members who asked for it that a livestream event is live.
        /// </summary>
        /// <remarks>
        /// Purpose: The Go Live button of the livestream events list.
        /// Request Flow: LivestreamGoLiveController.GoLiveLivestream() -> ILivestreamGoLiveService.GoLiveLivestreamAsync() -> ILivestreamGoLiveRepository.GoLiveLivestreamAsync().
        /// Validation Details: None; an identifier below 1 answers 404 without reaching the repository.
        /// Business Logic: A caller without a user is refused; -2 answers 404, -1 answers 409 (already announced), otherwise 200 with the number of members notified.
        /// Repository Interaction: Calls ILivestreamGoLiveRepository.GoLiveLivestreamAsync().
        /// Response Details: Status 200 with the count, 404, 409, 401 or 500.
        /// </remarks>
        /// <param name="id">The event identifier.</param>
        /// <returns>A ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> GoLiveLivestreamAsync(int id)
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
                    int outcome = id > 0 ? (await repository.GoLiveLivestreamAsync(id)).Result : -2;
                    result.ResultData = outcome;
                    (result.StatusCode, result.StatusMessage) = outcome switch
                    {
                        >= 0 => (ErrorCodes.Success, ParishMessages.LivestreamAnnounced),
                        -1 => (ErrorCodes.Conflict, ParishMessages.LivestreamAlreadyAnnounced),
                        _ => (ErrorCodes.NotFound, ParishMessages.LivestreamEventNotFound)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GoLiveLivestreamFailed, id, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods
    }
}
