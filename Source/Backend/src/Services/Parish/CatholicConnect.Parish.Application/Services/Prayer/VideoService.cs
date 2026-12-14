namespace CatholicConnect.Parish.Application.Services.Prayer
{
    /// <summary>
    /// Business service of the video progress of the Parish microservice (Prayer page, feature 131).
    /// Service Responsibility:
    /// - Answers UnAuthorized without a signed-in user, maps the outcome of the procedure to a status code and a catalog message, and logs and hides any exception.
    /// </summary>
    public class VideoService(IVideoRepository repository, UserContextData userContext, ILogger<VideoService> logger): IVideoService
    {
        #region POST Methods

        /// <summary>
        /// Saves the caller's progress on a video.
        /// </summary>
        /// <remarks>
        /// Purpose: Marks a formation video as watched or as continue watching.
        /// Request Flow: VideoController.SaveVideoProgress() -> IVideoService.SaveProgressAsync() -> IVideoRepository.SaveProgressAsync().
        /// Validation Details: VideoProgressDTOValidator ran before the action.
        /// Business Logic: A caller without a user is refused; an unknown video answers 404.
        /// Repository Interaction: Calls IVideoRepository.SaveProgressAsync().
        /// Response Details: Status 200 with "Saved successfully.", 404, 401 or 500.
        /// </remarks>
        /// <param name="input">The video and the status.</param>
        /// <returns>A ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SaveProgressAsync(VideoProgressDTO input)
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
                    bool saved = (await repository.SaveProgressAsync(input)).Result > 0;
                    (result.StatusCode, result.StatusMessage) = saved ? (ErrorCodes.Success, ErrorMessages.SavedSuccessfully) : (ErrorCodes.NotFound, ParishMessages.VideoNotFound);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveVideoProgressFailed, input.Id, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods
    }
}
