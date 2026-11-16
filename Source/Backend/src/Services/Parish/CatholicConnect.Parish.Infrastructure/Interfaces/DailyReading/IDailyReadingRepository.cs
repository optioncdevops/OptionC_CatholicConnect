namespace CatholicConnect.Parish.Infrastructure.Interfaces.DailyReading
{
    /// <summary>
    /// Data access of the daily readings (Parish.usp_DailyReading_Manage) for the signed-in user's parish.
    /// </summary>
    public interface IDailyReadingRepository
    {
        /// <summary>Reads one page of the readings.</summary>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<DailyReadingListResult>> GetListAsync(DailyReadingQueryDTO query);

        /// <summary>Reads one reading.</summary>
        /// <param name="id">The reading identifier.</param>
        /// <returns>The reading, or null.</returns>
        Task<DailyReadingResult?> GetByIdAsync(int id);

        /// <summary>Adds a reading.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The outcome.</returns>
        Task<WorshipContentSaveResult> AddAsync(DailyReadingDTO input);

        /// <summary>Updates a reading.</summary>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome.</returns>
        Task<WorshipContentSaveResult> UpdateAsync(DailyReadingUpdateDTO input);

        /// <summary>Deletes (soft delete) a reading.</summary>
        /// <param name="id">The reading identifier.</param>
        /// <returns>The outcome.</returns>
        Task<WorshipContentSaveResult> DeleteAsync(int id);
    }
}
