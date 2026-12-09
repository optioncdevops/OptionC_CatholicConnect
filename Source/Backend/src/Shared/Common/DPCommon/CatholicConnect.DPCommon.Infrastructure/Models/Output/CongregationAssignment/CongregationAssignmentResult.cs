namespace CatholicConnect.DPCommon.Infrastructure.Models.Output.CongregationAssignment
{
    /// <summary>
    /// The columns every assignment output shows (dbo.usp_CongregationAssignment_Manage ActionIds 5 and 6): the assignment, its member and presence, the kind and its target
    /// (the ids, the display name and detail), the role, the dates and the status derived on read.
    /// </summary>
    public class CongregationAssignmentBaseResult
    {
        /// <summary>Gets or sets the assignment identifier (dbo.CongregationAssignment.Id).</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the member.</summary>
        public int MemberId { get; set; }

        /// <summary>Gets or sets the presence of the member.</summary>
        public int PresenceId { get; set; }

        /// <summary>Gets or sets the member's first name.</summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>Gets or sets the member's last name.</summary>
        public string LastName { get; set; } = string.Empty;

        /// <summary>Gets or sets the kind (1 to 6).</summary>
        public byte AssignmentKind { get; set; }

        /// <summary>Gets or sets the house (kind 1), or null.</summary>
        public int? HouseId { get; set; }

        /// <summary>Gets or sets the institution of the register (kind 2), or null.</summary>
        public int? InstitutionId { get; set; }

        /// <summary>Gets or sets the job role of that institution (kind 2), or null.</summary>
        public int? InstitutionJobRoleId { get; set; }

        /// <summary>Gets or sets the parish (kind 4), or null.</summary>
        public int? ParishId { get; set; }

        /// <summary>Gets or sets the place name (kinds 5 and 6), or null.</summary>
        public string? PlaceName { get; set; }

        /// <summary>Gets or sets the city of the place (kinds 5 and 6), or null.</summary>
        public string? PlaceCity { get; set; }

        /// <summary>Gets or sets the country of the place (kind 6), or null.</summary>
        public int? PlaceCountryId { get; set; }

        /// <summary>Gets or sets the country name, or null.</summary>
        public string? PlaceCountryName { get; set; }

        /// <summary>Gets or sets the display name of the target (the house, institution, parish or place name).</summary>
        public string? TargetName { get; set; }

        /// <summary>Gets or sets the detail of the target (the house or parish city, the type and city of an institution, the city of a place), or null.</summary>
        public string? TargetDetail { get; set; }

        /// <summary>Gets or sets the role (for kind 2 the Ministry role derived from the job role).</summary>
        public int RoleId { get; set; }

        /// <summary>Gets or sets the role name (for kind 2 the job role's name).</summary>
        public string RoleName { get; set; } = string.Empty;

        /// <summary>Gets or sets the note of the role, or null.</summary>
        public string? RoleNote { get; set; }

        /// <summary>Gets or sets whether the assignment is temporary.</summary>
        public bool IsTemporary { get; set; }

        /// <summary>Gets or sets the expected end, or null.</summary>
        public DateTime? ExpectedEndDate { get; set; }

        /// <summary>Gets or sets the start date.</summary>
        public DateTime StartDate { get; set; }

        /// <summary>Gets or sets the end date, or null for a current assignment.</summary>
        public DateTime? EndDate { get; set; }

        /// <summary>Gets or sets the notes, or null.</summary>
        public string? Notes { get; set; }

        /// <summary>Gets or sets the derived status (CongregationAssignmentStatus: 1 Current, 2 Ending Soon, 3 Overdue, 4 Ended).</summary>
        public byte AssignmentStatus { get; set; }

        /// <summary>Gets or sets the approval status of a portal proposal (RC7 / RC8: 1 Pending, 2 Approved, 3 Declined), or null when no approval is needed (script 376).</summary>
        public byte? ApprovalStatus { get; set; }

        /// <summary>Gets or sets the diocese's note of the decision, or null.</summary>
        public string? ApprovalNote { get; set; }
    }

    /// <summary>
    /// One row of the Assignments tabs (result 1 of ActionId 6), its own row type next to the detail (backend Dapper pitfall).
    /// </summary>
    public class CongregationAssignmentListResult: CongregationAssignmentBaseResult
    {
    }

    /// <summary>
    /// One assignment (ActionId 5): the Edit Assignment dialog.
    /// </summary>
    public class CongregationAssignmentDetailResult: CongregationAssignmentBaseResult
    {
    }

    /// <summary>
    /// One target of the assignment dialog (result 1 of ActionId 7): a house, an institution or a parish, with a detail (the city, or the type and city).
    /// </summary>
    public class CongregationAssignmentTargetResult
    {
        /// <summary>Gets or sets the identifier of the house, institution or parish.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the detail, or null.</summary>
        public string? Detail { get; set; }
    }

    /// <summary>
    /// The options of the assignment dialog for one kind (ActionId 7): the targets, the roles of the kind and, for kind 6, the countries.
    /// </summary>
    public class CongregationAssignmentOptionsResult
    {
        /// <summary>Gets or sets the targets of the kind (none for kinds 5 and 6).</summary>
        public IReadOnlyList<CongregationAssignmentTargetResult> Targets { get; set; } = [];

        /// <summary>Gets or sets the active roles of the kind (House roles for kind 1, Ministry roles for kinds 4 to 6; none for kind 2, whose job roles come from ActionId 8).</summary>
        public IReadOnlyList<CongregationLookupOptionResult> Roles { get; set; } = [];

        /// <summary>Gets or sets the active countries (kind 6 only).</summary>
        public IReadOnlyList<CongregationLookupOptionResult> Countries { get; set; } = [];
    }
}
