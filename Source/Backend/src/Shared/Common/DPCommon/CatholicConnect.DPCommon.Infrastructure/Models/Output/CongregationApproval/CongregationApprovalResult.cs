namespace CatholicConnect.DPCommon.Infrastructure.Models.Output.CongregationApproval
{
    /// <summary>
    /// One row of the Approvals inbox (result 1 of dbo.usp_CongregationApproval_Manage ActionId 1): what was proposed, by which congregation, for which member and place,
    /// and the decision so far.
    /// </summary>
    public class CongregationApprovalListResult
    {
        /// <summary>Gets or sets the item kind (1 Assignment, 2 Parish Link).</summary>
        public byte ItemKind { get; set; }

        /// <summary>Gets or sets the row (dbo.CongregationAssignment.Id or dbo.CongregationParish.Id).</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the presence of the item.</summary>
        public int PresenceId { get; set; }

        /// <summary>Gets or sets the congregation name.</summary>
        public string CongregationName { get; set; } = string.Empty;

        /// <summary>Gets or sets the congregation abbreviation, or null.</summary>
        public string? CongregationAbbreviation { get; set; }

        /// <summary>Gets or sets the member of an assignment, or null for a parish link.</summary>
        public int? MemberId { get; set; }

        /// <summary>Gets or sets the member's first name, or null for a parish link.</summary>
        public string? FirstName { get; set; }

        /// <summary>Gets or sets the member's last name, or null for a parish link.</summary>
        public string? LastName { get; set; }

        /// <summary>Gets or sets the assignment kind (3, 4 or 5), or null for a parish link.</summary>
        public byte? AssignmentKind { get; set; }

        /// <summary>Gets or sets the link kind (1 Serves In, 2 Entrusted), or null for an assignment.</summary>
        public byte? LinkKind { get; set; }

        /// <summary>Gets or sets the place: the institution, the parish or the office name.</summary>
        public string? PlaceName { get; set; }

        /// <summary>Gets or sets the detail of the place: the parish of an institution, the city of a parish or an office.</summary>
        public string? PlaceDetail { get; set; }

        /// <summary>Gets or sets the ministry role of an assignment, or null.</summary>
        public string? RoleName { get; set; }

        /// <summary>Gets or sets the start date of the assignment or the link.</summary>
        public DateTime? StartDate { get; set; }

        /// <summary>Gets or sets when the item was proposed (UTC).</summary>
        public DateTime ProposedOn { get; set; }

        /// <summary>Gets or sets the approval status (1 Pending, 2 Approved, 3 Declined).</summary>
        public byte ApprovalStatus { get; set; }

        /// <summary>Gets or sets the note of the decision, or null.</summary>
        public string? ApprovalNote { get; set; }

        /// <summary>Gets or sets when the decision was taken (UTC), or null while pending.</summary>
        public DateTime? ApprovedAt { get; set; }

        /// <summary>Gets or sets the name of the diocese user who decided, or null.</summary>
        public string? ApprovedByName { get; set; }
    }

    /// <summary>
    /// One item of the Approvals inbox with the columns of the decision dialog (dbo.usp_CongregationApproval_Manage ActionId 2): the list columns plus the role note,
    /// the temporary flag and dates, the end date, the agreement date of a link and the notes. A separate class from the list row (Dapper gotcha in the Diocese notes).
    /// </summary>
    public class CongregationApprovalResult: CongregationApprovalListResult
    {
        /// <summary>Gets or sets the note of the role Other, or null.</summary>
        public string? RoleNote { get; set; }

        /// <summary>Gets or sets whether the assignment is temporary, or null for a link.</summary>
        public bool? IsTemporary { get; set; }

        /// <summary>Gets or sets the expected end of a temporary assignment, or null.</summary>
        public DateTime? ExpectedEndDate { get; set; }

        /// <summary>Gets or sets the end date of the assignment or the link, or null.</summary>
        public DateTime? EndDate { get; set; }

        /// <summary>Gets or sets the agreement end of an Entrusted link, or null.</summary>
        public DateTime? AgreementValidTo { get; set; }

        /// <summary>Gets or sets the notes of the item, or null.</summary>
        public string? Notes { get; set; }
    }

    /// <summary>
    /// The pending items of one presence (dbo.usp_CongregationApproval_Manage ActionId 5): the Pending column of the congregation lists.
    /// </summary>
    public class CongregationPendingCountResult
    {
        /// <summary>Gets or sets the presence.</summary>
        public int PresenceId { get; set; }

        /// <summary>Gets or sets the number of Pending items of the presence.</summary>
        public int PendingCount { get; set; }
    }

    /// <summary>
    /// The read-only switch of a presence (dbo.usp_CongregationPresence_PortalManaged, decision RC20).
    /// </summary>
    public class CongregationPortalManagedResult
    {
        /// <summary>Gets or sets the presence of the item, or null when the item is not found in the diocese and type.</summary>
        public int? PresenceId { get; set; }

        /// <summary>Gets or sets whether an active portal user of the congregation covers the presence (the Diocese side then only reads its records).</summary>
        public bool IsPortalManaged { get; set; }
    }
}
