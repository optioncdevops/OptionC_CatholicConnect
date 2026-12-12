namespace CatholicConnect.Parish.Infrastructure.Interfaces.Prayer
{
    /// <summary>
    /// Data contract of the video progress of the Parish microservice.
    /// </summary>
    public interface IVideoRepository
    {
        #region POST Methods

        /// <summary>
        /// Saves the caller's progress on a video.
        /// </summary>
        /// <param name="input">The video and the status.</param>
        /// <returns>1 in Result when saved, 0 when there is no such video or the status is invalid.</returns>
        Task<VideoSaveResult> SaveProgressAsync(VideoProgressDTO input);

        #endregion POST Methods
    }
}
