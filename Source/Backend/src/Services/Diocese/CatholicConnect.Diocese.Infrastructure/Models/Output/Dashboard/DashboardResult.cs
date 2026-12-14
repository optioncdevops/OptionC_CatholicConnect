namespace CatholicConnect.Diocese.Infrastructure.Models.Output.Dashboard
{
    /// <summary>
    /// The counts of the dashboard (Diocese.usp_Dashboard_Get, first result set). Every count is of the signed-in user's diocese.
    /// </summary>
    public class DashboardCountsResult
    {
        /// <summary>
        /// Gets or sets the number of parishes (main parishes).
        /// </summary>
        public int Parishes { get; set; }

        /// <summary>
        /// Gets or sets the number of clusters (dbo.Cluster; script 854).
        /// </summary>
        public int Clusters { get; set; }

        /// <summary>
        /// Gets or sets the number of vicariates.
        /// </summary>
        public int Vicariates { get; set; }

        /// <summary>
        /// Gets or sets the number of pastors (Bishop, Pastor, Associate Pastor, Assistant Pastor accounts).
        /// </summary>
        public int Pastors { get; set; }

        /// <summary>
        /// Gets or sets the number of staff members.
        /// </summary>
        public int Staff { get; set; }

        /// <summary>
        /// Gets or sets the number of religious men.
        /// </summary>
        public int ReligiousMen { get; set; }

        /// <summary>
        /// Gets or sets the number of religious women.
        /// </summary>
        public int ReligiousWomen { get; set; }

        /// <summary>
        /// Gets or sets the number of seminarians.
        /// </summary>
        public int Seminarians { get; set; }

        /// <summary>
        /// Gets or sets the number of institutes.
        /// </summary>
        public int Institutes { get; set; }

        /// <summary>
        /// Gets or sets the number of active ministry bodies (councils, commissions, associations, communities).
        /// </summary>
        public int MinistryBodies { get; set; }

        /// <summary>
        /// Gets or sets the number of programs.
        /// </summary>
        public int Programs { get; set; }

        /// <summary>
        /// Gets or sets the number of active families of the diocese's parishes, or null when the Parish portal tables do not exist.
        /// </summary>
        public int? Families { get; set; }

        /// <summary>
        /// Gets or sets the number of active members of the diocese's parishes, or null when the Parish portal tables do not exist.
        /// </summary>
        public int? Members { get; set; }

        /// <summary>
        /// Gets or sets the number of religious congregations present in the diocese (presences with status Present, both types; Religious Congregations RC9).
        /// </summary>
        public int Congregations { get; set; }

        /// <summary>
        /// Gets or sets the number of congregation members of the diocese away now (an absence started on or before today and not returned; Religious Congregations RC9).
        /// </summary>
        public int ReligiousAwayNow { get; set; }
    }

    /// <summary>
    /// One upcoming birthday (Diocese.usp_Dashboard_Get, third result set).
    /// </summary>
    public class DashboardBirthdayResult
    {
        /// <summary>
        /// Gets or sets the name of the person.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the role of the person (Pastor, Staff, Religious Men, ...).
        /// </summary>
        public string RoleName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the birth date.
        /// </summary>
        public DateTime BirthDate { get; set; }

        /// <summary>
        /// Gets or sets the date of the next occurrence of the birthday (29 February is celebrated on 28 February in a non-leap year).
        /// </summary>
        public DateTime NextBirthday { get; set; }

        /// <summary>
        /// Gets or sets the age the person turns on that day.
        /// </summary>
        public int TurningAge { get; set; }
    }

    /// <summary>
    /// One ordination jubilee of the calendar year (Diocese.usp_Dashboard_Get, fourth result set).
    /// </summary>
    public class DashboardJubileeResult
    {
        /// <summary>
        /// Gets or sets the name of the pastor.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the role of the pastor.
        /// </summary>
        public string RoleName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the ordination date.
        /// </summary>
        public DateTime OrdinationDate { get; set; }

        /// <summary>
        /// Gets or sets the date of the anniversary in the current year (29 February is celebrated on 28 February in a non-leap year).
        /// </summary>
        public DateTime AnniversaryDate { get; set; }

        /// <summary>
        /// Gets or sets the years of the anniversary: 25, 40 or 50.
        /// </summary>
        public int Years { get; set; }

        /// <summary>
        /// Gets or sets the jubilee name: Silver (25), Ruby (40) or Golden (50).
        /// </summary>
        public string JubileeName { get; set; } = string.Empty;
    }

    /// <summary>
    /// The Bishop's message of the dashboard (Diocese.usp_Dashboard_Get, fifth result set): plain text.
    /// </summary>
    public class DashboardBishopMessageResult
    {
        /// <summary>
        /// Gets or sets the message (plain text, shown as text, never as HTML).
        /// </summary>
        public string Message { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the date and time the message was last saved (UTC).
        /// </summary>
        public DateTime PostedOn { get; set; }
    }

    /// <summary>
    /// An announcement of the dashboard. The repository reads only the identifier and the text (Diocese.usp_Dashboard_Get, sixth result set); the service adds the title, the dates and the
    /// audience from the announcement list.
    /// </summary>
    public class DashboardAnnouncementResult
    {
        /// <summary>
        /// Gets or sets the announcement identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the title.
        /// </summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the announcement text: rich-text HTML cleaned by the announcement save (or plain text saved before); the dashboard shows it as text without the markup.
        /// </summary>
        public string Content { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the first day the announcement is shown.
        /// </summary>
        public DateTime DateFrom { get; set; }

        /// <summary>
        /// Gets or sets the last day the announcement is shown, or null for no end.
        /// </summary>
        public DateTime? DateTo { get; set; }

        /// <summary>
        /// Gets or sets who the announcement is posted to: the audience names joined with ", ".
        /// </summary>
        public string? PostTo { get; set; }
    }

    /// <summary>
    /// The dashboard of the signed-in user's diocese.
    /// </summary>
    public class DashboardResult
    {
        /// <summary>
        /// Gets or sets the counts.
        /// </summary>
        public DashboardCountsResult Counts { get; set; } = new();

        /// <summary>
        /// Gets or sets a value indicating whether the user's role may see person data: when false the birthdays and the jubilees are empty.
        /// </summary>
        public bool CanSeePeople { get; set; }

        /// <summary>
        /// Gets or sets the next birthdays within 30 days (at most 10).
        /// </summary>
        public List<DashboardBirthdayResult> Birthdays { get; set; } = [];

        /// <summary>
        /// Gets or sets the ordination jubilees (25, 40 and 50 years) of the calendar year.
        /// </summary>
        public List<DashboardJubileeResult> Jubilees { get; set; } = [];

        /// <summary>
        /// Gets or sets the latest Bishop's message, or null when the diocese has none yet.
        /// </summary>
        public DashboardBishopMessageResult? BishopMessage { get; set; }

        /// <summary>
        /// Gets or sets the latest announcements the user may see (at most 5).
        /// </summary>
        public List<DashboardAnnouncementResult> Announcements { get; set; } = [];
    }
}
