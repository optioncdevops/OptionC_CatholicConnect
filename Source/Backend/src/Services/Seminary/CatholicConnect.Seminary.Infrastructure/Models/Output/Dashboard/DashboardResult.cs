namespace CatholicConnect.Seminary.Infrastructure.Models.Output.Dashboard
{
    /// <summary>
    /// The Dashboard of the entered seminary (Seminary.usp_Dashboard_Manage, ActionId 1): the figures, the two charts, the staff, the tasks and the recent activity.
    /// </summary>
    public class DashboardResult
    {
        /// <summary>Gets or sets the figures.</summary>
        public DashboardFiguresResult Figures { get; set; } = new();

        /// <summary>Gets or sets the Active seminarians per current stage.</summary>
        public List<DashboardStageResult> Stages { get; set; } = [];

        /// <summary>Gets or sets the applications per month of the current academic (or calendar) year.</summary>
        public List<DashboardAdmissionMonthResult> Admissions { get; set; } = [];

        /// <summary>Gets or sets the first active staff members by name (the total is Figures.ActiveStaff).</summary>
        public List<DashboardStaffResult> Staff { get; set; } = [];

        /// <summary>Gets or sets the number of open tasks per kind.</summary>
        public List<DashboardTaskCountResult> TaskCounts { get; set; } = [];

        /// <summary>Gets or sets the first tasks of each kind.</summary>
        public List<DashboardTaskResult> Tasks { get; set; } = [];

        /// <summary>Gets or sets the last audit rows of the seminary.</summary>
        public List<DashboardActivityResult> Activity { get; set; } = [];
    }

    /// <summary>
    /// The figures of the Dashboard.
    /// </summary>
    public class DashboardFiguresResult
    {
        /// <summary>Gets or sets the number of Active seminarians.</summary>
        public int ActiveSeminarians { get; set; }

        /// <summary>Gets or sets the number of seminarians On Leave.</summary>
        public int OnLeaveSeminarians { get; set; }

        /// <summary>Gets or sets the number of New applications.</summary>
        public int ApplicationsNew { get; set; }

        /// <summary>Gets or sets the number of applications in Missing Items.</summary>
        public int ApplicationsMissingItems { get; set; }

        /// <summary>Gets or sets the number of Ready applications.</summary>
        public int ApplicationsReady { get; set; }

        /// <summary>Gets or sets the number of active staff members.</summary>
        public int ActiveStaff { get; set; }
    }

    /// <summary>
    /// The number of Active seminarians in one stage.
    /// </summary>
    public class DashboardStageResult
    {
        /// <summary>Gets or sets the stage.</summary>
        public byte StageId { get; set; }

        /// <summary>Gets or sets the stage name.</summary>
        public string StageName { get; set; } = string.Empty;

        /// <summary>Gets or sets the number of seminarians.</summary>
        public int Total { get; set; }
    }

    /// <summary>
    /// The applications of one month.
    /// </summary>
    public class DashboardAdmissionMonthResult
    {
        /// <summary>Gets or sets the first day of the month.</summary>
        public DateTime MonthStart { get; set; }

        /// <summary>Gets or sets the applications received (by application date).</summary>
        public int Received { get; set; }

        /// <summary>Gets or sets the applications accepted (by decision date).</summary>
        public int Accepted { get; set; }

        /// <summary>Gets or sets the applications returned (by decision date).</summary>
        public int Returned { get; set; }
    }

    /// <summary>
    /// One active staff member.
    /// </summary>
    public class DashboardStaffResult
    {
        /// <summary>Gets or sets the staff identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the name.</summary>
        public string StaffName { get; set; } = string.Empty;

        /// <summary>Gets or sets the email.</summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>Gets or sets the roles as text (Admin, Formator, Faculty).</summary>
        public string Roles { get; set; } = string.Empty;

        /// <summary>Gets or sets the permission groups as text, empty when none.</summary>
        public string PermissionGroups { get; set; } = string.Empty;

        /// <summary>Gets or sets the first day of access.</summary>
        public DateTime StartDate { get; set; }
    }

    /// <summary>
    /// The number of open tasks of one kind.
    /// </summary>
    public class DashboardTaskCountResult
    {
        /// <summary>Gets or sets the kind: 1 Applications Ready, 2 Missing Items, 3 Evaluations Due, 4 Stage Proposals, 5 Milestones, 6 Internships Ending.</summary>
        public byte Kind { get; set; }

        /// <summary>Gets or sets the number of tasks.</summary>
        public int Total { get; set; }
    }

    /// <summary>
    /// One task.
    /// </summary>
    public class DashboardTaskResult
    {
        /// <summary>Gets or sets the kind (as DashboardTaskCountResult.Kind).</summary>
        public byte Kind { get; set; }

        /// <summary>Gets or sets the record (application, evaluation, stage record, petition or placement).</summary>
        public int RecordId { get; set; }

        /// <summary>Gets or sets the person's name.</summary>
        public string Label { get; set; } = string.Empty;

        /// <summary>Gets or sets the detail (application number, cycle, stage, milestone or site).</summary>
        public string? Detail { get; set; }

        /// <summary>Gets or sets the date of the task (application, due, proposed, planned or end date).</summary>
        public DateTime? DueDate { get; set; }
    }

    /// <summary>
    /// One audit row.
    /// </summary>
    public class DashboardActivityResult
    {
        /// <summary>Gets or sets the audit identifier.</summary>
        public long Id { get; set; }

        /// <summary>Gets or sets when (UTC).</summary>
        public DateTime CreatedAt { get; set; }

        /// <summary>Gets or sets who.</summary>
        public string UserName { get; set; } = string.Empty;

        /// <summary>Gets or sets the action: 1 Create, 2 Edit, 3 Delete, 4 Release, 5 Confidential View, 6 Refused Request, 7 Sign In, 8 Status Change, 9 Export.</summary>
        public byte Action { get; set; }

        /// <summary>Gets or sets the page.</summary>
        public string Page { get; set; } = string.Empty;

        /// <summary>Gets or sets the record label (the audit detail).</summary>
        public string? RecordLabel { get; set; }
    }
}
