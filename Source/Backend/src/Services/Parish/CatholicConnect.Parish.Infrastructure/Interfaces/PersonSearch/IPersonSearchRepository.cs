namespace CatholicConnect.Parish.Infrastructure.Interfaces.PersonSearch
{
    /// <summary>
    /// Data access of the person picker of the signed-in user's parish (Parish.usp_Person_Search).
    /// </summary>
    public interface IPersonSearchRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the people of one kind the parish may choose.
        /// </summary>
        /// <param name="query">The kind, the paging and the search.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<PersonSearchResult>> SearchPeopleAsync(PersonSearchQueryDTO query);

        #endregion GET Methods
    }
}
