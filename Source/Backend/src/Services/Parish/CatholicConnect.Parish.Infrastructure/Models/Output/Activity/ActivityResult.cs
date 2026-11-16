namespace CatholicConnect.Parish.Infrastructure.Models.Output.Activity
{
    /// <summary>
    /// The columns of an activity the lists, the calendar and the form share.
    /// </summary>
    public class ActivityBaseResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the title.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the date and start time.</summary>
        public DateTime StartsAt { get; set; }

        /// <summary>Gets or sets the status (1 Planned to 6 Cancelled), or null for "Yet To Start".</summary>
        public byte? Status { get; set; }
    }

    /// <summary>
    /// One row of an activity list (Parish.usp_Activity_Manage ActionId 5): the shared columns and the organiser names.
    /// </summary>
    public class ActivityListResult: ActivityBaseResult
    {
        /// <summary>Gets or sets the organisers' names, separated by "; ", or null.</summary>
        public string? HeadedBy { get; set; }
    }

    /// <summary>
    /// One activity of the calendar (Parish.usp_Activity_Manage ActionId 7): the shared columns and the parent.
    /// </summary>
    public class ActivityCalendarResult: ActivityBaseResult
    {
        /// <summary>Gets or sets the parent kind (0 church, 1 association, 2 council, 4 community, 5 base community, 6 program).</summary>
        public byte ParentKind { get; set; }

        /// <summary>Gets or sets the parent, or null for a church activity.</summary>
        public int? ParentId { get; set; }

        /// <summary>Gets or sets the parent's name (the parish for a church activity).</summary>
        public string ParentName { get; set; } = string.Empty;
    }

    /// <summary>
    /// One activity for the form (Parish.usp_Activity_Manage ActionId 4): the calendar columns, whether the parent is active, the texts, the participants, the
    /// expenses and the organisers.
    /// </summary>
    public class ActivityResult: ActivityCalendarResult
    {
        /// <summary>Gets or sets a value indicating whether the parent is active (an inactive parent keeps its activities read only).</summary>
        public bool ParentIsActive { get; set; }

        /// <summary>Gets or sets the scope or objective, or null.</summary>
        public string? Scope { get; set; }

        /// <summary>Gets or sets the sponsor, or null.</summary>
        public string? SponsoredBy { get; set; }

        /// <summary>Gets or sets the number of men, or null.</summary>
        public short? ParticipantsMen { get; set; }

        /// <summary>Gets or sets the number of women, or null.</summary>
        public short? ParticipantsWomen { get; set; }

        /// <summary>Gets or sets the number of children, or null.</summary>
        public short? ParticipantsChildren { get; set; }

        /// <summary>Gets or sets the expenses, or null.</summary>
        public decimal? Expenses { get; set; }

        /// <summary>Gets or sets the results achieved, or null.</summary>
        public string? Results { get; set; }

        /// <summary>Gets or sets the organisers (the id of the ministry, ministry member row or member, and the name).</summary>
        public List<LookupResult> Organizers { get; set; } = [];
    }

    /// <summary>
    /// The parent of an activity form (Parish.usp_Activity_Manage ActionId 6, first result set).
    /// </summary>
    public class ActivityParentResult
    {
        /// <summary>Gets or sets the name (the parish for the church).</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the establishment date (an activity cannot start before it), or null for the church.</summary>
        public DateTime? EstablishedOn { get; set; }

        /// <summary>Gets or sets a value indicating whether the parent is active.</summary>
        public bool IsActive { get; set; }
    }

    /// <summary>
    /// The lists of the activity form (Parish.usp_Activity_Manage ActionId 6): the parent and the Headed By choices.
    /// </summary>
    public class ActivityOptionsResult
    {
        /// <summary>Gets or sets the parent, or null when it is not a live one of the parish.</summary>
        public ActivityParentResult? Parent { get; set; }

        /// <summary>Gets or sets the Headed By choices.</summary>
        public List<LookupResult> HeadedBy { get; set; } = [];
    }

    /// <summary>
    /// The outcome row of the add, update and delete actions of Parish.usp_Activity_Manage.
    /// </summary>
    public class ActivitySaveResult
    {
        /// <summary>Gets or sets the result: the new identifier after an add (positive), 1 after an update or delete, or an ActivitySaveStatus.</summary>
        public int Result { get; set; }
    }

    /// <summary>
    /// The result codes of Parish.usp_Activity_Manage.
    /// </summary>
    public enum ActivitySaveStatus
    {
        /// <summary>The parent has an activity with the title on that day.</summary>
        Exists = -99,

        /// <summary>No organiser was chosen.</summary>
        NoOrganizer = -10,

        /// <summary>The parent is inactive: its activities are read only.</summary>
        ParentInactive = -7,

        /// <summary>The start is before the parent's establishment date.</summary>
        StartsBeforeEstablishment = -4,

        /// <summary>An organiser does not belong to the parent.</summary>
        OrganizerInvalid = -2,

        /// <summary>Not found (the parent or the activity is not of the parish and the kind).</summary>
        NotFound = 0,

        /// <summary>Done.</summary>
        Done = 1
    }
}
