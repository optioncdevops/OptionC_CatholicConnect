namespace CatholicConnect.ParishAcutis.Infrastructure.Models.Input.CfrSync
{
    /// <summary>
    /// Query DTO of the CFR sync list: paging, search and sort of PagedQueryDTO plus an entity type and a status filter. Bound from the query string of CfrSyncController.GetCfrSyncList.
    /// </summary>
    public class CfrSyncQueryDTO: PagedQueryDTO
    {
        /// <summary>
        /// Gets or sets the entity type to list (Diocese, Parish, Mission, User), or null for all.
        /// </summary>
        public CfrSyncEntityType? EntityType { get; set; }

        /// <summary>
        /// Gets or sets the status to list (Synced, Failed, Skipped, NotSynced), or null for all.
        /// </summary>
        public CfrSyncStatus? Status { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether only the organizations (dioceses, parishes, missions) are listed: the Enable page.
        /// </summary>
        public bool OrganizationsOnly { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether only the users are listed: the Sync Users page.
        /// </summary>
        public bool UsersOnly { get; set; }

        /// <summary>
        /// Gets or sets the diocese, or the parish (its missions included), whose rows are listed; null lists every organization.
        /// </summary>
        public int? OrganizationId { get; set; }
    }

    /// <summary>
    /// Query DTO of the CFR sync history: paging, search and sort of PagedQueryDTO plus an optional entity type, status (Synced, Failed or Skipped) and run. Bound from the query string of CfrSyncController.GetCfrSyncHistory.
    /// </summary>
    public class CfrSyncHistoryQueryDTO: PagedQueryDTO
    {
        /// <summary>
        /// Gets or sets the entity type to list, or null for every type of the page.
        /// </summary>
        public CfrSyncEntityType? EntityType { get; set; }

        /// <summary>
        /// Gets or sets the status of the push to list (Synced, Failed or Skipped), or null for all.
        /// </summary>
        public CfrSyncStatus? Status { get; set; }

        /// <summary>
        /// Gets or sets the run whose pushes are listed, or null for every run.
        /// </summary>
        public Guid? RunId { get; set; }
    }

    /// <summary>
    /// One entity: its type and its Catholic Connect id. The narrowest base of the retry and audit requests.
    /// </summary>
    public class CfrSyncEntityDTO
    {
        /// <summary>
        /// Gets or sets the entity type (Diocese, Parish, Mission, User).
        /// </summary>
        public CfrSyncEntityType EntityType { get; set; }

        /// <summary>
        /// Gets or sets the Catholic Connect id of the entity (dbo.Diocese.Id, dbo.Parish.Id or dbo.UserDetails.Id).
        /// </summary>
        public int EntityId { get; set; }
    }

    /// <summary>
    /// The entity whose audit history is read. Bound from the query string of CfrSyncController.GetCfrSyncAudit.
    /// </summary>
    public class CfrSyncAuditQueryDTO: CfrSyncEntityDTO
    {
    }

    /// <summary>
    /// Input DTO to push one entity again. Bound from the JSON body of CfrSyncController.RetryCfrSyncRow. The caller is never part of the request (it is the signed-in user).
    /// </summary>
    public class CfrSyncRetryDTO: CfrSyncEntityDTO
    {
    }

    /// <summary>
    /// Input DTO of one bounded batch of the CFR sync. Bound from the JSON body of CfrSyncController.RunCfrSync. The page calls again with the cursor and the run id of the
    /// previous answer until nothing remains. The caller is never part of the request (it is the signed-in user).
    /// </summary>
    public class CfrSyncRunDTO
    {
        /// <summary>
        /// Gets or sets what to push inside the kind of the endpoint: All, One (the diocese or parish of EntityId) or FailedOnly (Row is refused).
        /// </summary>
        public CfrSyncScope Scope { get; set; }

        /// <summary>
        /// Gets or sets the diocese or parish the scope names; required for the scope One (the diocese of the Diocese page, the parish or mission parish of the Parish page), ignored otherwise.
        /// </summary>
        public int? EntityId { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the users are pushed too; false pushes only the organisations.
        /// </summary>
        public bool IncludeUsers { get; set; } = true;

        /// <summary>
        /// Gets or sets a value indicating whether only the users are pushed (the "Sync Users" button): their organisations are not pushed, and a user whose organisation failed in its last push is skipped.
        /// </summary>
        public bool UsersOnly { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether only the rows CFR does not hold yet are pushed (never pushed, failed or skipped in their latest push): the "Sync Again" button. Rows already synced are left out.
        /// </summary>
        public bool PendingOnly { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether to only build and check every payload and report what would be sent: CFR is not called and no audit row is written.
        /// </summary>
        public bool DryRun { get; set; }

        /// <summary>
        /// Gets or sets the run the batch belongs to (the run id of the previous answer), or null to start a new run; it groups the audit rows of one loop.
        /// </summary>
        public Guid? RunId { get; set; }

        /// <summary>
        /// Gets or sets the cursor of the previous answer (its next cursor), or null to start from the first row.
        /// </summary>
        public string? Cursor { get; set; }
    }

    /// <summary>
    /// Input DTO of the repository read of the next source rows (ParishAcutis.usp_CfrSync_Manage ActionId 3): built by the service from a run or a retry request.
    /// </summary>
    public class CfrSyncSourceQueryDTO
    {
        /// <summary>
        /// Gets or sets the kind of page the read is for (it also selects the push stages).
        /// </summary>
        public CfrSyncKind Kind { get; set; }

        /// <summary>
        /// Gets or sets the scope of the read.
        /// </summary>
        public CfrSyncScope Scope { get; set; }

        /// <summary>
        /// Gets or sets the entity type of the scope Row.
        /// </summary>
        public CfrSyncEntityType? EntityType { get; set; }

        /// <summary>
        /// Gets or sets the diocese, the parish or the entity the scope names.
        /// </summary>
        public int? EntityId { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the administrators are read too.
        /// </summary>
        public bool IncludeUsers { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether only the user stages are read.
        /// </summary>
        public bool UsersOnly { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether only the rows whose latest real push did not succeed are read.
        /// </summary>
        public bool PendingOnly { get; set; }

        /// <summary>
        /// Gets or sets the most rows to read.
        /// </summary>
        public int BatchSize { get; set; }

        /// <summary>
        /// Gets or sets the stage of the last row of the previous batch, or null to start from the first row.
        /// </summary>
        public int? AfterStage { get; set; }

        /// <summary>
        /// Gets or sets the organisation id of the last row of the previous batch.
        /// </summary>
        public int? AfterOrgId { get; set; }

        /// <summary>
        /// Gets or sets the entity id of the last row of the previous batch.
        /// </summary>
        public int? AfterEntityId { get; set; }
    }

    /// <summary>
    /// One audit row to write (ParishAcutis.usp_CfrSync_Manage ActionId 4). It never holds a password. The user who triggered the run is the signed-in user, stamped by the repository.
    /// </summary>
    public class CfrAuditDTO
    {
        /// <summary>
        /// Gets or sets the run the row belongs to.
        /// </summary>
        public Guid RunId { get; set; }

        /// <summary>
        /// Gets or sets the entity type.
        /// </summary>
        public CfrSyncEntityType EntityType { get; set; }

        /// <summary>
        /// Gets or sets the Catholic Connect id of the entity.
        /// </summary>
        public int EntityId { get; set; }

        /// <summary>
        /// Gets or sets the diocese the entity belongs to, or null.
        /// </summary>
        public int? ParentDioceseId { get; set; }

        /// <summary>
        /// Gets or sets the identifier of the row: the id as text, or "diocese:{id}" / "parish:{id}" for an administrator.
        /// </summary>
        public string Identifier { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the name shown for the row, or null.
        /// </summary>
        public string? DisplayName { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether CFR accepted the push.
        /// </summary>
        public bool Success { get; set; }

        /// <summary>
        /// Gets or sets the outcome CFR reported (Created, Updated, NoChange), or Skipped, or null.
        /// </summary>
        public string? Outcome { get; set; }

        /// <summary>
        /// Gets or sets the CFR error code of a refused push, or null.
        /// </summary>
        public string? ErrorCode { get; set; }

        /// <summary>
        /// Gets or sets the reason of a failed or skipped row, or null.
        /// </summary>
        public string? ErrorMessage { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the row records a dry run.
        /// </summary>
        public bool DryRun { get; set; }
    }
}
