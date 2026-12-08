namespace CatholicConnect.EDCommon.Infrastructure.Models.Input.CfrSync
{
    /// <summary>
    /// Input DTO naming the organisation a CFR sync call is about (the SuperAdmin edits any organisation). Bound from the query string of GetCfrSyncStatus.
    /// </summary>
    public class CfrOrganizationDTO
    {
        /// <summary>
        /// Gets or sets the organisation (dbo.Organizations.OrganizationId, positive).
        /// </summary>
        public int OrganizationId { get; set; }
    }

    /// <summary>
    /// Input DTO of the Enable CFR switch. Bound from the JSON body of UpdateCfrEnabled.
    /// </summary>
    public class CfrEnableDTO: CfrOrganizationDTO
    {
        /// <summary>
        /// Gets or sets a value indicating whether CFR is on for the organisation.
        /// </summary>
        public bool IsEnabled { get; set; }

        /// <summary>
        /// Gets or sets the CFR product the switch is for: 1 Event, 2 Donor (the EDApp value); null means both products.
        /// </summary>
        public int? ProductId { get; set; }
    }

    /// <summary>
    /// Input DTO of Sync Users and of the Retry of one row. Bound from the JSON body of RunCfrSync.
    /// </summary>
    public class CfrSyncRunDTO: CfrOrganizationDTO
    {
        /// <summary>
        /// Gets or sets the users to send (positive ids, at most 50), or null or empty for every eligible user that is not synced yet.
        /// </summary>
        public List<int>? UserIds { get; set; }
    }

    /// <summary>
    /// Input DTO of one push run inside the service: the organisation, the users asked for and whether only the primary administrator is sent (Enable CFR).
    /// Never bound from a request.
    /// </summary>
    public class CfrSyncPushDTO: CfrSyncRunDTO
    {
        /// <summary>
        /// Gets or sets a value indicating whether only the primary administrator is sent besides the organisation.
        /// </summary>
        public bool PrimaryOnly { get; set; }
    }

    /// <summary>
    /// Query of the CFR rows list: the organisation, with paging, search and sort of PagedQueryDTO. Bound from the query string of GetCfrSyncList.
    /// </summary>
    public class CfrSyncListQueryDTO: PagedQueryDTO
    {
        /// <summary>
        /// Gets or sets the organisation (dbo.Organizations.OrganizationId, positive).
        /// </summary>
        public int OrganizationId { get; set; }

        /// <summary>
        /// Gets or sets the status tab: only the rows with this status are listed, or null for every row.
        /// </summary>
        public CfrSyncStatusFilter? Status { get; set; }
    }

    /// <summary>
    /// Input DTO of the source read of a push (repository only): the organisation, one user or the primary administrator or the users still to sync.
    /// </summary>
    public class CfrSourceQueryDTO: CfrOrganizationDTO
    {
        /// <summary>
        /// Gets or sets the one user to read, or null.
        /// </summary>
        public int? UserId { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether only the primary administrator is read.
        /// </summary>
        public bool PrimaryOnly { get; set; }

        /// <summary>
        /// Gets or sets the most users returned.
        /// </summary>
        public int BatchSize { get; set; }
    }

    /// <summary>
    /// Input DTO of one audit row (repository only). The organisation is the inherited OrganizationId.
    /// </summary>
    public class CfrAuditDTO: CfrOrganizationDTO
    {
        /// <summary>
        /// Gets or sets the run the push belongs to.
        /// </summary>
        public Guid RunId { get; set; }

        /// <summary>
        /// Gets or sets the kind of row: Organization or User.
        /// </summary>
        public string EntityType { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the identifier of the pushed row (the organisation id or the user id).
        /// </summary>
        public string Identifier { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the name shown for the row.
        /// </summary>
        public string? DisplayName { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether CFR.Sync accepted the push.
        /// </summary>
        public bool Success { get; set; }

        /// <summary>
        /// Gets or sets the outcome CFR.Sync reported (Created or Updated), or null.
        /// </summary>
        public string? Outcome { get; set; }

        /// <summary>
        /// Gets or sets the reason of a refused push, or null.
        /// </summary>
        public string? ErrorMessage { get; set; }

        /// <summary>
        /// Gets or sets the CFR product the push went to: 1 Event, 2 Donor (the EDApp value; dbo.CfrSyncAudit.ProductId, script Optionccom_ed/079).
        /// </summary>
        public int ProductId { get; set; }
    }
}
