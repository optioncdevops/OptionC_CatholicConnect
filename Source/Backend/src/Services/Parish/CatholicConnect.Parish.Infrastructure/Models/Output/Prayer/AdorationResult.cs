namespace CatholicConnect.Parish.Infrastructure.Models.Output.Prayer
{
    /// <summary>
    /// The outcome of an adoration change (the Result column): sign up 1, 0 no such upcoming hour, -1 already signed up; cancel 1 or 0.
    /// </summary>
    public class AdorationSaveResult
    {
        /// <summary>Gets or sets the outcome value.</summary>
        public int Result { get; set; }
    }

    /// <summary>
    /// The outcomes of a sign-up.
    /// </summary>
    public enum AdorationOutcome
    {
        /// <summary>The caller already keeps the hour.</summary>
        AlreadySignedUp = -1,

        /// <summary>No such upcoming hour.</summary>
        NotFound = 0,

        /// <summary>Signed up.</summary>
        SignedUp = 1
    }

    /// <summary>
    /// The header of an adoration day: the date (null when none is planned) and the location.
    /// </summary>
    public class AdorationDayRow
    {
        /// <summary>Gets or sets the day, null when no day is planned.</summary>
        public DateTime? DayDate { get; set; }

        /// <summary>Gets or sets the location, null when no day is planned.</summary>
        public string? Location { get; set; }
    }

    /// <summary>
    /// One hour of adoration with its adorers.
    /// </summary>
    public class AdorationHourResult
    {
        /// <summary>Gets or sets the hour identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the start hour, 0 to 23.</summary>
        public int StartHour { get; set; }

        /// <summary>Gets or sets how many adorers keep the hour.</summary>
        public int Adorers { get; set; }

        /// <summary>Gets or sets a value indicating whether the caller keeps the hour.</summary>
        public bool IsMine { get; set; }
    }

    /// <summary>
    /// A day of adoration with its hours.
    /// </summary>
    public class AdorationResult: AdorationDayRow
    {
        /// <summary>Gets or sets the hours of the day.</summary>
        public List<AdorationHourResult> Hours { get; set; } = [];
    }
}
