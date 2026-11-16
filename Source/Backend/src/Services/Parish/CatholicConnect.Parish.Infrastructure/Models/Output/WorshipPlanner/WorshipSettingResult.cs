namespace CatholicConnect.Parish.Infrastructure.Models.Output.WorshipPlanner
{
    /// <summary>
    /// The worship settings of the parish (Parish.usp_WorshipSetting_Manage ActionId 2): the twelve default times, each null when not set (all null when the
    /// parish has saved none).
    /// </summary>
    public class WorshipSettingResult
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
    }
}
