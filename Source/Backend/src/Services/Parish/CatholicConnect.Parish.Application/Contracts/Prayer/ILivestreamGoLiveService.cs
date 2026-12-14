namespace CatholicConnect.Parish.Application.Contracts.Prayer
{
    /// <summary>
    /// Business contract of the staff Go Live action of a livestream event (Prayer Content, feature 132).
    /// </summary>
    public interface ILivestreamGoLiveService
    {
        #region POST Methods

        /// <summary>
        /// Tells the members who asked for it that a livestream event is live.
        /// </summary>
        /// <param name="id">The event identifier.</param>
        /// <returns>A ResultArgs with 200 (the number notified), 404 or 409.</returns>
        Task<ResultArgs> GoLiveLivestreamAsync(int id);

        #endregion POST Methods
    }
}
