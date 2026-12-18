namespace CatholicConnect.ParishAcutis.Infrastructure.Interfaces.CfrSync
{
    /// <summary>
    /// Repository interface for the CFR sync of the ParishAcutis microservice.
    /// Repository Responsibility:
    /// - Declares the ParishAcutis.usp_CfrSync_Manage calls used by CfrSyncService and CfrPushService; only Result DTOs leave this layer.
    /// </summary>
    public interface ICfrSyncRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the counts of the entities per entity type.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the overview at the top of the CFR Sync page.
        /// Request Flow: ICfrSyncService.GetCfrSyncStatusAsync() -> ICfrSyncRepository.GetCfrSyncStatusAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The latest non-dry audit row of an entity decides its status; the four entity types are always returned.
        /// Repository Interaction: Runs StoredProcedure.CfrSyncManage with ActionId DefaultNumber.One (status) through IDapperHandler.QueryAsync.
        /// Response Details: One row per entity type: Diocese, Parish, Mission, User.
        /// </remarks>
        /// <param name="kind">The kind of page: only its entity types are counted.</param>
        /// <returns>The counts.</returns>
        Task<List<CfrSyncEntityCountResult>> GetCfrSyncStatusAsync(CfrSyncKind kind);

        /// <summary>
        /// Reads one page of the entities with the status of their latest push.
        /// </summary>
        /// <remarks>
        /// Purpose: The table of the CFR Sync page.
        /// Request Flow: ICfrSyncService.GetCfrSyncListAsync() -> ICfrSyncRepository.GetCfrSyncListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the paging, search, sort and filters as given; the page and the total count are read in one round trip.
        /// Repository Interaction: Runs StoredProcedure.CfrSyncManage with ActionId DefaultNumber.Two (list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of CfrSyncListResult.
        /// </remarks>
        /// <param name="kind">The kind of page: only its entities are listed.</param>
        /// <param name="query">The paging, search, sort and filter values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<CfrSyncListResult>> GetCfrSyncListAsync(CfrSyncKind kind, CfrSyncQueryDTO query);

        /// <summary>
        /// Reads the rows to push next, in the push order, with the password of the user rows.
        /// </summary>
        /// <remarks>
        /// Purpose: One bounded batch of a run, and the rows of a retry.
        /// Request Flow: ICfrSyncService.RunCfrSyncAsync() -> ICfrSyncRepository.GetCfrSyncSourceAsync() -> SQL Server.
        /// Validation Details: None; the service built the query from a validated request.
        /// Business Logic: The cursor and the scope pick the rows; every row carries the remaining count; the password is decrypted in SQL Server and only on user rows.
        /// Repository Interaction: Runs StoredProcedure.CfrSyncManage with ActionId DefaultNumber.Three (source) through IDapperHandler.QueryAsync.
        /// Response Details: At most BatchSize rows; empty when nothing remains.
        /// </remarks>
        /// <param name="query">The scope, the cursor and the batch size.</param>
        /// <returns>The rows.</returns>
        Task<List<CfrSyncSourceResult>> GetCfrSyncSourceAsync(CfrSyncSourceQueryDTO query);

        /// <summary>
        /// Reads the audit history of one entity, newest first.
        /// </summary>
        /// <remarks>
        /// Purpose: The history of a row on the CFR Sync page.
        /// Request Flow: ICfrSyncService.GetCfrSyncAuditAsync() -> ICfrSyncRepository.GetCfrSyncAuditAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: A bounded list of CfrSyncLimits.AuditHistoryMaxRows rows; an administrator row lists every organisation he administers.
        /// Repository Interaction: Runs StoredProcedure.CfrSyncManage with ActionId DefaultNumber.Five (history) through IDapperHandler.QueryAsync.
        /// Response Details: The audit rows; never a password.
        /// </remarks>
        /// <param name="query">The entity type and id.</param>
        /// <returns>The audit rows.</returns>
        Task<List<CfrSyncAuditResult>> GetCfrSyncAuditAsync(CfrSyncAuditQueryDTO query);

        /// <summary>
        /// Reads one page of the history of every real push of the kind, newest first.
        /// </summary>
        /// <remarks>
        /// Purpose: The history page of the CFR Sync page.
        /// Request Flow: ICfrSyncService.GetCfrSyncHistoryAsync() -> ICfrSyncRepository.GetCfrSyncHistoryAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: A dry run is never listed; paging, search, sort and filters happen in SQL and the page and the total count are read in one round trip.
        /// Repository Interaction: Runs StoredProcedure.CfrSyncManage with ActionId DefaultNumber.Six (history page) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of CfrSyncAuditResult; never a password.
        /// </remarks>
        /// <param name="kind">The kind of page: only its entity types are listed.</param>
        /// <param name="query">The paging, search, sort and filter values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<CfrSyncAuditResult>> GetCfrSyncHistoryAsync(CfrSyncKind kind, CfrSyncHistoryQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Writes one audit row.
        /// </summary>
        /// <remarks>
        /// Purpose: Record the result of one push or skip.
        /// Request Flow: ICfrPushService.PushRowAsync() -> ICfrSyncRepository.AddCfrSyncAuditAsync() -> SQL Server.
        /// Validation Details: None; the service cut every text to the column size.
        /// Business Logic: The user who triggered the run is the signed-in user (UserContextData), never a value of the DTO.
        /// Repository Interaction: Runs StoredProcedure.CfrSyncManage with ActionId DefaultNumber.Four (audit) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: The id of the new audit row.
        /// </remarks>
        /// <param name="input">The audit row.</param>
        /// <returns>The id of the new audit row.</returns>
        Task<long> AddCfrSyncAuditAsync(CfrAuditDTO input);

        #endregion POST Methods
    }
}
