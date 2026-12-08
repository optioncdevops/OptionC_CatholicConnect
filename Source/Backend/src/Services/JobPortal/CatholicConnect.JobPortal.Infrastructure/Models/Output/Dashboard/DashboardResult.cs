namespace CatholicConnect.JobPortal.Infrastructure.Models.Output.Dashboard
{
    /// <summary>
    /// The Result code of a dashboard or report read (usp_Dashboard_Manage: DashboardStatus) and what it read when it is done (Data is null otherwise).
    /// </summary>
    /// <typeparam name="T">The type of what the read answers.</typeparam>
    public class DashboardReadResult<T>
        where T : class
    {
        /// <summary>Gets or sets the Result code.</summary>
        public int Result { get; set; }

        /// <summary>Gets or sets what the read answers, or null when it was refused.</summary>
        public T? Data { get; set; }
    }

    /// <summary>
    /// The applications counted by status (phase JP9, PHASE.md section 3): the base of the poster's applicant counts, the seeker's application counts and a
    /// Job Report row.
    /// </summary>
    public class StatusCountResult
    {
        /// <summary>Gets or sets the applications in status Applied.</summary>
        public int Applied { get; set; }

        /// <summary>Gets or sets the applications in status Shortlisted.</summary>
        public int Shortlisted { get; set; }

        /// <summary>Gets or sets the applications in status Selected.</summary>
        public int Selected { get; set; }

        /// <summary>Gets or sets the applications in status Not Selected.</summary>
        public int NotSelected { get; set; }

        /// <summary>Gets or sets the applications in status Withdrawn.</summary>
        public int Withdrawn { get; set; }

        /// <summary>Gets or sets all the applications counted (the five statuses).</summary>
        public int Total { get; set; }
    }

    /// <summary>
    /// The applications to the unit's Open and Scheduled jobs by status (the poster dashboard, D9-4).
    /// </summary>
    public class PosterApplicantCountResult: StatusCountResult
    {
        /// <summary>Gets or sets the applications not opened yet by the unit (withdrawn ones left out).</summary>
        public int NotViewed { get; set; }
    }

    /// <summary>
    /// The seeker's applications by status (the seeker dashboard, B2).
    /// </summary>
    public class SeekerApplicationCountResult: StatusCountResult
    {
        /// <summary>Gets or sets the jobs the seeker marked "I applied" on the employer's website.</summary>
        public int WebsiteApplied { get; set; }

        /// <summary>Gets or sets the applications the employer has opened.</summary>
        public int ViewedByEmployer { get; set; }
    }

    /// <summary>
    /// The unit's jobs by shown state (the poster dashboard, D9-3).
    /// </summary>
    public class PosterJobCountResult
    {
        /// <summary>Gets or sets the Draft jobs.</summary>
        public int Draft { get; set; }

        /// <summary>Gets or sets the Scheduled jobs.</summary>
        public int Scheduled { get; set; }

        /// <summary>Gets or sets the Open jobs.</summary>
        public int Open { get; set; }

        /// <summary>Gets or sets the jobs closed in the last 30 days.</summary>
        public int ClosedLast30Days { get; set; }
    }

    /// <summary>
    /// The first result set of usp_Dashboard_Manage 1: the unit's name with the job counts (the name is moved to PosterDashboardResult.UnitName).
    /// </summary>
    public class PosterJobCountRowResult: PosterJobCountResult
    {
        /// <summary>Gets or sets the name of the poster's unit.</summary>
        public string UnitName { get; set; } = string.Empty;
    }

    /// <summary>
    /// One Open job closing within 7 days (the poster dashboard, D9-5).
    /// </summary>
    public class ClosingSoonJobResult
    {
        /// <summary>Gets or sets the job id.</summary>
        public int JobId { get; set; }

        /// <summary>Gets or sets the job title.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the name of the hiring unit.</summary>
        public string HiringName { get; set; } = string.Empty;

        /// <summary>Gets or sets the closing date.</summary>
        public DateTime ClosingDate { get; set; }

        /// <summary>Gets or sets the applications that are not withdrawn.</summary>
        public int ApplicantCount { get; set; }

        /// <summary>Gets or sets the applications not opened yet (withdrawn ones left out).</summary>
        public int NewCount { get; set; }
    }

    /// <summary>
    /// The columns every dashboard interview row shows (never the place, the link or a note).
    /// </summary>
    public class DashboardInterviewResult
    {
        /// <summary>Gets or sets the interview id.</summary>
        public int InterviewId { get; set; }

        /// <summary>Gets or sets the application id.</summary>
        public int ApplicationId { get; set; }

        /// <summary>Gets or sets the job title.</summary>
        public string JobTitle { get; set; } = string.Empty;

        /// <summary>Gets or sets the start (UTC).</summary>
        public DateTime StartsAt { get; set; }

        /// <summary>Gets or sets the IANA time zone the interview was proposed in.</summary>
        public string TimeZoneId { get; set; } = string.Empty;

        /// <summary>Gets or sets the length in minutes.</summary>
        public int DurationMinutes { get; set; }

        /// <summary>Gets or sets the mode (1 in person, 2 online, 3 phone).</summary>
        public int Mode { get; set; }

        /// <summary>Gets or sets the status (1 Proposed, 2 Accepted).</summary>
        public int Status { get; set; }
    }

    /// <summary>
    /// One interview of the unit in the next 7 days (the poster dashboard).
    /// </summary>
    public class PosterDashboardInterviewResult: DashboardInterviewResult
    {
        /// <summary>Gets or sets the job id.</summary>
        public int JobId { get; set; }

        /// <summary>Gets or sets the applicant's name (the name the application was sent with).</summary>
        public string ApplicantName { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether the applicant is under 18 now (the live rule of fn_AccountUnderAge).</summary>
        public bool IsUnderAge { get; set; }
    }

    /// <summary>
    /// One interview of the seeker in the next 7 days (the seeker dashboard).
    /// </summary>
    public class SeekerDashboardInterviewResult: DashboardInterviewResult
    {
        /// <summary>Gets or sets the name of the hiring unit.</summary>
        public string HiringName { get; set; } = string.Empty;
    }

    /// <summary>
    /// The interviews of the poster dashboard: the count of the next 7 days, the "another time asked" still to answer and up to 10 rows.
    /// </summary>
    public class PosterInterviewsResult
    {
        /// <summary>Gets or sets the Proposed and Accepted interviews of the unit starting in the next 7 days.</summary>
        public int Count { get; set; }

        /// <summary>Gets or sets the unit's future interviews whose applicant asked for another time.</summary>
        public int NeedNewTimeCount { get; set; }

        /// <summary>Gets or sets up to 10 of those interviews, soonest first.</summary>
        public List<PosterDashboardInterviewResult> Rows { get; set; } = [];
    }

    /// <summary>
    /// The fourth result set of usp_Dashboard_Manage 1 (the interview counts; moved into PosterInterviewsResult).
    /// </summary>
    public class PosterInterviewCountRowResult
    {
        /// <summary>Gets or sets the Proposed and Accepted interviews of the next 7 days.</summary>
        public int InterviewCount { get; set; }

        /// <summary>Gets or sets the future "another time asked" interviews.</summary>
        public int NeedNewTimeCount { get; set; }
    }

    /// <summary>
    /// The invitations of the poster dashboard (D9-8).
    /// </summary>
    public class PosterInvitationCountResult
    {
        /// <summary>Gets or sets the unit's invitations whose shown status is Pending.</summary>
        public int Pending { get; set; }

        /// <summary>Gets or sets the unit's invitations whose person applied in the last 30 days.</summary>
        public int AppliedLast30Days { get; set; }
    }

    /// <summary>
    /// The sixth result set of usp_Dashboard_Manage 1 (the invitation counts; moved into PosterInvitationCountResult).
    /// </summary>
    public class PosterInvitationCountRowResult
    {
        /// <summary>Gets or sets the shown-Pending invitations.</summary>
        public int InvitationsPending { get; set; }

        /// <summary>Gets or sets the invitations applied in the last 30 days.</summary>
        public int InvitationsAppliedLast30Days { get; set; }
    }

    /// <summary>
    /// The poster dashboard (DashboardController.GetPosterDashboard, PHASE.md section 3).
    /// </summary>
    public class PosterDashboardResult
    {
        /// <summary>Gets or sets the name of the poster's unit.</summary>
        public string UnitName { get; set; } = string.Empty;

        /// <summary>Gets or sets the unit's jobs by shown state.</summary>
        public PosterJobCountResult Jobs { get; set; } = new();

        /// <summary>Gets or sets the applications to the Open and Scheduled jobs by status.</summary>
        public PosterApplicantCountResult Applicants { get; set; } = new();

        /// <summary>Gets or sets up to 5 Open jobs closing within 7 days, soonest first.</summary>
        public List<ClosingSoonJobResult> ClosingSoon { get; set; } = [];

        /// <summary>Gets or sets the interviews of the next 7 days.</summary>
        public PosterInterviewsResult Interviews { get; set; } = new();

        /// <summary>Gets or sets the invitation counts.</summary>
        public PosterInvitationCountResult Invitations { get; set; } = new();
    }

    /// <summary>
    /// The interviews of the seeker dashboard: the Proposed ones waiting for an answer and up to 10 rows of the next 7 days.
    /// </summary>
    public class SeekerInterviewsResult
    {
        /// <summary>Gets or sets the seeker's future Proposed interviews.</summary>
        public int AwaitingAnswerCount { get; set; }

        /// <summary>Gets or sets up to 10 Proposed and Accepted interviews of the next 7 days, soonest first.</summary>
        public List<SeekerDashboardInterviewResult> Rows { get; set; } = [];
    }

    /// <summary>
    /// The seeker dashboard (DashboardController.GetSeekerDashboard, PHASE.md section 3); the first result set of usp_Dashboard_Manage 2 fills the top properties.
    /// </summary>
    public class SeekerDashboardResult
    {
        /// <summary>Gets or sets the seeker's first name.</summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether Open to Work is on.</summary>
        public bool OpenToWork { get; set; }

        /// <summary>Gets or sets a value indicating whether the seeker is an adult now (the live rule; a minor sees nothing about Open to Work).</summary>
        public bool IsAdult { get; set; }

        /// <summary>Gets or sets the jobs of the unread alert notices (the sum of their counts).</summary>
        public int NewAlertJobs { get; set; }

        /// <summary>Gets or sets the seeker's invitations whose shown status is Pending.</summary>
        public int InvitationsPending { get; set; }

        /// <summary>Gets or sets the seeker's applications by status.</summary>
        public SeekerApplicationCountResult Applications { get; set; } = new();

        /// <summary>Gets or sets the seeker's interviews.</summary>
        public SeekerInterviewsResult Interviews { get; set; } = new();

        /// <summary>Gets or sets the profile completeness (worked out by the service from CompletenessItems).</summary>
        public ProfileCompletenessResult Completeness { get; set; } = new();

        /// <summary>Gets or sets the completeness items as the procedure reported them (not sent to the client).</summary>
        [JsonIgnore]
        public List<CompletenessItemResult> CompletenessItems { get; set; } = [];
    }
}
