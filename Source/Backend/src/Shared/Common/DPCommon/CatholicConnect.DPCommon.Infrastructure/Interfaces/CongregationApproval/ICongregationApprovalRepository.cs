namespace CatholicConnect.DPCommon.Infrastructure.Interfaces.CongregationApproval
{
    /// <summary>
    /// Data access contract of the Diocese Approvals inbox and the read-only switch (phase RC8, decisions RC19 and RC20). Every call is scoped by the signed-in user's
    /// diocese (UserContextData) and the type of the calling menu.
    /// </summary>
    public interface ICongregationApprovalRepository
    {
        /// <summary>
        /// Reads one page of the inbox items.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="query">The presence, paging, search, sort and filters.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<CongregationApprovalListResult>> GetListAsync(CongregationType type, CongregationApprovalQueryDTO query);

        /// <summary>
        /// Reads one item of the inbox.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="item">The item kind and row.</param>
        /// <returns>The item, or null when not found.</returns>
        Task<CongregationApprovalResult?> GetAsync(CongregationType type, CongregationApprovalItemDTO item);

        /// <summary>
        /// Approves or declines a Pending item.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The item and the note.</param>
        /// <param name="approve">True to approve, false to decline.</param>
        /// <returns>The procedure outcome (1 done, 0 not found, -1 not pending, -2 note missing).</returns>
        Task<int> DecideAsync(CongregationType type, CongregationApprovalDecisionDTO input, bool approve);

        /// <summary>
        /// Reads the number of Pending items of every presence of the type in the diocese that has any.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <returns>One row per presence with pending items.</returns>
        Task<IReadOnlyList<CongregationPendingCountResult>> GetPendingCountsAsync(CongregationType type);

        /// <summary>
        /// Reads whether the presence of a record is managed by its congregation in the portal (the read-only switch).
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="kind">The kind of the record.</param>
        /// <param name="id">The record.</param>
        /// <returns>The presence of the record (null when not found) and the switch.</returns>
        Task<CongregationPortalManagedResult> GetPortalManagedAsync(CongregationType type, CongregationPortalItemKind kind, int id);
    }
}
