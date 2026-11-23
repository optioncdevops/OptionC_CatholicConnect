namespace CatholicConnect.EDCommon.Infrastructure.Interfaces.CfrSync
{
    /// <summary>
    /// Data access contract of the CFR sync shared by the Event and Donor services (dbo.usp_CfrSync_Manage).
    /// Infrastructure Responsibility:
    /// - Reads the flags, counts, list and source data of an organisation, saves the Enable CFR switch and writes the audit rows; only Result DTOs leave this layer.
    /// </summary>
    public interface ICfrSyncRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the CFR sync flags and counts of an organisation and the latest audit rows of the organisation and its primary administrator.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the CFR Sync tab and decide whether a saved user is sent.
        /// Request Flow: ICfrSyncService -> ICfrSyncRepository.GetCfrSyncStatusAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: None.
        /// Repository Interaction: Runs StoredProcedure.CfrSyncManage with ActionId DefaultNumber.One.
        /// Response Details: The overview, or null when the organisation does not exist.
        /// </remarks>
        /// <param name="organizationId">The organisation.</param>
        /// <returns>The overview or null.</returns>
        Task<CfrSyncOverviewResult?> GetCfrSyncStatusAsync(int organizationId);

        /// <summary>
        /// Reads one page of the organisation and its eligible users with the status of each.
        /// </summary>
        /// <remarks>
        /// Purpose: The table of the CFR Sync tab.
        /// Request Flow: ICfrSyncService -> ICfrSyncRepository.GetCfrSyncListAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: None.
        /// Repository Interaction: Runs StoredProcedure.CfrSyncManage with ActionId DefaultNumber.Five.
        /// Response Details: The page with the total count.
        /// </remarks>
        /// <param name="query">The organisation, paging, search and sort.</param>
        /// <returns>The page.</returns>
        Task<PagedResult<CfrSyncListRowResult>> GetCfrSyncListAsync(CfrSyncListQueryDTO query);

        /// <summary>
        /// Reads the organisation row and the users a push sends.
        /// </summary>
        /// <remarks>
        /// Purpose: Build the CFR.Sync requests.
        /// Request Flow: ICfrSyncService -> ICfrSyncRepository.GetCfrSyncSourceAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: None.
        /// Repository Interaction: Runs StoredProcedure.CfrSyncManage with ActionId DefaultNumber.Three.
        /// Response Details: The organisation (null when it does not exist) and the users.
        /// </remarks>
        /// <param name="query">The organisation and which users to read.</param>
        /// <returns>The source data.</returns>
        Task<CfrSyncSourceResult> GetCfrSyncSourceAsync(CfrSourceQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Writes one audit row of a push.
        /// </summary>
        /// <remarks>
        /// Purpose: Record the outcome of a push to CFR.Sync.
        /// Request Flow: ICfrSyncService -> ICfrSyncRepository.AddCfrAuditAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: None.
        /// Repository Interaction: Runs StoredProcedure.CfrSyncManage with ActionId DefaultNumber.Four.
        /// Response Details: The outcome row.
        /// </remarks>
        /// <param name="input">The audit row.</param>
        /// <returns>The outcome row.</returns>
        Task<CfrSyncSaveResult> AddCfrAuditAsync(CfrAuditDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Saves the Enable CFR switch of an organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The Enable CFR switch.
        /// Request Flow: ICfrSyncService -> ICfrSyncRepository.UpdateCfrEnabledAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Turning it off is ignored by the procedure once the organisation is migrated.
        /// Repository Interaction: Runs StoredProcedure.CfrSyncManage with ActionId DefaultNumber.Two; the signed-in user comes from UserContextData.
        /// Response Details: The outcome row: 1 or -1 when the organisation does not exist.
        /// </remarks>
        /// <param name="input">The organisation and the switch.</param>
        /// <returns>The outcome row.</returns>
        Task<CfrSyncSaveResult> UpdateCfrEnabledAsync(CfrEnableDTO input);

        #endregion PUT Methods
    }
}
