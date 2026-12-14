namespace CatholicConnect.Parish.Infrastructure.Interfaces.Prayer
{
    /// <summary>
    /// Data contract of the going-live notice setting of a member.
    /// </summary>
    public interface ILivestreamReminderRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads whether the caller asked for the going-live notice.
        /// </summary>
        /// <returns>1 in Result when opted in, else 0.</returns>
        Task<ContentSaveResult> GetLivestreamReminderAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Turns the going-live notice on or off for the caller.
        /// </summary>
        /// <param name="input">The choice.</param>
        /// <returns>The saved choice in Result (1 on, 0 off).</returns>
        Task<ContentSaveResult> SaveLivestreamReminderAsync(LivestreamReminderDTO input);

        #endregion POST Methods
    }
}
