namespace CatholicConnect.Parish.Infrastructure.Models.Input.ParishCalendar
{
    /// <summary>
    /// The columns every calendar item save sends (add and update). The parish and the user are the token's.
    /// </summary>
    public class CalendarItemBaseDTO
    {
        /// <summary>Gets or sets the category (required, an active Parish.CalendarCategory).</summary>
        public byte? CategoryId { get; set; }

        /// <summary>Gets or sets the title (required, at most 150 characters).</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the description, or null.</summary>
        public string? Description { get; set; }

        /// <summary>Gets or sets the location or venue, or null (an overlapping item at the same location is refused).</summary>
        public string? Location { get; set; }

        /// <summary>Gets or sets the celebrant or coordinator, or null.</summary>
        public string? Coordinator { get; set; }

        /// <summary>Gets or sets the target audience, or null.</summary>
        public string? TargetAudience { get; set; }

        /// <summary>Gets or sets whether the item lasts all day (the times are then ignored).</summary>
        public bool IsAllDay { get; set; }

        /// <summary>Gets or sets the start date and time (required).</summary>
        public DateTime? StartsAt { get; set; }

        /// <summary>Gets or sets the end date and time (required; after the start, at most 31 days later, the same day for a recurring item).</summary>
        public DateTime? EndsAt { get; set; }

        /// <summary>Gets or sets how the item repeats (none by default).</summary>
        public CalendarRecurrence Recurrence { get; set; } = CalendarRecurrence.None;

        /// <summary>Gets or sets the last day of a recurrence, or null for no end.</summary>
        public DateTime? RecursUntil { get; set; }

        /// <summary>Gets or sets the reminder in minutes before the start (15, 60, 1440 or 10080), or null.</summary>
        public int? ReminderMinutes { get; set; }

        /// <summary>Gets or sets the status (CalendarItemStatus: 1 Planned to 6 Canceled).</summary>
        public byte Status { get; set; } = CalendarItemStatus.Planned;
    }

    /// <summary>
    /// Input DTO to add a calendar item. Bound from the JSON body of ParishCalendarController.SaveCalendarItem.
    /// </summary>
    public class CalendarItemDTO: CalendarItemBaseDTO
    {
    }

    /// <summary>
    /// Input DTO to update a calendar item: the shared columns and the identifier. Bound from the JSON body of ParishCalendarController.UpdateCalendarItem.
    /// </summary>
    public class CalendarItemUpdateDTO: CalendarItemBaseDTO
    {
        /// <summary>Gets or sets the identifier of the item to update.</summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Query of the Parish Calendar: the first and the last day (at most ParishCalendarLimits.CalendarMaxDays days). Bound from the query string of
    /// ParishCalendarController.GetParishCalendar.
    /// </summary>
    public class ParishCalendarQueryDTO
    {
        /// <summary>Gets or sets the first day (required).</summary>
        public DateTime? FromDate { get; set; }

        /// <summary>Gets or sets the last day (required, not before the first).</summary>
        public DateTime? ToDate { get; set; }
    }
}
