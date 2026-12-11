namespace CatholicConnect.Parish.Application.Contracts.Prayer
{
    /// <summary>
    /// Business contract of the video progress of the Parish microservice (Prayer page, feature 131).
    /// </summary>
    public interface IVideoService
    {
        #region POST Methods

        /// <summary>
        /// Saves the caller's progress on a video.
        /// </summary>
        /// <param name="input">The video and the status.</param>
        /// <returns>A ResultArgs with 200 or 404.</returns>
        Task<ResultArgs> SaveProgressAsync(VideoProgressDTO input);

        #endregion POST Methods
    }
}
