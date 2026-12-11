namespace CatholicConnect.Parish.Application.Contracts.Prayer
{
    /// <summary>
    /// Business contract of the staff list of the members of a novena (Prayer Content, feature 132).
    /// </summary>
    public interface INovenaMemberService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the members of a novena of the caller's parish.
        /// </summary>
        /// <param name="query">The parent identifier, paging, search and sort values.</param>
        /// <returns>A ResultArgs holding a PagedResult of ContentPersonResult.</returns>
        Task<ResultArgs> GetNovenaMembersAsync(NovenaMemberQueryDTO query);

        #endregion GET Methods
    }
}
