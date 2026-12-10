namespace CatholicConnect.Parish.Application.Contracts.FamilyHead
{
    /// <summary>
    /// Business logic of the Head of Family of the signed-in user's parish: the Change Head Of Family dialog, the head history of the Family History page and
    /// the Head Of Family Report (owner decision F2: only an active, not archived member of 18 or older with a head-eligible relationship may be head).
    /// </summary>
    public interface IFamilyHeadService
    {
        /// <summary>
        /// Returns the members of a family of the parish who may become its head.
        /// </summary>
        /// <param name="familyId">The family identifier.</param>
        /// <returns>ResultArgs containing the eligible members.</returns>
        Task<ResultArgs> GetCandidatesAsync(int familyId);

        /// <summary>
        /// Returns the head changes of a family of the parish, latest first.
        /// </summary>
        /// <param name="familyId">The family identifier.</param>
        /// <returns>ResultArgs containing the head changes.</returns>
        Task<ResultArgs> GetHistoryAsync(int familyId);

        /// <summary>
        /// Returns one page of the families of the parish whose head is not valid.
        /// </summary>
        /// <param name="query">The paging, search, sort and issue filter.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetIssuesAsync(FamilyHeadIssueQueryDTO query);

        /// <summary>
        /// Makes an eligible member the head of a family of the parish.
        /// </summary>
        /// <param name="input">The family, the new head, the effective date and the reason.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> ChangeHeadAsync(FamilyHeadChangeDTO input);
    }
}
