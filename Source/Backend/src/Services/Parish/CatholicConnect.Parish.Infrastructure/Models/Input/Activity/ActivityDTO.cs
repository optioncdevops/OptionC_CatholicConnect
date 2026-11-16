namespace CatholicConnect.Parish.Infrastructure.Models.Input.Activity
{
    /// <summary>
    /// The parent of an activity (Parish.Activity.ParentKind, the legacy activity types); the controller fixes it.
    /// </summary>
    public enum ActivityParentKind: byte
    {
        /// <summary>A church activity of the parish (no parent row).</summary>
        Church = 0,

        /// <summary>An association (Parish.Ministry kind 1).</summary>
        Association = 1,

        /// <summary>A council (Parish.Ministry kind 2).</summary>
        Council = 2,

        /// <summary>A community (Parish.Ministry kind 4).</summary>
        Community = 4,

        /// <summary>A base community (Parish.BaseCommunity).</summary>
        BaseCommunity = 5,

        /// <summary>A program (Parish.ParishProgram).</summary>
        Program = 6
    }

    /// <summary>
    /// The columns every activity save sends (add and update): the title, the start, the status, the texts, the participants, the expenses and the organisers.
    /// </summary>
    public class ActivityBaseDTO
    {
        /// <summary>Gets or sets the title (required, at most 100 characters, unique for the parent on the day).</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the date and start time (required, not before the parent's establishment date).</summary>
        public DateTime? StartsAt { get; set; }

        /// <summary>Gets or sets the status (ActivityStatus: 1 Planned to 6 Cancelled), or null for "Yet To Start".</summary>
        public byte? Status { get; set; }

        /// <summary>Gets or sets the scope or objective, or null.</summary>
        public string? Scope { get; set; }

        /// <summary>Gets or sets the sponsor, or null.</summary>
        public string? SponsoredBy { get; set; }

        /// <summary>Gets or sets the number of men who took part, or null.</summary>
        public short? ParticipantsMen { get; set; }

        /// <summary>Gets or sets the number of women who took part, or null.</summary>
        public short? ParticipantsWomen { get; set; }

        /// <summary>Gets or sets the number of children who took part, or null.</summary>
        public short? ParticipantsChildren { get; set; }

        /// <summary>Gets or sets the expenses, or null.</summary>
        public decimal? Expenses { get; set; }

        /// <summary>Gets or sets the results achieved, or null.</summary>
        public string? Results { get; set; }

        /// <summary>
        /// Gets or sets who heads the activity (at least one): ministries of the parish for a church or program activity, member rows of the ministry for a
        /// ministry activity, members of its families for a base community activity.
        /// </summary>
        public List<int> OrganizerIds { get; set; } = [];
    }

    /// <summary>
    /// Input DTO to add an activity: the shared columns and the parent (none for a church activity). The kind is the controller's, the parish the token's.
    /// Bound from the JSON body of the SaveActivity action of the activity controllers.
    /// </summary>
    public class ActivityDTO: ActivityBaseDTO
    {
        /// <summary>Gets or sets the parent of the controller's kind (ignored for a church activity).</summary>
        public int? ParentId { get; set; }
    }

    /// <summary>
    /// Input DTO to update an activity: the shared columns and the identifier (the parent is the row's and never changes). Bound from the JSON body of the
    /// UpdateActivity action.
    /// </summary>
    public class ActivityUpdateDTO: ActivityBaseDTO
    {
        /// <summary>Gets or sets the identifier of the activity to update.</summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Query of the activities of one parent: the parent (none for the church list), the shared paging, search (prefix of the title) and sort (startsAt, title,
    /// status). Bound from the query string of the GetActivities action.
    /// </summary>
    public class ActivityQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the parent of the controller's kind (ignored for the church list).</summary>
        public int? ParentId { get; set; }
    }

    /// <summary>
    /// Query of the calendar: the first and the last day (at most ActivityLimits.CalendarMaxDays days). Bound from the query string of
    /// ActivityController.GetActivityCalendar.
    /// </summary>
    public class ActivityCalendarQueryDTO
    {
        /// <summary>Gets or sets the first day (required).</summary>
        public DateTime? FromDate { get; set; }

        /// <summary>Gets or sets the last day (required, not before the first).</summary>
        public DateTime? ToDate { get; set; }
    }
}
