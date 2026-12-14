namespace CatholicConnect.Parish.Application.Contracts.Prayer
{
    /// <summary>
    /// Business contract of the going-live notice setting of a member (feature 131).
    /// </summary>
    public interface ILivestreamReminderService
    {
        #region GET Methods

        /// <summary>
        /// Returns whether the caller asked for the going-live notice.
        /// </summary>
        /// <returns>A ResultArgs holding a LivestreamReminderResult.</returns>
        Task<ResultArgs> GetLivestreamReminderAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Turns the going-live notice on or off for the caller.
        /// </summary>
        /// <param name="input">The choice.</param>
        /// <returns>A ResultArgs holding a LivestreamReminderResult.</returns>
        Task<ResultArgs> SaveLivestreamReminderAsync(LivestreamReminderDTO input);

        #endregion POST Methods
    }
}
