namespace CatholicConnect.Parish.Infrastructure.Interfaces.Prayer
{
    /// <summary>
    /// Data contract of the staff list of the adorers of an adoration hour (Prayer Content).
    /// </summary>
    public interface IAdorationAdorerRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the adorers of an adoration hour of the caller's parish.
        /// </summary>
        /// <param name="query">The parent identifier, paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<ContentPersonResult>> GetAdorationAdorersAsync(AdorationAdorerQueryDTO query);

        #endregion GET Methods
    }
}
