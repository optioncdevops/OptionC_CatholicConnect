namespace CatholicConnect.Diocese.Infrastructure.Models.Output.CongregationPortal
{
    /// <summary>
    /// A row of PortalHouse/GetHouses (dbo.usp_CongregationPortalHouse_Manage ActionId 5): the Diocese house row plus the diocese of the presence (a portal list spans dioceses).
    /// </summary>
    public class PortalHouseListResult: CongregationHouseListResult
    {
        /// <summary>Gets or sets the diocese of the house's presence.</summary>
        public string DioceseName { get; set; } = string.Empty;
    }

    /// <summary>
    /// A row of PortalMember/GetMembers (dbo.usp_CongregationPortalMember_Manage ActionId 5): the Diocese member row (kind, status, dates, current house, away) plus the diocese.
    /// </summary>
    public class PortalMemberListResult: CongregationMemberListResult
    {
        /// <summary>Gets or sets the diocese of the member's presence.</summary>
        public string DioceseName { get; set; } = string.Empty;
    }

    /// <summary>
    /// The answer of PortalMember/GetMember (ActionId 4): the list row plus the religious person the portal owns (RC18) and the congregation.
    /// </summary>
    public class PortalMemberResult: PortalMemberListResult
    {
        /// <summary>Gets or sets the date of birth.</summary>
        public DateTime? DateOfBirth { get; set; }

        /// <summary>Gets or sets the e-mail address.</summary>
        public string? Email { get; set; }

        /// <summary>Gets or sets the mobile number.</summary>
        public string? Mobile { get; set; }

        /// <summary>Gets or sets the first address line.</summary>
        public string? AddressLine1 { get; set; }

        /// <summary>Gets or sets the second address line.</summary>
        public string? AddressLine2 { get; set; }

        /// <summary>Gets or sets the city.</summary>
        public string? City { get; set; }

        /// <summary>Gets or sets the zip code.</summary>
        public string? ZipCode { get; set; }

        /// <summary>Gets or sets the notes of the membership.</summary>
        public string? Notes { get; set; }

        /// <summary>Gets or sets the congregation.</summary>
        public string CongregationName { get; set; } = string.Empty;
    }

    /// <summary>
    /// One move of a member between the presences of the congregation (PortalMember/GetTransferHistory, ActionId 7; dbo.CongregationMemberTransfer).
    /// </summary>
    public class PortalMemberTransferResult
    {
        /// <summary>Gets or sets the history row.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the member.</summary>
        public int MemberId { get; set; }

        /// <summary>Gets or sets the presence the member left.</summary>
        public int FromPresenceId { get; set; }

        /// <summary>Gets or sets the diocese the member left.</summary>
        public string FromDioceseName { get; set; } = string.Empty;

        /// <summary>Gets or sets the presence the member joined.</summary>
        public int ToPresenceId { get; set; }

        /// <summary>Gets or sets the diocese the member joined.</summary>
        public string ToDioceseName { get; set; } = string.Empty;

        /// <summary>Gets or sets the day of the move.</summary>
        public DateTime TransferDate { get; set; }

        /// <summary>Gets or sets the note of the move.</summary>
        public string? Notes { get; set; }

        /// <summary>Gets or sets the portal account that moved the member.</summary>
        public string? TransferredByName { get; set; }
    }

    /// <summary>
    /// A row of PortalFormation/GetFormation (dbo.usp_CongregationPortalFormation_Manage ActionId 1): the Diocese formation row plus the diocese.
    /// </summary>
    public class PortalFormationListResult: CongregationFormationListResult
    {
        /// <summary>Gets or sets the diocese of the member's presence.</summary>
        public string DioceseName { get; set; } = string.Empty;
    }

    /// <summary>
    /// A row of PortalAssignment/GetAssignments and the answer of GetAssignment (dbo.usp_CongregationPortalAssignment_Manage ActionIds 5, 6): the Diocese assignment row plus the
    /// diocese and the approval of decision RC19.
    /// </summary>
    public class PortalAssignmentResult: CongregationAssignmentListResult
    {
        /// <summary>Gets or sets the diocese of the member's presence.</summary>
        public string DioceseName { get; set; } = string.Empty;

        /// <summary>Gets or sets the approval: 1 Pending, 2 Approved, 3 Declined, or null when no approval is needed.</summary>
        public byte? ApprovalStatus { get; set; }

        /// <summary>Gets or sets the diocese's note of the decision.</summary>
        public string? ApprovalNote { get; set; }
    }

    /// <summary>
    /// A row of PortalAbsence/GetAbsences and the answer of GetAbsence (dbo.usp_CongregationPortalAbsence_Manage ActionIds 5, 6): the Diocese absence row plus the diocese.
    /// </summary>
    public class PortalAbsenceResult: CongregationAbsenceListResult
    {
        /// <summary>Gets or sets the diocese of the member's presence.</summary>
        public string DioceseName { get; set; } = string.Empty;
    }

    /// <summary>
    /// A row of PortalWork/GetWorks (dbo.usp_CongregationPortalWork_Manage ActionId 5): the Diocese work row plus the diocese.
    /// </summary>
    public class PortalWorkListResult: CongregationWorkListResult
    {
        /// <summary>Gets or sets the diocese of the work's presence.</summary>
        public string DioceseName { get; set; } = string.Empty;
    }

    /// <summary>
    /// The answer of PortalWork/GetWorkOptions (ActionId 6): the work types and at most 20 parishes of the presence's diocese.
    /// </summary>
    public class PortalWorkOptionsResult
    {
        /// <summary>Gets or sets the active work types.</summary>
        public IReadOnlyList<CongregationLookupOptionResult> WorkTypes { get; set; } = [];

        /// <summary>Gets or sets the parishes of the presence's diocese (empty without a presence).</summary>
        public IReadOnlyList<CongregationParishOptionResult> Parishes { get; set; } = [];
    }

    /// <summary>
    /// A row of PortalParish/GetParishes (dbo.usp_CongregationPortalParish_Manage ActionId 1): the Diocese parish link plus the diocese and the approval of decision RC19.
    /// </summary>
    public class PortalParishResult: CongregationParishListResult
    {
        /// <summary>Gets or sets the diocese of the presence.</summary>
        public string DioceseName { get; set; } = string.Empty;

        /// <summary>Gets or sets the approval: 1 Pending, 2 Approved, 3 Declined, or null when the diocese entered the link.</summary>
        public byte? ApprovalStatus { get; set; }

        /// <summary>Gets or sets the diocese's note of the decision.</summary>
        public string? ApprovalNote { get; set; }
    }
}
