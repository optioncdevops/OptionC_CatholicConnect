namespace CatholicConnect.DPCommon.Infrastructure.Models.Input.CongregationAssignment
{
    /// <summary>
    /// The fields of the assignment dialog (decision RC7) shared by the add and the edit DTO: the kind, the target columns of the kind (only those of the chosen kind are
    /// sent), the role and its note, the temporary flag with its expected end, the start date and the notes.
    /// </summary>
    public class CongregationAssignmentFieldsDTO
    {
        /// <summary>Gets or sets the kind (CongregationAssignmentKind): 1 Residence, 2 Congregation Work, 3 Parish Institution, 4 Parish Ministry, 5 Diocesan Institution Or Office, 6 Other / External.</summary>
        public byte AssignmentKind { get; set; }

        /// <summary>Gets or sets the house of the member's presence (kind 1), or null.</summary>
        public int? HouseId { get; set; }

        /// <summary>Gets or sets the congregation work (kind 2, dbo.CongregationWork.Id of any congregation in the diocese), or null.</summary>
        public int? WorkId { get; set; }

        /// <summary>Gets or sets the parish institution (kind 3, Parish.Institution.Id), or null.</summary>
        public int? ParishInstitutionId { get; set; }

        /// <summary>Gets or sets the parish (kind 4), or null.</summary>
        public int? ParishId { get; set; }

        /// <summary>Gets or sets the place name (kinds 5 and 6), or null.</summary>
        public string? PlaceName { get; set; }

        /// <summary>Gets or sets the city of the place (kinds 5 and 6), or null.</summary>
        public string? PlaceCity { get; set; }

        /// <summary>Gets or sets the country of the place (kind 6), or null.</summary>
        public int? PlaceCountryId { get; set; }

        /// <summary>Gets or sets the role (dbo.CongregationRole.Id): a House role for kind 1, a Ministry role otherwise.</summary>
        public int RoleId { get; set; }

        /// <summary>Gets or sets the note of the role (required for the role Other), or null.</summary>
        public string? RoleNote { get; set; }

        /// <summary>Gets or sets whether the assignment is temporary.</summary>
        public bool IsTemporary { get; set; }

        /// <summary>Gets or sets the expected end of a temporary assignment, or null; not before the start date.</summary>
        public DateTime? ExpectedEndDate { get; set; }

        /// <summary>Gets or sets the start date.</summary>
        public DateTime? StartDate { get; set; }

        /// <summary>Gets or sets plain-text notes, or null.</summary>
        public string? Notes { get; set; }
    }

    /// <summary>
    /// Input DTO of the Add Assignment dialog: the member and the assignment fields. Bound from the JSON body of {Men|Women}CongregationAssignmentController.SaveAssignment.
    /// </summary>
    public class CongregationAssignmentDTO: CongregationAssignmentFieldsDTO
    {
        /// <summary>Gets or sets the member (dbo.CongregationMember.Id) of a presence of the diocese and type.</summary>
        public int MemberId { get; set; }
    }

    /// <summary>
    /// Input DTO of the Edit Assignment dialog: the assignment and its fields (the member never changes). Bound from the JSON body of
    /// {Men|Women}CongregationAssignmentController.UpdateAssignment.
    /// </summary>
    public class CongregationAssignmentUpdateDTO: CongregationAssignmentFieldsDTO
    {
        /// <summary>Gets or sets the assignment identifier (dbo.CongregationAssignment.Id).</summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Input DTO of the End Assignment dialog: the assignment and its end date. Bound from the JSON body of {Men|Women}CongregationAssignmentController.EndAssignment.
    /// </summary>
    public class CongregationAssignmentEndDTO
    {
        /// <summary>Gets or sets the assignment identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the end date; not in the future, not before the start date.</summary>
        public DateTime? EndDate { get; set; }
    }

    /// <summary>
    /// Query of the Assignments tabs: the presence (Congregation Details) or the member (Member Details), the shared paging, search (prefix of the member's first or last
    /// name or of the place) and sort (member, kind, place, role, startDate, expectedEndDate, endDate, status), and the optional kind and status (1 Current, 2 Ending In 30
    /// Days, 3 Overdue, 4 Ended) filters. Bound from the query string of {Men|Women}CongregationAssignmentController.GetAssignments.
    /// </summary>
    public class CongregationAssignmentQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the presence whose members' assignments are listed, or null when a member is given.</summary>
        public int? PresenceId { get; set; }

        /// <summary>Gets or sets the member whose assignments are listed, or null when a presence is given.</summary>
        public int? MemberId { get; set; }

        /// <summary>Gets or sets the kind filter (1 to 6), or null for every kind.</summary>
        public byte? AssignmentKind { get; set; }

        /// <summary>Gets or sets the status filter (CongregationAssignmentStatus), or null for every assignment.</summary>
        public byte? Status { get; set; }
    }

    /// <summary>
    /// Query of the target select of the assignment dialog: the presence (its houses for kind 1, and the scope), the kind and the prefix of the parish institution or parish
    /// name. Bound from the query string of {Men|Women}CongregationAssignmentController.GetTargetOptions.
    /// </summary>
    public class CongregationAssignmentTargetQueryDTO
    {
        /// <summary>Gets or sets the presence of the member.</summary>
        public int PresenceId { get; set; }

        /// <summary>Gets or sets the kind whose targets and roles are offered (1 to 6).</summary>
        public byte AssignmentKind { get; set; }

        /// <summary>Gets or sets the prefix of the work, parish institution or parish name (kinds 2, 3 and 4), or null for the first rows by name.</summary>
        public string? Search { get; set; }
    }
}
