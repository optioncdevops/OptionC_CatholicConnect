namespace CatholicConnect.Parish.Infrastructure.Interfaces.Prayer
{
    /// <summary>
    /// Data contract of the staff list of the members of a novena (Prayer Content).
    /// </summary>
    public interface INovenaMemberRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the members of a novena of the caller's parish.
        /// </summary>
        /// <param name="query">The parent identifier, paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<ContentPersonResult>> GetNovenaMembersAsync(NovenaMemberQueryDTO query);

        #endregion GET Methods
    }
}
