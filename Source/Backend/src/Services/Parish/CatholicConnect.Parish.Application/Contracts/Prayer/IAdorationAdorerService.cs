namespace CatholicConnect.Parish.Application.Contracts.Prayer
{
    /// <summary>
    /// Business contract of the staff list of the adorers of an adoration hour (Prayer Content, feature 132).
    /// </summary>
    public interface IAdorationAdorerService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the adorers of an adoration hour of the caller's parish.
        /// </summary>
        /// <param name="query">The parent identifier, paging, search and sort values.</param>
        /// <returns>A ResultArgs holding a PagedResult of ContentPersonResult.</returns>
        Task<ResultArgs> GetAdorationAdorersAsync(AdorationAdorerQueryDTO query);

        #endregion GET Methods
    }
}
