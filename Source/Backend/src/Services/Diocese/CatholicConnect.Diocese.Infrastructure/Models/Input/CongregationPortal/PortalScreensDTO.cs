namespace CatholicConnect.Diocese.Infrastructure.Models.Input.CongregationPortal
{
    /// <summary>
    /// The query of PortalHouse/GetHouses: paging, search (name prefix), sort and the optional presence and active filters. A filter left out means everything in the token's scope.
    /// </summary>
    public class PortalHouseQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the presence whose houses are listed, or null for every presence in scope.</summary>
        public int? PresenceId { get; set; }

        /// <summary>Gets or sets the active filter, or null for both.</summary>
        public bool? IsActive { get; set; }
    }

    /// <summary>
    /// The query of PortalMember/GetMembers: paging, search (first or last name prefix), sort and the optional presence, house (current residence) and status filters.
    /// </summary>
    public class PortalMemberQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the presence whose members are listed, or null for every presence in scope.</summary>
        public int? PresenceId { get; set; }

        /// <summary>Gets or sets the house of the current residence, or null for every member.</summary>
        public int? HouseId { get; set; }

        /// <summary>Gets or sets the member status filter (1 to 7), or null for all.</summary>
        public byte? MemberStatus { get; set; }
    }

    /// <summary>
    /// The fields of a member the Congregation portal writes (RC18): the religious person (names, birth date, contact, address) and the membership (the DPCommon membership fields).
    /// </summary>
    public class PortalMemberFieldsDTO: CongregationMemberFieldsDTO
    {
        /// <summary>Gets or sets the kind: 1 Priest, 2 Brother, 3 Seminarian (a men's congregation), 4 Sister (a women's congregation).</summary>
        public byte MemberKind { get; set; }

        /// <summary>Gets or sets the first name.</summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>Gets or sets the last name.</summary>
        public string LastName { get; set; } = string.Empty;

        /// <summary>Gets or sets the date of birth.</summary>
        public DateTime? DateOfBirth { get; set; }

        /// <summary>Gets or sets the e-mail address (unique among the live religious persons).</summary>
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
    }

    /// <summary>
    /// The body of PortalMember/SaveMember: the member fields and the presence the member is added to (the person is created in its diocese).
    /// </summary>
    public class PortalMemberDTO: PortalMemberFieldsDTO
    {
        /// <summary>Gets or sets the presence (dbo.CongregationPresence.Id) in the token's scope.</summary>
        public int PresenceId { get; set; }
    }

    /// <summary>
    /// The body of PortalMember/UpdateMember: the member fields and the member.
    /// </summary>
    public class PortalMemberUpdateDTO: PortalMemberFieldsDTO
    {
        /// <summary>Gets or sets the member (dbo.CongregationMember.Id).</summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// The body of PortalMember/TransferMember (RC18): the member, the congregation's presence in the other diocese, the day and a note.
    /// </summary>
    public class PortalMemberTransferDTO
    {
        /// <summary>Gets or sets the member (dbo.CongregationMember.Id).</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the target presence (dbo.CongregationPresence.Id) in the token's scope.</summary>
        public int PresenceId { get; set; }

        /// <summary>Gets or sets the day of the move (the old diocese's open assignments end on it).</summary>
        public DateTime? TransferDate { get; set; }

        /// <summary>Gets or sets the note of the move.</summary>
        public string? Notes { get; set; }
    }

    /// <summary>
    /// The query of PortalFormation/GetFormation: paging, search (name prefix), sort and the optional presence and current-stage filters.
    /// </summary>
    public class PortalFormationQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the presence, or null for every presence in scope.</summary>
        public int? PresenceId { get; set; }

        /// <summary>Gets or sets the current stage filter, or null for all.</summary>
        public int? FormationStageId { get; set; }
    }

    /// <summary>
    /// The body of PortalFormation/SaveMemberFormation: a new formation row of a member (Id null) or a change of one of its rows.
    /// </summary>
    public class PortalFormationRowDTO
    {
        /// <summary>Gets or sets the member (dbo.CongregationMember.Id) in the token's scope.</summary>
        public int MemberId { get; set; }

        /// <summary>Gets or sets the formation row to change, or null for a new one.</summary>
        public int? Id { get; set; }

        /// <summary>Gets or sets the formation stage (dbo.FormationStage.Id) of the congregation's type.</summary>
        public int FormationStageId { get; set; }

        /// <summary>Gets or sets the institution.</summary>
        public string Institution { get; set; } = string.Empty;

        /// <summary>Gets or sets the head of the institution.</summary>
        public string HeadOfInstitution { get; set; } = string.Empty;

        /// <summary>Gets or sets the first day.</summary>
        public DateTime? DateFrom { get; set; }

        /// <summary>Gets or sets the last day.</summary>
        public DateTime? DateTo { get; set; }

        /// <summary>Gets or sets the place.</summary>
        public string? Place { get; set; }
    }

    /// <summary>
    /// The query of PortalAssignment/GetAssignments: the assignments of one member or of the presences in scope, with the kind, status and approval filters.
    /// </summary>
    public class PortalAssignmentQueryDTO: PagedQueryDTO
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

    /// <summary>
    /// The query of PortalAbsence/GetAbsences: the absences of one member or of the presences in scope, with the status filter.
    /// </summary>
    public class PortalAbsenceQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the presence, or null for every presence in scope.</summary>
        public int? PresenceId { get; set; }

        /// <summary>Gets or sets the member, or null for every member.</summary>
        public int? MemberId { get; set; }

        /// <summary>Gets or sets the status filter (1 Planned, 2 Away Now, 3 Overdue, 4 Returned), or null for all.</summary>
        public byte? Status { get; set; }
    }

    /// <summary>
    /// The query of PortalAbsence/GetAbsenceOptions: the optional presence whose diocese's country is the default of the dialog.
    /// </summary>
    public class PortalAbsenceOptionQueryDTO
    {
        /// <summary>Gets or sets the presence, or null (then no diocese country).</summary>
        public int? PresenceId { get; set; }
    }

    /// <summary>
    /// The query of PortalWork/GetWorks: paging, search (name prefix), sort and the optional presence, type and active filters.
    /// </summary>
    public class PortalWorkQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the presence, or null for every presence in scope.</summary>
        public int? PresenceId { get; set; }

        /// <summary>Gets or sets the work type filter, or null for all.</summary>
        public int? WorkTypeId { get; set; }

        /// <summary>Gets or sets the active filter, or null for both.</summary>
        public bool? IsActive { get; set; }
    }

    /// <summary>
    /// The query of PortalWork/GetWorkOptions: the optional presence (the parishes of its diocese) and a parish name prefix.
    /// </summary>
    public class PortalWorkOptionQueryDTO
    {
        /// <summary>Gets or sets the presence, or null (then the work types only).</summary>
        public int? PresenceId { get; set; }

        /// <summary>Gets or sets the parish name prefix.</summary>
        public string? Search { get; set; }
    }

    /// <summary>
    /// The query of PortalParish/GetParishes: paging, search (parish name prefix), sort and the optional presence, kind, status and approval filters.
    /// </summary>
    public class PortalParishQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the presence, or null for every presence in scope.</summary>
        public int? PresenceId { get; set; }

        /// <summary>Gets or sets the link kind filter (1 Serves In, 2 Entrusted), or null for both.</summary>
        public byte? LinkKind { get; set; }

        /// <summary>Gets or sets the status filter (1 Current, 2 Ended), or null for both.</summary>
        public byte? Status { get; set; }

        /// <summary>Gets or sets the approval filter (1 Pending, 2 Approved, 3 Declined), or null for all.</summary>
        public byte? ApprovalStatus { get; set; }
    }

    /// <summary>
    /// The body of PortalParish/ProposeParish (RC19): a Serves In or Entrusted link of a presence to a parish of its diocese, Pending until the diocese approves it.
    /// </summary>
    public class PortalParishProposeDTO
    {
        /// <summary>Gets or sets the presence (dbo.CongregationPresence.Id) in the token's scope.</summary>
        public int PresenceId { get; set; }

        /// <summary>Gets or sets the parish (dbo.Parish.Id) of the presence's diocese.</summary>
        public int ParishId { get; set; }

        /// <summary>Gets or sets the link kind: 1 Serves In, 2 Entrusted (a men's congregation only).</summary>
        public byte LinkKind { get; set; }

        /// <summary>Gets or sets the first day of the link.</summary>
        public DateTime? StartedOn { get; set; }

        /// <summary>Gets or sets the note of the proposal.</summary>
        public string? Notes { get; set; }
    }
}
