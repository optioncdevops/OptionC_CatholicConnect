namespace CatholicConnect.Parish.Infrastructure.Models.Output.ParishCalendar
{
    /// <summary>
    /// The columns every Parish Calendar output shows: the category and the title.
    /// </summary>
    public class ParishCalendarBaseResult
    {
        /// <summary>Gets or sets the category (Parish.CalendarCategory).</summary>
        public byte CategoryId { get; set; }

        /// <summary>Gets or sets the title.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the location or venue, or null.</summary>
        public string? Location { get; set; }

        /// <summary>Gets or sets the celebrant or coordinator, or null.</summary>
        public string? Coordinator { get; set; }

        /// <summary>Gets or sets the status (the activity statuses 1 to 6), or null when the source has none.</summary>
        public byte? Status { get; set; }
    }

    /// <summary>
    /// One entry of the calendar (ActionId 5): one day of a recurring item, a mass time, a reading, or a single item, activity, meeting, service or rehearsal.
    /// </summary>
    public class ParishCalendarEntryResult: ParishCalendarBaseResult
    {
        /// <summary>Gets or sets where the entry comes from (ParishCalendarSource).</summary>
        public byte SourceKind { get; set; }

        /// <summary>Gets or sets the identifier of the row in its source.</summary>
        public int SourceId { get; set; }

        /// <summary>Gets or sets the first day.</summary>
        public DateTime StartDate { get; set; }

        /// <summary>Gets or sets the last day (the first for a one-day entry).</summary>
        public DateTime EndDate { get; set; }

        /// <summary>Gets or sets the start time, or null for an all-day entry.</summary>
        public TimeSpan? StartTime { get; set; }

        /// <summary>Gets or sets the end time, or null.</summary>
        public TimeSpan? EndTime { get; set; }

        /// <summary>Gets or sets the group the entry belongs to (the council, association, community, base community, program, service or church), or null.</summary>
        public string? GroupName { get; set; }

        /// <summary>Gets or sets a short note (the language and note of a mass time, the day of special of a reading), or null.</summary>
        public string? Notes { get; set; }
    }

    /// <summary>
    /// One calendar item with every column of the form (ActionId 4).
    /// </summary>
    public class CalendarItemResult: ParishCalendarBaseResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the category name.</summary>
        public string CategoryName { get; set; } = string.Empty;

        /// <summary>Gets or sets the description, or null.</summary>
        public string? Description { get; set; }

        /// <summary>Gets or sets the target audience, or null.</summary>
        public string? TargetAudience { get; set; }

        /// <summary>Gets or sets whether the item lasts all day.</summary>
        public bool IsAllDay { get; set; }

        /// <summary>Gets or sets the start (00:00:00 of the first day for an all-day item).</summary>
        public DateTime StartsAt { get; set; }

        /// <summary>Gets or sets the end (23:59:59 of the last day for an all-day item).</summary>
        public DateTime EndsAt { get; set; }

        /// <summary>Gets or sets how the item repeats.</summary>
        public byte Recurrence { get; set; }

        /// <summary>Gets or sets the last day of a recurrence, or null.</summary>
        public DateTime? RecursUntil { get; set; }

        /// <summary>Gets or sets the reminder in minutes before the start, or null.</summary>
        public int? ReminderMinutes { get; set; }
    }

    /// <summary>
    /// One category of the calendar (ActionId 6): the id, the name and the colour tone of the shared calendar.
    /// </summary>
    public class CalendarCategoryResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public byte Id { get; set; }

        /// <summary>Gets or sets the name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the colour tone (a tone of the shared MonthCalendar).</summary>
        public string Tone { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether the category is filled from the Activities page only, so Add Item does not offer it.</summary>
        public bool IsFromActivities { get; set; }
    }

    /// <summary>
    /// The outcome row of the add, update and delete actions of Parish.usp_ParishCalendar_Manage.
    /// </summary>
    public class CalendarItemSaveResult
    {
        /// <summary>Gets or sets the result: the new identifier after an add (positive), 1 after an update or delete, or a CalendarItemSaveStatus.</summary>
        public int Result { get; set; }
    }

    /// <summary>
    /// The result codes of Parish.usp_ParishCalendar_Manage.
    /// </summary>
    public enum CalendarItemSaveStatus
    {
        /// <summary>Another single item of the parish at the same location overlaps the time.</summary>
        Conflict = -98,

        /// <summary>The category is one of the activity categories, filled from the Activities page only (script 754).</summary>
        ActivityCategory = -6,

        /// <summary>The category is not an active one.</summary>
        CategoryInactive = -5,

        /// <summary>Not found (the parish is gone, or the item is not a live one of the parish).</summary>
        NotFound = 0,

        /// <summary>Done.</summary>
        Done = 1
    }

    /// <summary>
    /// Where a calendar entry comes from (ParishCalendarEntryResult.SourceKind).
    /// </summary>
    public enum ParishCalendarSource: byte
    {
        /// <summary>A calendar item (editable from the calendar).</summary>
        CalendarItem = 1,

        /// <summary>An activity of the church, a ministry, a base community or a program.</summary>
        Activity = 2,

        /// <summary>A meeting of a council, association or community.</summary>
        Meeting = 3,

        /// <summary>A worship service.</summary>
        WorshipService = 4,

        /// <summary>A rehearsal of a worship service.</summary>
        Rehearsal = 5,

        /// <summary>A time of the mass schedule.</summary>
        MassSchedule = 6,

        /// <summary>A reading of the Acutis portal.</summary>
        LiturgyReading = 7
    }
}
