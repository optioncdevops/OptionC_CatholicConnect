namespace CatholicConnect.Parish.Application.Contracts.Prayer
{
    /// <summary>
    /// Reads the Mass readings of one day from the public USCCB page (bible.usccb.org).
    /// </summary>
    public interface IUsccbReadingFeed
    {
        #region GET Methods

        /// <summary>
        /// Gets the readings of one date from the USCCB page.
        /// </summary>
        /// <param name="date">The reading date as yyyy-MM-dd.</param>
        /// <param name="cancellationToken">Stops the download when the caller is cancelled.</param>
        /// <returns>The day with its sections, or null when the page is unreachable or not in the expected shape.</returns>
        Task<ReadingFeedDTO?> FetchAsync(string date, CancellationToken cancellationToken = default);

        #endregion GET Methods
    }
}
