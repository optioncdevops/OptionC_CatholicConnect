namespace CatholicConnect.Congregation.Infrastructure.Models.Input.Member
{
    /// <summary>
    /// The query of Member/GetMembers: paging, search (first or last name prefix), sort and the optional presence, house (current residence) and status filters.
    /// </summary>
    public class MemberQueryDTO: PagedQueryDTO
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
    public class MemberFieldsDTO: CongregationMemberFieldsDTO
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
    /// The body of Member/SaveMember: the member fields and the presence the member is added to (the person is created in its diocese).
    /// </summary>
    public class MemberDTO: MemberFieldsDTO
    {
        /// <summary>Gets or sets the presence (dbo.CongregationPresence.Id) in the token's scope.</summary>
        public int PresenceId { get; set; }
    }

    /// <summary>
    /// The body of Member/UpdateMember: the member fields and the member.
    /// </summary>
    public class MemberUpdateDTO: MemberFieldsDTO
    {
        /// <summary>Gets or sets the member (dbo.CongregationMember.Id).</summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// The body of Member/TransferMember (RC18): the member, the congregation's presence in the other diocese, the day and a note.
    /// </summary>
    public class MemberTransferDTO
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
}
