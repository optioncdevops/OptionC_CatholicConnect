namespace CatholicConnect.Parish.Application.Contracts.DailyReading
{
    /// <summary>
    /// Business operations of the daily readings of the signed-in user's parish.
    /// </summary>
    public interface IDailyReadingService
    {
        /// <summary>Returns one page of the readings.</summary>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetReadingsAsync(DailyReadingQueryDTO query);

        /// <summary>Returns one reading.</summary>
        /// <param name="id">The reading identifier.</param>
        /// <returns>ResultArgs containing the reading.</returns>
        Task<ResultArgs> GetReadingAsync(int id);

        /// <summary>Adds a reading.</summary>
        /// <param name="input">The form.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        Task<ResultArgs> AddReadingAsync(DailyReadingDTO input);

        /// <summary>Updates a reading.</summary>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateReadingAsync(DailyReadingUpdateDTO input);

        /// <summary>Deletes a reading.</summary>
        /// <param name="id">The reading identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteReadingAsync(int id);
    }
}
