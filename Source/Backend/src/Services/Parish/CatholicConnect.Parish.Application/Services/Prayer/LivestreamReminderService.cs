namespace CatholicConnect.Parish.Application.Services.Prayer
{
    /// <summary>
    /// Business service of the going-live notice setting of a member (feature 131).
    /// Service Responsibility:
    /// - Answers UnAuthorized without a signed-in user, maps the setting to a LivestreamReminderResult, and logs and hides any exception.
    /// </summary>
    public class LivestreamReminderService(ILivestreamReminderRepository repository, UserContextData userContext, ILogger<LivestreamReminderService> logger): ILivestreamReminderService
    {
        #region GET Methods

        /// <summary>
        /// Returns whether the caller asked for the going-live notice.
        /// </summary>
        /// <remarks>
        /// Purpose: The Notify Me switch of the Parish Livestream card.
        /// Request Flow: LivestreamReminderController.GetLivestreamReminder() -> ILivestreamReminderService.GetLivestreamReminderAsync() -> ILivestreamReminderRepository.GetLivestreamReminderAsync().
        /// Validation Details: None.
        /// Business Logic: A caller without a user is refused; a Result of 1 means the notice is on.
        /// Repository Interaction: Calls ILivestreamReminderRepository.GetLivestreamReminderAsync().
        /// Response Details: Status 200 with a LivestreamReminderResult, 401 or 500.
        /// </remarks>
        /// <returns>A ResultArgs holding a LivestreamReminderResult.</returns>
        public async Task<ResultArgs> GetLivestreamReminderAsync()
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
                    result.ResultData = new LivestreamReminderResult { IsOn = (await repository.GetLivestreamReminderAsync()).Result == 1 };
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetLivestreamReminderFailed, userContext.UserId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Turns the going-live notice on or off for the caller.
        /// </summary>
        /// <remarks>
        /// Purpose: The Notify Me switch of the Parish Livestream card.
        /// Request Flow: LivestreamReminderController.SaveLivestreamReminder() -> ILivestreamReminderService.SaveLivestreamReminderAsync() -> ILivestreamReminderRepository.SaveLivestreamReminderAsync().
        /// Validation Details: None; the body is one flag.
        /// Business Logic: A caller without a user is refused; the saved choice is returned.
        /// Repository Interaction: Calls ILivestreamReminderRepository.SaveLivestreamReminderAsync().
        /// Response Details: Status 200 with a LivestreamReminderResult and "Saved successfully.", 401 or 500.
        /// </remarks>
        /// <param name="input">The choice.</param>
        /// <returns>A ResultArgs holding a LivestreamReminderResult.</returns>
        public async Task<ResultArgs> SaveLivestreamReminderAsync(LivestreamReminderDTO input)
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
                    result.ResultData = new LivestreamReminderResult { IsOn = (await repository.SaveLivestreamReminderAsync(input)).Result == 1 };
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.SavedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveLivestreamReminderFailed, userContext.UserId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods
    }
}
