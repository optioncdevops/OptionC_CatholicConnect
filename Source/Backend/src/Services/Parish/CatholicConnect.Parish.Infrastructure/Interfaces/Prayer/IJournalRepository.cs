namespace CatholicConnect.Parish.Infrastructure.Interfaces.Prayer
{
    /// <summary>
    /// Data access contract of the prayer journal of the Parish microservice (Parish.usp_PrayerJournal_Manage). The parish and the user are the token's.
    /// </summary>
    public interface IJournalRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the caller's journal entries and the total count.
        /// </summary>
        /// <param name="query">The paging.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<JournalEntryResult>> GetEntriesAsync(JournalQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves an entry in the caller's journal.
        /// </summary>
        /// <param name="input">The entry.</param>
        /// <returns>The new identifier in Result (0 when the entry is empty).</returns>
        Task<JournalSaveResult> AddAsync(JournalEntryDTO input);

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes an entry of the caller's journal.
        /// </summary>
        /// <param name="id">The entry identifier.</param>
        /// <returns>1 in Result when deleted, 0 when it is not the caller's entry.</returns>
        Task<JournalSaveResult> DeleteAsync(int id);

        #endregion DELETE Methods
    }
}
