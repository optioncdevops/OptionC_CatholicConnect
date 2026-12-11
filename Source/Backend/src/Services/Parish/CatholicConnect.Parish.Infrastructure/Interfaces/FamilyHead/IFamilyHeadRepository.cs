namespace CatholicConnect.Parish.Infrastructure.Interfaces.FamilyHead
{
    /// <summary>
    /// Data access of the Head of Family of the signed-in user's parish: the eligible members, the change, the history and the correction report.
    /// </summary>
    public interface IFamilyHeadRepository
    {
        /// <summary>
        /// Reads the members of a family of the parish who may become its head.
        /// </summary>
        /// <param name="familyId">The family identifier.</param>
        /// <returns>The eligible members, the current head flagged.</returns>
        Task<List<FamilyHeadCandidateResult>> GetCandidatesAsync(int familyId);

        /// <summary>
        /// Reads the head changes of a family of the parish, latest first.
        /// </summary>
        /// <param name="familyId">The family identifier.</param>
        /// <returns>The head changes.</returns>
        Task<List<FamilyHeadHistoryResult>> GetHistoryAsync(int familyId);

        /// <summary>
        /// Reads one page of the families of the parish whose head is not valid, with the total count.
        /// </summary>
        /// <param name="query">The paging, search, sort and issue filter.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<FamilyHeadIssueResult>> GetIssuesAsync(FamilyHeadIssueQueryDTO query);

        /// <summary>
        /// Makes an eligible member the head of a family of the parish in one transaction (history and notifications included).
        /// </summary>
        /// <param name="input">The family, the new head, the effective date and the reason.</param>
        /// <returns>The outcome of the change.</returns>
        Task<FamilyHeadSaveResult> ChangeHeadAsync(FamilyHeadChangeDTO input);
    }
}
