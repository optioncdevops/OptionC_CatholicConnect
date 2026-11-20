namespace CatholicConnect.Diocese.Infrastructure.Models.Output.Ministry
{
    /// <summary>
    /// The columns the list and the detail of a ministry body share.
    /// </summary>
    public class MinistryBaseResult
    {
        /// <summary>
        /// Gets or sets the identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the establishment date.
        /// </summary>
        public DateTime EstablishedOn { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the body is active.
        /// </summary>
        public bool IsActive { get; set; }
    }

    /// <summary>
    /// One row of the ministry list: the base columns, the active Directors and the number of active members. A different class from the detail on purpose: Dapper caches its parameter
    /// reader per result type, so one class for the list and the detail of one procedure fails (SQL error 201) once the list has been read in the same process.
    /// </summary>
    public class MinistrySummaryResult: MinistryBaseResult
    {
        /// <summary>
        /// Gets or sets the names of the active Directors, separated by semicolons, or null.
        /// </summary>
        public string? DirectorNames { get; set; }

        /// <summary>
        /// Gets or sets the number of active members.
        /// </summary>
        public int ActiveMemberCount { get; set; }
    }

    /// <summary>
    /// One row of the "Ministries" page: a ministry list row with its kind.
    /// </summary>
    public class MinistryOverviewResult: MinistrySummaryResult
    {
        /// <summary>
        /// Gets or sets the kind of body (1 association, 2 council, 3 commission, 4 community).
        /// </summary>
        public byte Kind { get; set; }
    }

    /// <summary>
    /// One member of a ministry body with the names of the person and the role.
    /// </summary>
    public class MinistryMemberResult
    {
        /// <summary>
        /// Gets or sets the identifier of the member row.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the diocese account of the member.
        /// </summary>
        public int UserId { get; set; }

        /// <summary>
        /// Gets or sets the name of the person.
        /// </summary>
        public string PersonName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the group of the person: Clergy, Staff or Administrator.
        /// </summary>
        public string PersonGroup { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the office-bearer role.
        /// </summary>
        public int ManagementRoleId { get; set; }

        /// <summary>
        /// Gets or sets the name of the office-bearer role.
        /// </summary>
        public string ManagementRoleName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the date of joining.
        /// </summary>
        public DateTime DateFrom { get; set; }

        /// <summary>
        /// Gets or sets the date of exit, or null.
        /// </summary>
        public DateTime? DateTo { get; set; }

        /// <summary>
        /// Gets or sets the status: 1 Active, 2 Inactive, 3 Exit.
        /// </summary>
        public int Status { get; set; }
    }

    /// <summary>
    /// One ministry body with its description and its members.
    /// </summary>
    public class MinistryResult: MinistryBaseResult
    {
        /// <summary>
        /// Gets or sets the kind: 1 association, 2 council, 3 commission, 4 community.
        /// </summary>
        public int Kind { get; set; }

        /// <summary>
        /// Gets or sets the vision.
        /// </summary>
        public string? Vision { get; set; }

        /// <summary>
        /// Gets or sets the mission.
        /// </summary>
        public string? Mission { get; set; }

        /// <summary>
        /// Gets or sets the description.
        /// </summary>
        public string? Description { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the association accepts clergy as members.
        /// </summary>
        public bool AllowPriestNun { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the association accepts staff as members.
        /// </summary>
        public bool AllowStaff { get; set; }

        /// <summary>
        /// Gets or sets the live members.
        /// </summary>
        public List<MinistryMemberResult> Members { get; set; } = [];
    }

    /// <summary>
    /// One office-bearer role of the member form.
    /// </summary>
    public class MinistryRoleResult
    {
        /// <summary>
        /// Gets or sets the identifier (dbo.ManagementRole.Id).
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the name.
        /// </summary>
        public string Name { get; set; } = string.Empty;
    }

    /// <summary>
    /// One person a member may be chosen from.
    /// </summary>
    public class MinistryPersonResult
    {
        /// <summary>
        /// Gets or sets the diocese account (dbo.UserDetails.Id).
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the group of the person: Clergy, Staff or Administrator.
        /// </summary>
        public string PersonGroup { get; set; } = string.Empty;
    }

    /// <summary>
    /// The lists of the member form: the office-bearer roles and the people that may be chosen.
    /// </summary>
    public class MinistryOptionsResult
    {
        /// <summary>
        /// Gets or sets the office-bearer roles.
        /// </summary>
        public List<MinistryRoleResult> Roles { get; set; } = [];

        /// <summary>
        /// Gets or sets the people that may be chosen.
        /// </summary>
        public List<MinistryPersonResult> People { get; set; } = [];
    }

    /// <summary>
    /// The outcome row of a ministry write: the new id or 1 when done, 0 when not found, or a negative <see cref="MinistrySaveStatus"/> code, and the 1-based position of the member a code is about.
    /// </summary>
    public class MinistryOutcomeResult
    {
        /// <summary>
        /// Gets or sets the new id, 1, 0 or a negative code.
        /// </summary>
        public int Result { get; set; }

        /// <summary>
        /// Gets or sets the 1-based position in the member list of the member a code is about, or null.
        /// </summary>
        public int? ErrorRow { get; set; }
    }

    /// <summary>
    /// The negative codes of Diocese.usp_Ministry_Manage (a positive value is the new id or 1 done; 0 is not found).
    /// </summary>
    public enum MinistrySaveStatus
    {
        /// <summary>The name exists for the kind in the diocese.</summary>
        NameExists = -99,

        /// <summary>A delete was refused: the body still has live activities or live minutes of meeting (phase 6; -11 because -4 is already a member code of this procedure).</summary>
        HasActivityOrMinutes = -11,

        /// <summary>A member row Id that is not a member of this body.</summary>
        MemberNotOfBody = -10,

        /// <summary>A parallel change collided; nothing was saved.</summary>
        Collided = -9,

        /// <summary>The same person twice in one role.</summary>
        MemberRepeated = -8,

        /// <summary>The body is inactive (member actions only).</summary>
        BodyInactive = -7,

        /// <summary>An exit date without the Exit status, or the reverse.</summary>
        ExitInvalid = -6,

        /// <summary>Exit before joining.</summary>
        ExitBeforeJoining = -5,

        /// <summary>Joined before the establishment date.</summary>
        JoinedBeforeEstablished = -4,

        /// <summary>The office-bearer role is not valid.</summary>
        RoleInvalid = -3,

        /// <summary>The person is not an active account of the diocese, or belongs to a group the association refuses.</summary>
        PersonInvalid = -2,

        /// <summary>Not found (or the diocese is gone).</summary>
        NotFound = 0,

        /// <summary>Done.</summary>
        Done = 1
    }
}
