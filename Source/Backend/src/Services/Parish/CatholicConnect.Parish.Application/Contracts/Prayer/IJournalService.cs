namespace CatholicConnect.Parish.Application.Contracts.Prayer
{
    /// <summary>
    /// Business contract of the prayer journal of the Parish microservice (Prayer page, feature 131). The parish and the user are the token's.
    /// </summary>
    public interface IJournalService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the caller's journal entries.
        /// </summary>
        /// <param name="query">The paging.</param>
        /// <returns>A ResultArgs holding a PagedResult of JournalEntryResult.</returns>
        Task<ResultArgs> GetEntriesAsync(JournalQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves an entry in the caller's journal.
        /// </summary>
        /// <param name="input">The entry.</param>
        /// <returns>A ResultArgs with 201 and the new identifier.</returns>
        Task<ResultArgs> AddAsync(JournalEntryDTO input);

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes an entry of the caller's journal.
        /// </summary>
        /// <param name="id">The entry identifier.</param>
        /// <returns>A ResultArgs with 200 or 404.</returns>
        Task<ResultArgs> DeleteAsync(int id);

        #endregion DELETE Methods
    }
}
