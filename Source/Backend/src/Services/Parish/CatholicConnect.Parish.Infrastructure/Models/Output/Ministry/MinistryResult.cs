namespace CatholicConnect.Parish.Infrastructure.Models.Output.Ministry
{
    /// <summary>
    /// The columns of a ministry the list and the form share: the identifier, the kind, the name, the establishment date and the status.
    /// </summary>
    public class MinistryBaseResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the kind (1 association, 2 council, 4 community).</summary>
        public byte Kind { get; set; }

        /// <summary>Gets or sets the name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the establishment date.</summary>
        public DateTime EstablishedOn { get; set; }

        /// <summary>Gets or sets a value indicating whether the ministry is active.</summary>
        public bool IsActive { get; set; }

        /// <summary>Gets or sets the number of active members.</summary>
        public int ActiveMemberCount { get; set; }
    }

    /// <summary>
    /// One row of a ministry list (Parish.usp_Ministry_Manage ActionId 5): the shared columns and the active directors.
    /// </summary>
    public class MinistryListResult: MinistryBaseResult
    {
        /// <summary>Gets or sets the active directors ("Last, First", separated by "; "), or null.</summary>
        public string? DirectorNames { get; set; }
    }

    /// <summary>
    /// One ministry for the form (Parish.usp_Ministry_Manage ActionId 4): the shared columns and the three texts.
    /// </summary>
    public class MinistryResult: MinistryBaseResult
    {
        /// <summary>Gets or sets the vision, or null.</summary>
        public string? Vision { get; set; }

        /// <summary>Gets or sets the mission, or null.</summary>
        public string? Mission { get; set; }

        /// <summary>Gets or sets the description, or null.</summary>
        public string? Description { get; set; }
    }

    /// <summary>
    /// The lists of the member dialog (Parish.usp_Ministry_Manage ActionId 6): the roles and the kinds of person.
    /// </summary>
    public class MinistryOptionsResult
    {
        /// <summary>Gets or sets the management roles.</summary>
        public List<LookupResult> ManagementRoles { get; set; } = [];

        /// <summary>Gets or sets the kinds of person (dbo.Role 10, 6, 8, 9).</summary>
        public List<LookupResult> PersonTypes { get; set; } = [];
    }

    /// <summary>
    /// One member of a ministry (Parish.usp_MinistryMember_Manage ActionId 4 and 5): the person and role with their names, the dates and the status.
    /// </summary>
    public class MinistryMemberResult
    {
        /// <summary>Gets or sets the identifier of the member row.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the ministry.</summary>
        public int MinistryId { get; set; }

        /// <summary>Gets or sets the kind of person (6, 8, 9, 10).</summary>
        public int PersonType { get; set; }

        /// <summary>Gets or sets the name of the kind of person.</summary>
        public string PersonTypeName { get; set; } = string.Empty;

        /// <summary>Gets or sets the person of that kind.</summary>
        public int PersonId { get; set; }

        /// <summary>Gets or sets the person's name ("Last, First").</summary>
        public string PersonName { get; set; } = string.Empty;

        /// <summary>Gets or sets the role.</summary>
        public int ManagementRoleId { get; set; }

        /// <summary>Gets or sets the role name.</summary>
        public string ManagementRoleName { get; set; } = string.Empty;

        /// <summary>Gets or sets the date of joining.</summary>
        public DateTime DateFrom { get; set; }

        /// <summary>Gets or sets the exit date, or null.</summary>
        public DateTime? DateTo { get; set; }

        /// <summary>Gets or sets the status (1 Active, 2 Inactive, 3 Exit).</summary>
        public byte Status { get; set; }
    }

    /// <summary>
    /// The outcome row of the add, update and delete actions of the ministry procedures.
    /// </summary>
    public class MinistrySaveResult
    {
        /// <summary>Gets or sets the result: the new identifier after an add (positive), 1 after an update or delete, or a MinistrySaveStatus.</summary>
        public int Result { get; set; }
    }

    /// <summary>
    /// The result codes of Parish.usp_Ministry_Manage and Parish.usp_MinistryMember_Manage.
    /// </summary>
    public enum MinistrySaveStatus
    {
        /// <summary>The name exists for the kind in the parish, or the person already holds the role in the ministry.</summary>
        Exists = -99,

        /// <summary>The ministry is inactive: its members are read only.</summary>
        MinistryInactive = -7,

        /// <summary>An exit date without the Exit status, or the reverse.</summary>
        ExitMismatch = -6,

        /// <summary>The exit date is before the date of joining.</summary>
        DateToBeforeDateFrom = -5,

        /// <summary>The date of joining is before the establishment date.</summary>
        DateFromBeforeEstablishment = -4,

        /// <summary>The role is not valid.</summary>
        RoleInvalid = -3,

        /// <summary>The person is not of the kind in the parish (a pastor: in the diocese).</summary>
        PersonInvalid = -2,

        /// <summary>Not found (the ministry or the row is not of the parish and the kind).</summary>
        NotFound = 0,

        /// <summary>Done.</summary>
        Done = 1
    }
}
