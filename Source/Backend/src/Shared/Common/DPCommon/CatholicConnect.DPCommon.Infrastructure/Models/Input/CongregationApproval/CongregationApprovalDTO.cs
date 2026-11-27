namespace CatholicConnect.DPCommon.Infrastructure.Models.Input.CongregationApproval
{
    /// <summary>
    /// Query of the Approvals inbox (the Approvals tab of Congregation Details and the Approvals list of both menus): the optional presence, the shared paging, search
    /// (prefix of the member's first or last name, the congregation name or abbreviation, or the place name) and sort (kind, congregation, member, place, proposedOn,
    /// startDate, status; default pending first, newest first), and the optional item kind, approval status and assignment kind filters. Bound from the query string of
    /// {Men|Women}CongregationApprovalController.GetApprovals.
    /// </summary>
    public class CongregationApprovalQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the presence whose items are listed, or null for every congregation of the type in the diocese.</summary>
        public int? PresenceId { get; set; }

        /// <summary>Gets or sets the item kind filter (1 Assignment, 2 Parish Link), or null for both.</summary>
        public byte? ItemKind { get; set; }

        /// <summary>Gets or sets the approval status filter (1 Pending, 2 Approved, 3 Declined), or null for every status.</summary>
        public byte? ApprovalStatus { get; set; }

        /// <summary>Gets or sets the assignment kind filter (3 Parish Institution, 4 Parish Ministry, 5 Diocesan Institution Or Office), or null; leaves the parish links out.</summary>
        public byte? AssignmentKind { get; set; }
    }

    /// <summary>
    /// One item of the Approvals inbox: its kind and its row. Bound from the query string of {Men|Women}CongregationApprovalController.GetApproval.
    /// </summary>
    public class CongregationApprovalItemDTO
    {
        /// <summary>Gets or sets the item kind (1 Assignment, 2 Parish Link).</summary>
        public byte ItemKind { get; set; }

        /// <summary>Gets or sets the row (dbo.CongregationAssignment.Id or dbo.CongregationParish.Id).</summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Input DTO of the Approve and Decline dialogs: the item and the note (optional to approve, required to decline). Bound from the JSON body of
    /// {Men|Women}CongregationApprovalController.ApproveItem and DeclineItem.
    /// </summary>
    public class CongregationApprovalDecisionDTO: CongregationApprovalItemDTO
    {
        /// <summary>Gets or sets the plain-text note of the decision, or null (approve only).</summary>
        public string? ApprovalNote { get; set; }
    }

    /// <summary>
    /// Input DTO of the Decline dialog: the item and the note, required. A type of its own so that its validator (the note is required) runs only on
    /// {Men|Women}CongregationApprovalController.DeclineItem.
    /// </summary>
    public class CongregationApprovalDeclineDTO: CongregationApprovalDecisionDTO
    {
    }

    /// <summary>
    /// Query of the read-only switch (decision RC20): the presence whose houses, members, formation, assignments, absences and works the congregation may manage in its
    /// portal. Bound from the query string of {Men|Women}CongregationApprovalController.GetPortalManaged.
    /// </summary>
    public class CongregationPortalManagedQueryDTO
    {
        /// <summary>Gets or sets the presence (dbo.CongregationPresence.Id) of the diocese and type.</summary>
        public int PresenceId { get; set; }
    }
}
