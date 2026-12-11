namespace CatholicConnect.Parish.Infrastructure.Interfaces.Prayer
{
    /// <summary>
    /// Data contract of the staff Go Live action of a livestream event (Prayer Content).
    /// </summary>
    public interface ILivestreamGoLiveRepository
    {
        #region POST Methods

        /// <summary>
        /// Tells the members who asked for it that a livestream event of the caller's parish is live.
        /// </summary>
        /// <param name="id">The event identifier.</param>
        /// <returns>The number of members notified in Result, -1 when already announced, -2 when the event is not found.</returns>
        Task<ContentSaveResult> GoLiveLivestreamAsync(int id);

        #endregion POST Methods
    }
}
