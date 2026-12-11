namespace CatholicConnect.Parish.Infrastructure.Models.Output.Prayer
{
    /// <summary>
    /// The outcome of the novena procedure actions that change a row (the Result column).
    /// </summary>
    public class NovenaSaveResult
    {
        /// <summary>Gets or sets the outcome code (see <see cref="NovenaOutcome"/>).</summary>
        public int Result { get; set; }
    }

    /// <summary>
    /// The values of the Result column of the novena procedure; what -1 means depends on the action (join: already joined; check a day: not joined).
    /// </summary>
    public enum NovenaOutcome
    {
        /// <summary>The day of the novena has not come yet (check a day).</summary>
        DayNotYet = -2,

        /// <summary>Join: the caller already joined the novena. Check a day: the caller has not joined it.</summary>
        Blocked = -1,

        /// <summary>No such novena for the parish (or it has ended, join), the caller has not joined it (update, leave), or the day is not a day of the novena (check a day).</summary>
        NotFound = 0,

        /// <summary>The change was made (a day was checked).</summary>
        Done = 1,

        /// <summary>A day was taken off again (the second press).</summary>
        Unchecked = 2
    }

    /// <summary>
    /// The day of a novena the caller checked off (read from the second result set of the list; it is merged into the novena and never leaves the repository).
    /// </summary>
    public class NovenaDayRow
    {
        /// <summary>Gets or sets the novena identifier.</summary>
        public int NovenaId { get; set; }

        /// <summary>Gets or sets the day number.</summary>
        public int DayNo { get; set; }
    }

    /// <summary>
    /// One novena with the caller's progress.
    /// </summary>
    public class NovenaResult
    {
        /// <summary>Gets or sets the novena identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the title.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the first day.</summary>
        public DateTime StartDate { get; set; }

        /// <summary>Gets or sets the last day.</summary>
        public DateTime EndDate { get; set; }

        /// <summary>Gets or sets the number of days (9 for a novena).</summary>
        public int TotalDays { get; set; }

        /// <summary>Gets or sets the prayer of the novena.</summary>
        public string Prayer { get; set; } = string.Empty;

        /// <summary>Gets or sets a note under the novena.</summary>
        public string Note { get; set; } = string.Empty;

        /// <summary>Gets or sets the feast note.</summary>
        public string FeastNote { get; set; } = string.Empty;

        /// <summary>Gets or sets whether the novena belongs to the parish (false for a template every parish sees).</summary>
        public bool IsParishNovena { get; set; }

        /// <summary>Gets or sets the status today (1 Upcoming, 2 In progress, 3 Completed).</summary>
        public int Status { get; set; }

        /// <summary>Gets or sets today's day of the novena while it is in progress, otherwise null.</summary>
        public int? DayNumber { get; set; }

        /// <summary>Gets or sets whether the caller joined the novena.</summary>
        public bool IsJoined { get; set; }

        /// <summary>Gets or sets the caller's reminder time of day, or null.</summary>
        public TimeSpan? ReminderTime { get; set; }

        /// <summary>Gets or sets the caller's intention (empty when none).</summary>
        public string Intention { get; set; } = string.Empty;

        /// <summary>Gets or sets the days the caller checked off.</summary>
        public List<int> CheckedDays { get; set; } = [];
    }
}
