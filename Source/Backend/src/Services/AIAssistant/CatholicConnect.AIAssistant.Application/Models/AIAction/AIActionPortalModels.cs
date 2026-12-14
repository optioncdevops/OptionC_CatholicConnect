namespace CatholicConnect.AIAssistant.Application.Models.AIAction
{
    /// <summary>
    /// One office-bearer role as the options endpoint of the Diocese portal lists it (read at proposal time; only the id and the name are kept).
    /// </summary>
    public sealed class AIPortalRoleOption
    {
        /// <summary>Gets or sets the role id.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the role name.</summary>
        public string Name { get; set; } = string.Empty;
    }

    /// <summary>
    /// One active person as the options endpoint of the Diocese portal lists it: the account, the name and the group (Clergy, Staff or Administrator). Nothing else about the person is read.
    /// </summary>
    public sealed class AIPortalPersonOption
    {
        /// <summary>Gets or sets the account id.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the group.</summary>
        public string PersonGroup { get; set; } = string.Empty;
    }

    /// <summary>
    /// The resultData of the options endpoint: the roles and the people that match the search.
    /// </summary>
    public sealed class AIPortalMemberOptions
    {
        /// <summary>Gets or sets the office-bearer roles.</summary>
        public List<AIPortalRoleOption> Roles { get; set; } = [];

        /// <summary>Gets or sets the people that match the search (at most the page size asked).</summary>
        public List<AIPortalPersonOption> People { get; set; } = [];
    }

    /// <summary>
    /// One row of the list endpoint of a ministry kind: the id and the name (the other columns are not read).
    /// </summary>
    public sealed class AIPortalMinistryRow
    {
        /// <summary>Gets or sets the id.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the name.</summary>
        public string Name { get; set; } = string.Empty;
    }

    /// <summary>
    /// The resultData of the list endpoint of a ministry kind: one page of rows.
    /// </summary>
    public sealed class AIPortalMinistryPage
    {
        /// <summary>Gets or sets the rows of the page.</summary>
        public List<AIPortalMinistryRow> Items { get; set; } = [];

        /// <summary>Gets or sets the number of rows that match in all.</summary>
        public int TotalCount { get; set; }
    }

    /// <summary>
    /// One member of a ministry body as the detail endpoint returns it (the names of the person and the role, the dates and the status).
    /// </summary>
    public sealed class AIPortalMinistryMember
    {
        /// <summary>Gets or sets the member row id.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the account of the person.</summary>
        public int UserId { get; set; }

        /// <summary>Gets or sets the name of the person.</summary>
        public string PersonName { get; set; } = string.Empty;

        /// <summary>Gets or sets the role id.</summary>
        public int ManagementRoleId { get; set; }

        /// <summary>Gets or sets the role name.</summary>
        public string ManagementRoleName { get; set; } = string.Empty;

        /// <summary>Gets or sets the date of joining.</summary>
        public DateTime DateFrom { get; set; }

        /// <summary>Gets or sets the date of exit, or null.</summary>
        public DateTime? DateTo { get; set; }

        /// <summary>Gets or sets the status: 1 Active, 2 Inactive, 3 Exit.</summary>
        public int Status { get; set; }
    }

    /// <summary>
    /// The resultData of the detail endpoint of a ministry body: its own values and its live members.
    /// </summary>
    public sealed class AIPortalMinistry
    {
        /// <summary>Gets or sets the id.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the establishment date.</summary>
        public DateTime EstablishedOn { get; set; }

        /// <summary>Gets or sets a value indicating whether the body is active.</summary>
        public bool IsActive { get; set; }

        /// <summary>Gets or sets the vision, or null.</summary>
        public string? Vision { get; set; }

        /// <summary>Gets or sets the mission, or null.</summary>
        public string? Mission { get; set; }

        /// <summary>Gets or sets the description, or null.</summary>
        public string? Description { get; set; }

        /// <summary>Gets or sets a value indicating whether the association accepts clergy as members.</summary>
        public bool AllowPriestNun { get; set; }

        /// <summary>Gets or sets a value indicating whether the association accepts staff as members.</summary>
        public bool AllowStaff { get; set; }

        /// <summary>Gets or sets the live members; null when the answer carried no member list (the change is then refused, never guessed).</summary>
        public List<AIPortalMinistryMember>? Members { get; set; }
    }

    /// <summary>
    /// What a read of the portal API gave: whether it answered, its HTTP status and, for a 2xx answer, the resultData read into the expected shape.
    /// </summary>
    /// <typeparam name="T">The shape of the resultData.</typeparam>
    public sealed class AIPortalReadResponse<T>
        where T : class
    {
        /// <summary>Gets or sets a value indicating whether the portal answered at all.</summary>
        public bool Answered { get; set; }

        /// <summary>Gets or sets the HTTP status the portal answered, or 0 when it did not answer.</summary>
        public int HttpStatus { get; set; }

        /// <summary>Gets or sets the resultData as the expected shape; null when the portal did not answer with a 2xx and usable data.</summary>
        public T? Value { get; set; }

        /// <summary>Gets a value indicating whether the portal answered with a 2xx status and data of the expected shape.</summary>
        public bool Succeeded => Answered && HttpStatus is >= 200 and < 300 && Value is not null;
    }

    /// <summary>
    /// One entry of a portal options list the user names in words (a category, a publication, an issuer): the portal's own id and name. Nothing else of the entry is read or kept.
    /// </summary>
    public sealed class AIActionLookupItem
    {
        /// <summary>Gets or sets the portal's own id of the entry.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the name of the entry as the portal shows it.</summary>
        public string Name { get; set; } = string.Empty;
    }

    /// <summary>
    /// What the resolve step made of a proposal: the request with its people looked up, or the problems the model must hear about, or a failure to look things up at all.
    /// </summary>
    public sealed class AIActionResolveResult
    {
        /// <summary>Gets or sets the resolved request (every person and role is the portal's own, the existing members of a composed change are in it); null when there are problems or a failure.</summary>
        public AIActionRequest? Request { get; set; }

        /// <summary>Gets or sets what could not be resolved, one line each, written for the model: a person or role that matched nothing or several, a record that was not found. The model asks the user.</summary>
        public List<string> Problems { get; set; } = [];

        /// <summary>Gets or sets a value indicating whether the portal could not be read (no answer, a refusal, an unusable answer) or the record cannot be changed safely: nothing is prepared and the user is told so.</summary>
        public bool Failed { get; set; }
    }
}
