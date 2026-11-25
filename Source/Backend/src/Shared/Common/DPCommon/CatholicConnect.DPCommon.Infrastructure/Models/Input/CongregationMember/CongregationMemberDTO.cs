namespace CatholicConnect.DPCommon.Infrastructure.Models.Input.CongregationMember
{
    /// <summary>
    /// The member fields of the Add Member dialog and the Details tab of the Member Details page (Religious Men or Women Congregations): the entry and profession dates,
    /// the status with its date, and notes. Shared by the add and the edit DTO.
    /// </summary>
    public class CongregationMemberFieldsDTO
    {
        /// <summary>Gets or sets the date the person entered the congregation, or null.</summary>
        public DateTime? EntryDate { get; set; }

        /// <summary>Gets or sets the date of the first (temporary) profession, or null; not before the entry date.</summary>
        public DateTime? FirstProfessionDate { get; set; }

        /// <summary>Gets or sets the date of the perpetual profession, or null; not before the first profession or the entry date.</summary>
        public DateTime? PerpetualProfessionDate { get; set; }

        /// <summary>Gets or sets the member status (CongregationMemberStatus: 1 Active to 7 Deceased).</summary>
        public byte MemberStatus { get; set; } = (byte)CongregationMemberStatus.Active;

        /// <summary>Gets or sets the date of the status, or null.</summary>
        public DateTime? StatusDate { get; set; }

        /// <summary>Gets or sets plain-text notes, or null.</summary>
        public string? Notes { get; set; }
    }

    /// <summary>
    /// Input DTO of the Add Member dialog: the presence, the existing person (exactly one of a religious person and a pastor, decision RC5) and the member fields. Bound from
    /// the JSON body of {Men|Women}CongregationMemberController.SaveMember.
    /// </summary>
    public class CongregationMemberDTO: CongregationMemberFieldsDTO
    {
        /// <summary>Gets or sets the presence (dbo.CongregationPresence.Id) of the diocese and type.</summary>
        public int PresenceId { get; set; }

        /// <summary>Gets or sets the religious person (dbo.ReligiousPerson.Id), or null for a pastor.</summary>
        public int? ReligiousPersonId { get; set; }

        /// <summary>Gets or sets the pastor (dbo.UserDetails.Id), or null for a religious person; men's congregations only.</summary>
        public int? UserId { get; set; }
    }

    /// <summary>
    /// Input DTO of the Details tab of the Member Details page: the member and its fields (the presence and the person of a member never change). Bound from the JSON body of
    /// {Men|Women}CongregationMemberController.UpdateMember.
    /// </summary>
    public class CongregationMemberUpdateDTO: CongregationMemberFieldsDTO
    {
        /// <summary>Gets or sets the member identifier (dbo.CongregationMember.Id).</summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Query of the Members tab: the presence, the shared paging, search (prefix of the first or last name) and sort (name, house, kind, status, entryDate,
    /// firstProfessionDate, perpetualProfessionDate), and the optional status and House filters. Bound from the query string of {Men|Women}CongregationMemberController.GetMembers.
    /// </summary>
    public class CongregationMemberQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the presence whose members are listed.</summary>
        public int PresenceId { get; set; }

        /// <summary>Gets or sets the status filter (1 to 7), or null for every status.</summary>
        public byte? MemberStatus { get; set; }

        /// <summary>Gets or sets the House filter (the house of the current residence, RC4), or null for every member.</summary>
        public int? HouseId { get; set; }
    }

    /// <summary>
    /// Query of the person search of the Add Member dialog: the prefix of the first or last name. At most CongregationLimits.PersonOptionsMaxRows rows. Bound from the query
    /// string of {Men|Women}CongregationMemberController.GetPersonOptions.
    /// </summary>
    public class CongregationMemberPersonQueryDTO
    {
        /// <summary>Gets or sets the prefix of the first or last name, or null for the first rows by name.</summary>
        public string? Search { get; set; }
    }
}
