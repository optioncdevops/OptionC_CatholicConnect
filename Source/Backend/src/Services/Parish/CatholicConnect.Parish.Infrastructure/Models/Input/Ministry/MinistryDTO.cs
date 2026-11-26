namespace CatholicConnect.Parish.Infrastructure.Models.Input.Ministry
{
    /// <summary>
    /// The kind of a ministry (Parish.Ministry.Kind, the legacy type numbers); the controller fixes it.
    /// </summary>
    public enum MinistryKind: byte
    {
        /// <summary>An association ("Groups and Associations").</summary>
        Association = 1,

        /// <summary>A council.</summary>
        Council = 2,

        /// <summary>A community.</summary>
        Community = 4
    }

    /// <summary>
    /// Input DTO to add a council, association or community: the name, the establishment date, the status and the three texts. The kind is the controller's, the
    /// parish the token's. Bound from the JSON body of the SaveMinistry action of CouncilController, AssociationController and CommunityController.
    /// </summary>
    public class MinistryDTO
    {
        /// <summary>Gets or sets the name (required, at most 100 characters, unique for the kind in the parish).</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the establishment date (required, not in the future).</summary>
        public DateTime? EstablishedOn { get; set; }

        /// <summary>Gets or sets a value indicating whether the ministry is active (an inactive one keeps its members read only).</summary>
        public bool IsActive { get; set; } = true;

        /// <summary>Gets or sets the vision, or null.</summary>
        public string? Vision { get; set; }

        /// <summary>Gets or sets the mission, or null.</summary>
        public string? Mission { get; set; }

        /// <summary>Gets or sets the description, or null.</summary>
        public string? Description { get; set; }
    }

    /// <summary>
    /// Input DTO to update a ministry: the same columns plus the identifier. Bound from the JSON body of the UpdateMinistry action.
    /// </summary>
    public class MinistryUpdateDTO: MinistryDTO
    {
        /// <summary>Gets or sets the identifier of the ministry to update.</summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Query of a ministry list: the shared paging, search (prefix of the name) and sort (name, establishedOn, status). Bound from the query string of the
    /// GetMinistries action.
    /// </summary>
    public class MinistryQueryDTO: PagedQueryDTO
    {
    }

    /// <summary>
    /// Query of the members of one ministry: the ministry, the shared paging, search (prefix of the person's last or first name) and sort (name, role, type,
    /// dateFrom, status; the default is the active members first, by role order and name). Bound from the query string of the GetMinistryMembers action of a kind
    /// and of MyMinistryController.GetMyMinistryMembers.
    /// </summary>
    public class MinistryMemberQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the ministry (Parish.Association, Council or Community Id of the parish).</summary>
        public int MinistryId { get; set; }
    }

    /// <summary>
    /// The columns every member save sends (add and update): the kind of person, the person, the role, the date of joining, the status and the exit date.
    /// </summary>
    public class MinistryMemberBaseDTO
    {
        /// <summary>Gets or sets the kind of person (InstitutionPersonType: 6 pastor, 8 religious man, 9 religious woman, 10 member).</summary>
        public int PersonType { get; set; }

        /// <summary>Gets or sets the person of that kind (Parish.Member.Id, dbo.UserDetails.Id or dbo.ReligiousPerson.Id).</summary>
        public int PersonId { get; set; }

        /// <summary>Gets or sets the role (dbo.ManagementRole.Id).</summary>
        public int ManagementRoleId { get; set; }

        /// <summary>Gets or sets the date of joining (required, not before the establishment date, not in the future).</summary>
        public DateTime? DateFrom { get; set; }

        /// <summary>Gets or sets the exit date: required with the Exit status and only then.</summary>
        public DateTime? DateTo { get; set; }

        /// <summary>Gets or sets the status (MinistryMemberStatus: 1 Active, 2 Inactive, 3 Exit).</summary>
        public byte Status { get; set; } = MinistryMemberStatus.Active;
    }

    /// <summary>
    /// Input DTO to add a member to a ministry of the kind. Bound from the JSON body of the SaveMinistryMember action.
    /// </summary>
    public class MinistryMemberDTO: MinistryMemberBaseDTO
    {
        /// <summary>Gets or sets the ministry (Parish.Ministry.Id of the parish and the kind).</summary>
        public int MinistryId { get; set; }
    }

    /// <summary>
    /// Input DTO to update a member: the same columns plus the identifier (the ministry is the row's and never changes). Bound from the JSON body of the
    /// UpdateMinistryMember action.
    /// </summary>
    public class MinistryMemberUpdateDTO: MinistryMemberBaseDTO
    {
        /// <summary>Gets or sets the identifier of the member row to update.</summary>
        public int Id { get; set; }
    }
}
