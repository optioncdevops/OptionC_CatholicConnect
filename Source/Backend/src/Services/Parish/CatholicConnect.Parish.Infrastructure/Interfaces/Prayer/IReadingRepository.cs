namespace CatholicConnect.Parish.Infrastructure.Interfaces.Prayer
{
    /// <summary>
    /// Data access contract of the Mass readings of the Parish microservice (Parish.usp_Reading_Get, Parish.usp_Reading_SaveFeed). The parish is the token's.
    /// </summary>
    public interface IReadingRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the Mass readings of today.
        /// </summary>
        /// <returns>The day, the USCCB link and the readings.</returns>
        Task<TodayReadingsResult> GetTodayAsync();

        /// <summary>
        /// Reads the Mass readings of a date.
        /// </summary>
        /// <param name="query">The date (yyyy-MM-dd; null or empty means today).</param>
        /// <returns>The day, the USCCB link and the readings.</returns>
        Task<TodayReadingsResult> GetByDateAsync(ReadingQueryDTO query);

        /// <summary>
        /// Tells whether the church-wide readings of a date were already copied from the USCCB page.
        /// </summary>
        /// <param name="date">The date as yyyy-MM-dd.</param>
        /// <returns>True when the day was copied.</returns>
        Task<bool> HasFeedDayAsync(string date);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves one day copied from the USCCB page.
        /// </summary>
        /// <param name="feed">The day with its sections.</param>
        /// <returns>The number of reading rows written.</returns>
        Task<int> SaveFeedAsync(ReadingFeedDTO feed);

        #endregion POST Methods
    }
}
