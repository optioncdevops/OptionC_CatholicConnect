namespace CatholicConnect.DPCommon.Application.Contracts.CongregationApproval
{
    /// <summary>
    /// Business contract of the Diocese Approvals inbox and the read-only switch (phase RC8, decisions RC19 and RC20), shared by the Men and Women controllers of the
    /// Diocese API. The diocese and the user come from the token, the type from the calling controller.
    /// </summary>
    public interface ICongregationApprovalService
    {
        /// <summary>
        /// Returns one page of the inbox items.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="query">The presence, paging, search, sort and filters.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetListAsync(CongregationType type, CongregationApprovalQueryDTO query);

        /// <summary>
        /// Returns one inbox item.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="item">The item kind and row.</param>
        /// <returns>ResultArgs containing the item.</returns>
        Task<ResultArgs> GetAsync(CongregationType type, CongregationApprovalItemDTO item);

        /// <summary>
        /// Approves a Pending item.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The item and the optional note.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> ApproveAsync(CongregationType type, CongregationApprovalDecisionDTO input);

        /// <summary>
        /// Declines a Pending item with a note.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The item and the note.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeclineAsync(CongregationType type, CongregationApprovalDecisionDTO input);

        /// <summary>
        /// Returns the number of Pending items of every presence of the type that has any.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <returns>ResultArgs containing the counts.</returns>
        Task<ResultArgs> GetPendingCountsAsync(CongregationType type);

        /// <summary>
        /// Returns whether the congregation manages the records of a presence in its portal (the read-only switch).
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="presenceId">The presence.</param>
        /// <returns>ResultArgs containing the switch.</returns>
        Task<ResultArgs> GetPortalManagedAsync(CongregationType type, int presenceId);
    }

    /// <summary>
    /// The read-only switch the DPCommon services of houses, members, assignments, absences and works ask before every write (decision RC20).
    /// </summary>
    public interface ICongregationPortalGuard
    {
        /// <summary>
        /// Tells whether the presence of a record is managed by its congregation in the portal.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="kind">The kind of the record.</param>
        /// <param name="id">The record (for an insert: the presence or the member it goes under).</param>
        /// <returns>True when the Diocese side may only read the record.</returns>
        Task<bool> IsPortalManagedAsync(CongregationType type, CongregationPortalItemKind kind, int id);
    }
}
