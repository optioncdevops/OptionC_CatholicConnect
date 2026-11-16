namespace CatholicConnect.Diocese.Infrastructure.Models.Output.Activity
{
    /// <summary>
    /// The columns every read of an activity returns (Diocese.usp_Activity_Manage ActionIds 4 and 5, and the Groups activity page).
    /// </summary>
    public class ActivityBaseResult
    {
        /// <summary>
        /// Gets or sets the activity identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the title.
        /// </summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the start (date and time).
        /// </summary>
        public DateTime StartsAt { get; set; }

        /// <summary>
        /// Gets or sets the status: 1 Planned, 2 Pending, 3 In Progress, 4 Completed, 5 Postponed, 6 Cancelled.
        /// </summary>
        public int Status { get; set; }

        /// <summary>
        /// Gets or sets who sponsors the activity, or null.
        /// </summary>
        public string? SponsoredBy { get; set; }

        /// <summary>
        /// Gets or sets the expenses.
        /// </summary>
        public decimal Expenses { get; set; }
    }

    /// <summary>
    /// An activity as a list shows it (Diocese.usp_Activity_Manage ActionId 5 and the Groups activity page): the base columns and the names of the people heading it.
    /// </summary>
    public class ActivitySummaryResult: ActivityBaseResult
    {
        /// <summary>
        /// Gets or sets the names of the people heading the activity, joined by "; ", or null.
        /// </summary>
        public string? OrganizerNames { get; set; }
    }

    /// <summary>
    /// An activity with every field of the edit form (Diocese.usp_Activity_Manage ActionId 4). It is a type of its own: Dapper caches the parameter reader of a procedure per
    /// primary result type, so the list and the single-row read of one procedure must not share a type.
    /// </summary>
    public class ActivityResult: ActivityBaseResult
    {
        /// <summary>
        /// Gets or sets the objective, or null.
        /// </summary>
        public string? Objective { get; set; }

        /// <summary>
        /// Gets or sets the number of men taking part.
        /// </summary>
        public int ParticipantsMen { get; set; }

        /// <summary>
        /// Gets or sets the number of women taking part.
        /// </summary>
        public int ParticipantsWomen { get; set; }

        /// <summary>
        /// Gets or sets the number of children taking part.
        /// </summary>
        public int ParticipantsChildren { get; set; }

        /// <summary>
        /// Gets or sets the results achieved, or null.
        /// </summary>
        public string? ResultsAchieved { get; set; }

        /// <summary>
        /// Gets or sets the name of the ministry or the program that owns the activity.
        /// </summary>
        public string OwnerName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the establishment date of the owner (an activity cannot start before it).
        /// </summary>
        public DateTime OwnerEstablishedOn { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the owner is active (the activities of an inactive ministry are read only).
        /// </summary>
        public bool OwnerIsActive { get; set; }

        /// <summary>
        /// Gets or sets the people heading the activity.
        /// </summary>
        public List<ActivityOrganizerResult> Organizers { get; set; } = [];
    }

    /// <summary>
    /// A person heading an activity.
    /// </summary>
    public class ActivityOrganizerResult
    {
        /// <summary>
        /// Gets or sets the user identifier.
        /// </summary>
        public int UserId { get; set; }

        /// <summary>
        /// Gets or sets the full name.
        /// </summary>
        public string Name { get; set; } = string.Empty;
    }

    /// <summary>
    /// The owner of an activity as the form needs it (Diocese.usp_Activity_Manage ActionId 6, first result set).
    /// </summary>
    public class ActivityOwnerResult
    {
        /// <summary>
        /// Gets or sets the name of the ministry or the program.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the establishment date.
        /// </summary>
        public DateTime EstablishedOn { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the owner is active.
        /// </summary>
        public bool IsActive { get; set; }
    }

    /// <summary>
    /// A person that may head an activity (Diocese.usp_Activity_Manage ActionId 6, second result set).
    /// </summary>
    public class ActivityPersonResult
    {
        /// <summary>
        /// Gets or sets the user identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the full name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the group of the person: Clergy, Administrator or Staff.
        /// </summary>
        public string PersonGroup { get; set; } = string.Empty;
    }

    /// <summary>
    /// The form lists of an activity: the owner and the people that may head it.
    /// </summary>
    public class ActivityOptionsResult
    {
        /// <summary>
        /// Gets or sets the owner, or null when it is not a live one of the diocese.
        /// </summary>
        public ActivityOwnerResult? Owner { get; set; }

        /// <summary>
        /// Gets or sets the people that may head the activity.
        /// </summary>
        public List<ActivityPersonResult> People { get; set; } = [];
    }

    /// <summary>
    /// The result codes of the add, update and delete actions of Diocese.usp_Activity_Manage (an add returns the new id when positive).
    /// </summary>
    public enum ActivitySaveStatus
    {
        /// <summary>No organizer was given, or one was given twice.</summary>
        NoOrganizer = -10,

        /// <summary>The owner is inactive: its activities are read only.</summary>
        OwnerInactive = -7,

        /// <summary>The start is before the owner's establishment date.</summary>
        StartedBeforeEstablished = -4,

        /// <summary>An organizer is not allowed (not an active member of the ministry, or not an active person of the diocese for a program).</summary>
        OrganizerInvalid = -2,

        /// <summary>The owner already has an activity with the title on that day.</summary>
        TitleExists = -99,

        /// <summary>The owner or the activity does not exist in the diocese (or is of another kind).</summary>
        NotFound = 0,

        /// <summary>The activity was updated or deleted.</summary>
        Done = 1
    }
}
