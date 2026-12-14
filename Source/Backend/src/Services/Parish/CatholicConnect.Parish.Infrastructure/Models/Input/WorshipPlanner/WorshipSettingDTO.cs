namespace CatholicConnect.Parish.Infrastructure.Models.Input.WorshipPlanner
{
    /// <summary>
    /// Input DTO of the worship settings of the signed-in user's parish (P48): the twelve default times that prefill a new service and a new rehearsal, each
    /// optional; when both times of a pair are given the end is after the start; and the office periods of the parish (script 887). Bound from the JSON body of
    /// WorshipSettingController.SaveWorshipSetting.
    /// </summary>
    public class WorshipSettingDTO
    {
        /// <summary>Gets or sets the default start of a weekday mass, or null.</summary>
        public TimeSpan? WeekdayMassStartsAt { get; set; }

        /// <summary>Gets or sets the default end of a weekday mass, or null.</summary>
        public TimeSpan? WeekdayMassEndsAt { get; set; }

        /// <summary>Gets or sets the default start of a weekday rehearsal, or null.</summary>
        public TimeSpan? WeekdayRehearsalStartsAt { get; set; }

        /// <summary>Gets or sets the default end of a weekday rehearsal, or null.</summary>
        public TimeSpan? WeekdayRehearsalEndsAt { get; set; }

        /// <summary>Gets or sets the default start of a Sunday mass, or null.</summary>
        public TimeSpan? SundayMassStartsAt { get; set; }

        /// <summary>Gets or sets the default end of a Sunday mass, or null.</summary>
        public TimeSpan? SundayMassEndsAt { get; set; }

        /// <summary>Gets or sets the default start of a Sunday rehearsal, or null.</summary>
        public TimeSpan? SundayRehearsalStartsAt { get; set; }

        /// <summary>Gets or sets the default end of a Sunday rehearsal, or null.</summary>
        public TimeSpan? SundayRehearsalEndsAt { get; set; }

        /// <summary>Gets or sets the default start of a mass on a special or festival day, or null.</summary>
        public TimeSpan? SpecialMassStartsAt { get; set; }

        /// <summary>Gets or sets the default end of a mass on a special or festival day, or null.</summary>
        public TimeSpan? SpecialMassEndsAt { get; set; }

        /// <summary>Gets or sets the default start of a rehearsal on a special or festival day, or null.</summary>
        public TimeSpan? SpecialRehearsalStartsAt { get; set; }

        /// <summary>Gets or sets the default end of a rehearsal on a special or festival day, or null.</summary>
        public TimeSpan? SpecialRehearsalEndsAt { get; set; }

        /// <summary>Gets or sets the office periods of the parish (at most 21; a day may have more than one, none means closed); the save replaces them.</summary>
        public List<OfficeTimingDTO> OfficeTimings { get; set; } = [];
    }

    /// <summary>
    /// One office period of the parish in the worship settings form (script 887): a week day with the opening and the closing time.
    /// </summary>
    public class OfficeTimingDTO
    {
        /// <summary>Gets or sets the week day (Parish.MassDay 1 Monday to 7 Sunday).</summary>
        public byte DayId { get; set; }

        /// <summary>Gets or sets the opening time (required).</summary>
        public TimeSpan? OpensAt { get; set; }

        /// <summary>Gets or sets the closing time (required, after the opening time).</summary>
        public TimeSpan? ClosesAt { get; set; }
    }
}
