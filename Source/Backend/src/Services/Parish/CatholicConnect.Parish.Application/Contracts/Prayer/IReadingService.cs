namespace CatholicConnect.Parish.Application.Contracts.Prayer
{
    /// <summary>
    /// Business contract of the Mass readings of the Parish microservice (Prayer page, feature 131).
    /// </summary>
    public interface IReadingService
    {
        #region GET Methods

        /// <summary>
        /// Returns the Mass readings of today.
        /// </summary>
        /// <returns>A ResultArgs holding a TodayReadingsResult.</returns>
        Task<ResultArgs> GetTodayAsync();

        /// <summary>
        /// Returns the Mass readings of a date with the full text.
        /// </summary>
        /// <param name="query">The date (yyyy-MM-dd; null or empty means today).</param>
        /// <returns>A ResultArgs holding a TodayReadingsResult.</returns>
        Task<ResultArgs> GetByDateAsync(ReadingQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Copies the readings of today and the coming days from the USCCB page for every day not yet copied (called by the background worker, not by a request).
        /// </summary>
        /// <param name="cancellationToken">Stops the sync when the host stops.</param>
        /// <returns>A ResultArgs holding the number of days copied.</returns>
        Task<ResultArgs> SyncAsync(CancellationToken cancellationToken);

        #endregion POST Methods
    }
}
