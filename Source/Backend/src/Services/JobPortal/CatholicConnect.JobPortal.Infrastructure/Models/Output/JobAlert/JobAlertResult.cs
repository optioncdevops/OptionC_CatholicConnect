namespace CatholicConnect.JobPortal.Infrastructure.Models.Output.JobAlert
{
    /// <summary>
    /// The outcome of a job alert write (usp_JobAlert_Manage 1, 2, 3, 6) or of a lease action of the worker (usp_AlertRun_Manage 1, 2): the new id of an insert,
    /// 1 done, or a negative AlertStatus code; only the services read it.
    /// </summary>
    public class AlertResult
    {
        /// <summary>Gets or sets the new id, 1, or a negative AlertStatus code.</summary>
        public int Result { get; set; }
    }

    /// <summary>
    /// The answer of AddJobAlert: the new alert's id.
    /// </summary>
    public class JobAlertSavedResult
    {
        /// <summary>Gets or sets the new alert id.</summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// An alert as Alert Jobs names it (the "alert" of GetJobAlertJobs): its id and name.
    /// </summary>
    public class JobAlertRefResult
    {
        /// <summary>Gets or sets the alert id.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the name (the seeker's own text, shown as text).</summary>
        public string Name { get; set; } = string.Empty;
    }

    /// <summary>
    /// The columns every alert answer shows besides its name: the frequency and whether it is paused.
    /// </summary>
    public class JobAlertStateResult: JobAlertRefResult
    {
        /// <summary>Gets or sets how often it runs (AlertFrequency: 1 Daily, 2 Weekly).</summary>
        public int Frequency { get; set; }

        /// <summary>Gets or sets a value indicating whether it is paused (by the seeker or by the system).</summary>
        public bool IsPaused { get; set; }
    }

    /// <summary>
    /// One alert to edit (JobAlertController.GetJobAlert, usp_JobAlert_Manage 4): the filters as ids; a filter not set is null or an empty list.
    /// </summary>
    public class JobAlertDetailResult: JobAlertStateResult
    {
        /// <summary>Gets or sets the search, or null.</summary>
        public string? Search { get; set; }

        /// <summary>Gets or sets the category, or null.</summary>
        public int? CategoryId { get; set; }

        /// <summary>Gets or sets the employment type ids (empty for every type).</summary>
        public List<int> EmploymentTypeIds { get; set; } = [];

        /// <summary>Gets or sets the workplace type ids (empty for every type).</summary>
        public List<int> WorkplaceTypeIds { get; set; } = [];

        /// <summary>Gets or sets the kind of the hiring unit (1 to 4), or null.</summary>
        public int? HiringKind { get; set; }

        /// <summary>Gets or sets the hiring diocese, or null.</summary>
        public int? DioceseId { get; set; }
    }

    /// <summary>
    /// The filters of an alert as the list shows them (the "summary" of GetJobAlerts): the names of the chosen lookups; a filter not set is null or empty.
    /// </summary>
    public class JobAlertSummaryResult
    {
        /// <summary>Gets or sets the search, or null.</summary>
        public string? Search { get; set; }

        /// <summary>Gets or sets the category name, or null.</summary>
        public string? CategoryName { get; set; }

        /// <summary>Gets or sets the employment type names.</summary>
        public List<string> EmploymentTypeNames { get; set; } = [];

        /// <summary>Gets or sets the workplace type names.</summary>
        public List<string> WorkplaceTypeNames { get; set; } = [];

        /// <summary>Gets or sets the kind of the hiring unit (1 to 4), or null.</summary>
        public int? HiringKind { get; set; }

        /// <summary>Gets or sets the hiring diocese name, or null.</summary>
        public string? DioceseName { get; set; }
    }

    /// <summary>
    /// One alert of the list (JobAlertController.GetJobAlerts, usp_JobAlert_Manage 5): its state, the summary of its filters, the last and next run and the new
    /// jobs of its unread notices. The flat filter columns of the procedure are read into Summary by the repository and are not answered themselves.
    /// </summary>
    public class JobAlertRowResult: JobAlertStateResult
    {
        /// <summary>Gets or sets a value indicating whether the system paused it after five failed runs in a row.</summary>
        public bool PausedBySystem { get; set; }

        /// <summary>Gets or sets the summary of its filters (filled by the repository).</summary>
        public JobAlertSummaryResult Summary { get; set; } = new();

        /// <summary>Gets or sets when it last ran (UTC), or null.</summary>
        public DateTime? LastRunAt { get; set; }

        /// <summary>Gets or sets when it runs next (UTC), or null while paused.</summary>
        public DateTime? NextRunAt { get; set; }

        /// <summary>Gets or sets the new jobs of its unread notices.</summary>
        public int UnreadCount { get; set; }

        /// <summary>Gets or sets the search column; only the repository reads it.</summary>
        [JsonIgnore]
        public string? Search { get; set; }

        /// <summary>Gets or sets the category name column; only the repository reads it.</summary>
        [JsonIgnore]
        public string? CategoryName { get; set; }

        /// <summary>Gets or sets the hiring kind column; only the repository reads it.</summary>
        [JsonIgnore]
        public int? HiringKind { get; set; }

        /// <summary>Gets or sets the diocese name column; only the repository reads it.</summary>
        [JsonIgnore]
        public string? DioceseName { get; set; }
    }

    /// <summary>
    /// The name of one type of an alert (result sets 2 and 3 of usp_JobAlert_Manage 5); only the repository reads it.
    /// </summary>
    public class JobAlertTypeNameResult
    {
        /// <summary>Gets or sets the alert id.</summary>
        public int JobAlertId { get; set; }

        /// <summary>Gets or sets the type name.</summary>
        public string Name { get; set; } = string.Empty;
    }

    /// <summary>
    /// One card of Alert Jobs (usp_JobAlert_Manage 7): the job card and when the alert sent it.
    /// </summary>
    public class AlertJobCardResult: JobCardResult
    {
        /// <summary>Gets or sets when the alert sent the job (UTC): Found On.</summary>
        public DateTime SentAt { get; set; }
    }

    /// <summary>
    /// Alert Jobs (JobAlertController.GetJobAlertJobs): the alert and one page of the jobs it sent that are visible now, newest sent first.
    /// </summary>
    public class JobAlertJobsResult
    {
        /// <summary>Gets or sets the alert (null when it is not the seeker's; the service then answers 404).</summary>
        public JobAlertRefResult? Alert { get; set; }

        /// <summary>Gets or sets the page.</summary>
        public PagedResult<AlertJobCardResult> Page { get; set; } = new();
    }
}
