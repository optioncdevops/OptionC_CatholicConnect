namespace CatholicConnect.DPCommon.Infrastructure.Models.Output.CongregationMember
{
    /// <summary>
    /// The columns every member output shows: the member, its presence, the person (a religious person or a pastor), the derived kind, the names, the status and the dates.
    /// </summary>
    public class CongregationMemberBaseResult
    {
        /// <summary>Gets or sets the member identifier (dbo.CongregationMember.Id).</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the presence of the member.</summary>
        public int PresenceId { get; set; }

        /// <summary>Gets or sets the religious person, or null for a pastor.</summary>
        public int? ReligiousPersonId { get; set; }

        /// <summary>Gets or sets the pastor (dbo.UserDetails.Id), or null for a religious person.</summary>
        public int? UserId { get; set; }

        /// <summary>Gets or sets the kind (CongregationMemberKind: 1 Priest, 2 Brother, 3 Seminarian, 4 Sister), derived on read.</summary>
        public byte MemberKind { get; set; }

        /// <summary>Gets or sets the first name.</summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>Gets or sets the last name.</summary>
        public string LastName { get; set; } = string.Empty;

        /// <summary>Gets or sets the member status (1 Active to 7 Deceased).</summary>
        public byte MemberStatus { get; set; }

        /// <summary>Gets or sets the date of the status, or null.</summary>
        public DateTime? StatusDate { get; set; }

        /// <summary>Gets or sets the entry date, or null.</summary>
        public DateTime? EntryDate { get; set; }

        /// <summary>Gets or sets the first profession date, or null.</summary>
        public DateTime? FirstProfessionDate { get; set; }

        /// <summary>Gets or sets the perpetual profession date, or null.</summary>
        public DateTime? PerpetualProfessionDate { get; set; }
    }

    /// <summary>
    /// One row of the Members tab (result 1 of dbo.usp_CongregationMember_Manage ActionId 5), its own row type next to the detail (backend Dapper pitfall), with the House,
    /// House Role and Away columns of the assignments and absences (version 4 of the procedure, script 305).
    /// </summary>
    public class CongregationMemberListResult: CongregationMemberBaseResult
    {
        /// <summary>Gets or sets the house of the member's current residence, or null.</summary>
        public int? HouseId { get; set; }

        /// <summary>Gets or sets the name of that house, or null.</summary>
        public string? HouseName { get; set; }

        /// <summary>Gets or sets the role of the current residence (a House role), or null.</summary>
        public string? HouseRoleName { get; set; }

        /// <summary>Gets or sets whether the member is away now (an absence started on or before the server date and not returned).</summary>
        public bool IsAway { get; set; }
    }

    /// <summary>
    /// One member with the person summary and the congregation (dbo.usp_CongregationMember_Manage ActionId 4): the Member Details page.
    /// </summary>
    public class CongregationMemberDetailResult: CongregationMemberBaseResult
    {
        /// <summary>Gets or sets the notes, or null.</summary>
        public string? Notes { get; set; }

        /// <summary>Gets or sets the name prefix of the person (Fr., Br., Sr.), or null.</summary>
        public string? PrefixName { get; set; }

        /// <summary>Gets or sets the date of birth, or null.</summary>
        public DateTime? DateOfBirth { get; set; }

        /// <summary>Gets or sets the e-mail address of the person, or null.</summary>
        public string? Email { get; set; }

        /// <summary>Gets or sets the mobile number, or null.</summary>
        public string? Mobile { get; set; }

        /// <summary>Gets or sets the parish of the person, or null.</summary>
        public string? ParishName { get; set; }

        /// <summary>Gets or sets the congregation name.</summary>
        public string CongregationName { get; set; } = string.Empty;

        /// <summary>Gets or sets the congregation abbreviation, or null.</summary>
        public string? Abbreviation { get; set; }
    }

    /// <summary>
    /// A person who can become a member, for the person search of the Add Member dialog (dbo.usp_CongregationMember_Manage ActionId 6): a religious person or a pastor of the
    /// diocese of the menu's type who is not yet a member of a congregation.
    /// </summary>
    public class CongregationMemberPersonOptionResult
    {
        /// <summary>Gets or sets the religious person, or null for a pastor.</summary>
        public int? ReligiousPersonId { get; set; }

        /// <summary>Gets or sets the pastor (dbo.UserDetails.Id), or null for a religious person.</summary>
        public int? UserId { get; set; }

        /// <summary>Gets or sets the first name.</summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>Gets or sets the last name.</summary>
        public string LastName { get; set; } = string.Empty;

        /// <summary>Gets or sets the kind (1 Priest, 2 Brother, 3 Seminarian, 4 Sister).</summary>
        public byte MemberKind { get; set; }

        /// <summary>Gets or sets the e-mail address, or null.</summary>
        public string? Email { get; set; }
    }
}
