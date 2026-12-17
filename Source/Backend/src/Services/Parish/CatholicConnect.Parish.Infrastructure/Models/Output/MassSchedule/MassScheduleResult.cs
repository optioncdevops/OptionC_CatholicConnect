namespace CatholicConnect.Parish.Infrastructure.Models.Output.MassSchedule
{
    /// <summary>
    /// The parish or one of its mission parishes with its schedule count (Parish.usp_MassSchedule_Manage ActionId 5).
    /// </summary>
    public class MassChurchResult
    {
        /// <summary>Gets or sets the parish identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the city, or null.</summary>
        public string? City { get; set; }

        /// <summary>Gets or sets a value indicating whether the church is a mission parish of the signed-in parish.</summary>
        public bool IsMissionParish { get; set; }

        /// <summary>Gets or sets the number of mass times of the live schedules (what the schedule of the church lists).</summary>
        public int ScheduleCount { get; set; }
    }

    /// <summary>
    /// The columns of a mass schedule time the schedule rows and the form share.
    /// </summary>
    public class MassScheduleTimeBaseResult
    {
        /// <summary>Gets or sets the position of the time in its schedule.</summary>
        public int RowNo { get; set; }

        /// <summary>Gets or sets the start time.</summary>
        public TimeSpan StartsAt { get; set; }

        /// <summary>Gets or sets the place name.</summary>
        public string PlaceName { get; set; } = string.Empty;

        /// <summary>Gets or sets the language name.</summary>
        public string LanguageName { get; set; } = string.Empty;

        /// <summary>Gets or sets the note, or null.</summary>
        public string? Note { get; set; }
    }

    /// <summary>
    /// One row of the schedule of a church: one time of one schedule (Parish.usp_MassSchedule_Manage ActionId 6).
    /// </summary>
    public class MassScheduleRowResult: MassScheduleTimeBaseResult
    {
        /// <summary>Gets or sets the schedule.</summary>
        public int ScheduleId { get; set; }

        /// <summary>Gets or sets the type (1 to 5).</summary>
        public byte TypeId { get; set; }

        /// <summary>Gets or sets the type name.</summary>
        public string TypeName { get; set; } = string.Empty;

        /// <summary>Gets or sets the days, separated by ", ", or null.</summary>
        public string? Days { get; set; }

        /// <summary>Gets or sets the date of a feast or special service, or null.</summary>
        public DateTime? ScheduleDate { get; set; }

        /// <summary>Gets or sets the description, or null.</summary>
        public string? Description { get; set; }
    }

    /// <summary>
    /// One time of a schedule for the form (Parish.usp_MassSchedule_Manage ActionId 4, third result set).
    /// </summary>
    public class MassScheduleTimeResult: MassScheduleTimeBaseResult
    {
        /// <summary>Gets or sets the place.</summary>
        public int PlaceId { get; set; }

        /// <summary>Gets or sets the language.</summary>
        public int LanguageId { get; set; }
    }

    /// <summary>
    /// One mass schedule for the form (Parish.usp_MassSchedule_Manage ActionId 4): the schedule, its days and its times.
    /// </summary>
    public class MassScheduleResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the church.</summary>
        public int ChurchId { get; set; }

        /// <summary>Gets or sets the church name.</summary>
        public string ChurchName { get; set; } = string.Empty;

        /// <summary>Gets or sets the type (1 to 5).</summary>
        public byte TypeId { get; set; }

        /// <summary>Gets or sets the type name.</summary>
        public string TypeName { get; set; } = string.Empty;

        /// <summary>Gets or sets the date of a feast or special service, or null.</summary>
        public DateTime? ScheduleDate { get; set; }

        /// <summary>Gets or sets the description, or null.</summary>
        public string? Description { get; set; }

        /// <summary>Gets or sets the days.</summary>
        public List<byte> DayIds { get; set; } = [];

        /// <summary>Gets or sets the times in their order.</summary>
        public List<MassScheduleTimeResult> Times { get; set; } = [];
    }

    /// <summary>
    /// One day of the schedule form (Parish.MassDay).
    /// </summary>
    public class MassDayResult
    {
        /// <summary>Gets or sets the identifier (the legacy id).</summary>
        public byte Id { get; set; }

        /// <summary>Gets or sets the name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether the day is a weekday (else a monthly day such as First Friday).</summary>
        public bool IsWeekly { get; set; }
    }

    /// <summary>
    /// The lists of the schedule form (Parish.usp_MassSchedule_Manage ActionId 7): the types, the days, the places of the parish and the active languages.
    /// </summary>
    public class MassScheduleOptionsResult
    {
        /// <summary>Gets or sets the types (Parish.MassType).</summary>
        public List<LookupResult> Types { get; set; } = [];

        /// <summary>Gets or sets the days (Parish.MassDay).</summary>
        public List<MassDayResult> Days { get; set; } = [];

        /// <summary>Gets or sets the live places of the parish.</summary>
        public List<LookupResult> Places { get; set; } = [];

        /// <summary>Gets or sets the active languages.</summary>
        public List<LookupResult> Languages { get; set; } = [];
    }

    /// <summary>
    /// One place of the mass schedule with its usage (Parish.usp_MassPlace_Manage ActionIds 4 and 5).
    /// </summary>
    public class MassPlaceResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether a live schedule uses the place (it cannot be deleted then).</summary>
        public bool InUse { get; set; }
    }

    /// <summary>
    /// The outcome row of the add, update and delete actions of Parish.usp_MassSchedule_Manage and Parish.usp_MassPlace_Manage.
    /// </summary>
    public class MassScheduleSaveResult
    {
        /// <summary>Gets or sets the result: the new identifier after an add (positive), 1 after an update or delete, or a MassScheduleSaveStatus.</summary>
        public int Result { get; set; }
    }

    /// <summary>
    /// The result codes of Parish.usp_MassSchedule_Manage and Parish.usp_MassPlace_Manage.
    /// </summary>
    public enum MassScheduleSaveStatus
    {
        /// <summary>The schedule (or the place name) exists.</summary>
        Exists = -99,

        /// <summary>No time was given.</summary>
        NoTime = -10,

        /// <summary>A language is not active.</summary>
        LanguageInvalid = -8,

        /// <summary>The days do not fit the type.</summary>
        DaysInvalid = -6,

        /// <summary>A place is not a live place of the parish.</summary>
        PlaceInvalid = -5,

        /// <summary>A live schedule uses the place.</summary>
        PlaceInUse = -4,

        /// <summary>The date of a feast or special service is missing.</summary>
        DateRequired = -3,

        /// <summary>Not found (the church or the row is not of the parish or its mission parishes).</summary>
        NotFound = 0,

        /// <summary>Done.</summary>
        Done = 1
    }
}
