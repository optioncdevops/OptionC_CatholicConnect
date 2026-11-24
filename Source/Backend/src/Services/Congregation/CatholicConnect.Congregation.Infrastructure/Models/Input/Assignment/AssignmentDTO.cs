namespace CatholicConnect.Congregation.Infrastructure.Models.Input.Assignment
{
    /// <summary>
    /// The query of Assignment/GetAssignments: the assignments of one member or of the presences in scope, with the kind, status and approval filters.
    /// </summary>
    public class AssignmentQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the presence, or null for every presence in scope.</summary>
        public int? PresenceId { get; set; }

        /// <summary>Gets or sets the member, or null for every member.</summary>
        public int? MemberId { get; set; }

        /// <summary>Gets or sets the kind filter (1 to 6), or null for all.</summary>
        public byte? AssignmentKind { get; set; }

        /// <summary>Gets or sets the status filter (1 Current, 2 Ending Soon, 3 Overdue, 4 Ended), or null for all.</summary>
        public byte? Status { get; set; }

        /// <summary>Gets or sets the approval filter (1 Pending, 2 Approved, 3 Declined), or null for all.</summary>
        public byte? ApprovalStatus { get; set; }
    }
}
