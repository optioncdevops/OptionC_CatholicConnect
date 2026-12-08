namespace CatholicConnect.JobPortal.Infrastructure.Models.Output.Report
{
    /// <summary>
    /// The Result code of a report read (usp_Report_Manage: ReportStatus), the page or the export rows when it is done, and the total count (also answered with
    /// -4, too many rows to export).
    /// </summary>
    /// <typeparam name="T">The type of what the read answers.</typeparam>
    public class ReportReadResult<T>: DashboardReadResult<T>
        where T : class
    {
        /// <summary>Gets or sets the rows that match the filter (answered when done and when the export is refused).</summary>
        public int TotalCount { get; set; }
    }

    /// <summary>
    /// One row of the Job Report (D9-9): the job and its counts; the inherited Total is all its applications. No personal data.
    /// </summary>
    public class JobReportRowResult: StatusCountResult
    {
        /// <summary>Gets or sets the job id.</summary>
        public int JobId { get; set; }

        /// <summary>Gets or sets the job title.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the name of the hiring unit.</summary>
        public string HiringName { get; set; } = string.Empty;

        /// <summary>Gets or sets the shown state (1 Draft, 2 Scheduled, 3 Open, 4 Closed).</summary>
        public int State { get; set; }

        /// <summary>Gets or sets the publish time (UTC), or null for a Draft.</summary>
        public DateTime? PublishAt { get; set; }

        /// <summary>Gets or sets the closing date.</summary>
        public DateTime ClosingDate { get; set; }

        /// <summary>Gets or sets the number of openings.</summary>
        public int Openings { get; set; }

        /// <summary>Gets or sets the applications not opened yet (withdrawn ones left out).</summary>
        public int NotViewed { get; set; }

        /// <summary>Gets or sets the interviews that are not cancelled.</summary>
        public int InterviewCount { get; set; }

        /// <summary>Gets or sets the invitations sent for the job (any status).</summary>
        public int InvitationCount { get; set; }

        /// <summary>Gets or sets the people who opened the employer's website link (D4-9).</summary>
        public int WebsiteClicks { get; set; }

        /// <summary>Gets or sets the people who marked "I applied" on the employer's website (a count only).</summary>
        public int WebsiteApplied { get; set; }
    }

    /// <summary>
    /// The application columns the Applicant and the Interview Report share.
    /// </summary>
    public class ReportApplicantRefResult
    {
        /// <summary>Gets or sets the application id.</summary>
        public int ApplicationId { get; set; }

        /// <summary>Gets or sets the job id.</summary>
        public int JobId { get; set; }

        /// <summary>Gets or sets the job title.</summary>
        public string JobTitle { get; set; } = string.Empty;

        /// <summary>Gets or sets the applicant's name (the name the application was sent with); in an export null for a minor (the service writes "An applicant").</summary>
        public string? ApplicantName { get; set; }

        /// <summary>Gets or sets a value indicating whether the applicant is under 18 now (the live rule of fn_AccountUnderAge).</summary>
        public bool IsUnderAge { get; set; }
    }

    /// <summary>
    /// One row of the Applicant Report (D9-9). Never the cover letter, answers, notes, messages, résumé or file names, or the profile.
    /// </summary>
    public class ApplicantReportRowResult: ReportApplicantRefResult
    {
        /// <summary>Gets or sets the name of the hiring unit.</summary>
        public string HiringName { get; set; } = string.Empty;

        /// <summary>Gets or sets when the application was sent (UTC).</summary>
        public DateTime AppliedAt { get; set; }

        /// <summary>Gets or sets the status (1 Applied, 2 Shortlisted, 3 Selected, 4 Not Selected, 5 Withdrawn).</summary>
        public int Status { get; set; }

        /// <summary>Gets or sets when the status last changed (UTC).</summary>
        public DateTime StatusChangedAt { get; set; }

        /// <summary>Gets or sets when the unit first opened the application (UTC), or null.</summary>
        public DateTime? FirstViewedAt { get; set; }

        /// <summary>Gets or sets a value indicating whether the unit marked the application not qualified.</summary>
        public bool IsNotQualified { get; set; }

        /// <summary>Gets or sets the interviews that are not cancelled.</summary>
        public int InterviewCount { get; set; }

        /// <summary>Gets or sets the start of the soonest future Proposed or Accepted interview (UTC), or null (always null for a withdrawn application).</summary>
        public DateTime? NextInterviewAt { get; set; }

        /// <summary>Gets or sets a value indicating whether the unit invited the person to the job.</summary>
        public bool FromInvitation { get; set; }
    }

    /// <summary>
    /// One row of the Applicant Report export (D9-10.5): the row with the e-mail the person sent with the application, only for an adult whose application is
    /// not withdrawn (null otherwise). Never sent as JSON.
    /// </summary>
    public class ApplicantReportExportRowResult: ApplicantReportRowResult
    {
        /// <summary>Gets or sets the e-mail of the application, or null.</summary>
        public string? Email { get; set; }
    }

    /// <summary>
    /// One row of the Interview Report (D9-9). Never the place, the meeting link or a note.
    /// </summary>
    public class InterviewReportRowResult: ReportApplicantRefResult
    {
        /// <summary>Gets or sets the interview id.</summary>
        public int InterviewId { get; set; }

        /// <summary>Gets or sets the start (UTC).</summary>
        public DateTime StartsAt { get; set; }

        /// <summary>Gets or sets the IANA time zone the interview was proposed in.</summary>
        public string TimeZoneId { get; set; } = string.Empty;

        /// <summary>Gets or sets the length in minutes.</summary>
        public int DurationMinutes { get; set; }

        /// <summary>Gets or sets the mode (1 in person, 2 online, 3 phone).</summary>
        public int Mode { get; set; }

        /// <summary>Gets or sets the status (1 Proposed, 2 Accepted, 3 Another Time Asked, 4 Cancelled).</summary>
        public int Status { get; set; }

        /// <summary>Gets or sets the name of the colleague who proposed it (read live).</summary>
        public string ProposedByName { get; set; } = string.Empty;

        /// <summary>Gets or sets when it was proposed (UTC).</summary>
        public DateTime ProposedAt { get; set; }

        /// <summary>Gets or sets when the applicant answered (UTC), or null.</summary>
        public DateTime? AnsweredAt { get; set; }
    }
}
