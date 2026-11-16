namespace CatholicConnect.Diocese.Infrastructure.Models.Input.Activity
{
    /// <summary>
    /// The editable columns every activity save sends (add and update). The diocese, the owner kind and the audit columns are never part of the body: the owner kind is the
    /// controller's, the diocese is the signed-in user's.
    /// </summary>
    public class ActivityBaseDTO
    {
        /// <summary>
        /// Gets or sets the activity title, unique per owner and day.
        /// </summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the start of the activity: the date and the start time in one value.
        /// </summary>
        public DateTime StartsAt { get; set; }

        /// <summary>
        /// Gets or sets the status: 1 Planned, 2 Pending, 3 In Progress, 4 Completed, 5 Postponed, 6 Cancelled.
        /// </summary>
        public int Status { get; set; } = 1;

        /// <summary>
        /// Gets or sets the objective (plain text), or null.
        /// </summary>
        public string? Objective { get; set; }

        /// <summary>
        /// Gets or sets who sponsors the activity, or null.
        /// </summary>
        public string? SponsoredBy { get; set; }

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
        /// Gets or sets the expenses (a number; never text with a thousands separator).
        /// </summary>
        public decimal Expenses { get; set; }

        /// <summary>
        /// Gets or sets the results achieved (plain text), or null.
        /// </summary>
        public string? ResultsAchieved { get; set; }

        /// <summary>
        /// Gets or sets the people that head the activity (user ids): at least one, no repeat.
        /// </summary>
        public List<int> OrganizerIds { get; set; } = [];
    }

    /// <summary>
    /// Input DTO to add an activity: the editable columns plus the owner (the ministry or the program the controller names). Bound from the request body of the activity controllers' Save action.
    /// </summary>
    public class ActivityDTO: ActivityBaseDTO
    {
        /// <summary>
        /// Gets or sets the identifier of the ministry or the program the activity belongs to.
        /// </summary>
        public int OwnerId { get; set; }
    }

    /// <summary>
    /// Input DTO to update an activity: the editable columns plus the identifier. The owner is the row's own: an update never moves an activity.
    /// </summary>
    public class ActivityUpdateDTO: ActivityBaseDTO
    {
        /// <summary>
        /// Gets or sets the identifier of the activity to update.
        /// </summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Query of the activity list of one owner: paging, search (prefix of the title) and sort (startsAt, title, status).
    /// </summary>
    public class ActivityQueryDTO: PagedQueryDTO
    {
        /// <summary>
        /// Gets or sets the identifier of the ministry or the program whose activities are listed.
        /// </summary>
        public int OwnerId { get; set; }
    }

    /// <summary>
    /// Query of the form lists of an owner: the owner, a prefix of the first or last name of the people and the number of rows wanted.
    /// </summary>
    public class ActivityPersonQueryDTO
    {
        /// <summary>
        /// Gets or sets the identifier of the ministry or the program.
        /// </summary>
        public int OwnerId { get; set; }

        /// <summary>
        /// Gets or sets the prefix of the first or last name, or null for the first rows by name.
        /// </summary>
        public string? Search { get; set; }

        /// <summary>
        /// Gets or sets the number of rows wanted (1 to the maximum, default 10).
        /// </summary>
        public int PageSize { get; set; } = 10;
    }
}
