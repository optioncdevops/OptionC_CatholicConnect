namespace CatholicConnect.JobPortal.Infrastructure.Models.Input.Report
{
    /// <summary>
    /// The base query of the three poster reports (phase JP9, PHASE.md D9-11): the paging, the search and the sort of PagedQueryDTO (page size at most
    /// ReportLimits.PageSizeMax). The export actions take the same query and ignore the page. Dates arrive as yyyy-MM-dd and the "to" dates are inclusive.
    /// </summary>
    public class ReportQueryDTO: PagedQueryDTO
    {
    }

    /// <summary>
    /// Query of ReportController.GetJobReport and ExportJobReport (D9-9): Search (a contained part of the title), the shown state, the publish dates, SortBy "1"
    /// published newest (default), "2" title A to Z, "3" closing date soonest, "4" most applications.
    /// </summary>
    public class JobReportQueryDTO: ReportQueryDTO
    {
        /// <summary>
        /// Gets or sets the shown state (1 Draft, 2 Scheduled, 3 Open, 4 Closed), or null for all.
        /// </summary>
        public int? State { get; set; }

        /// <summary>
        /// Gets or sets the first publish date, or null; Drafts are left out when a publish date is given.
        /// </summary>
        public DateTime? PostedFrom { get; set; }

        /// <summary>
        /// Gets or sets the last publish date (inclusive), or null.
        /// </summary>
        public DateTime? PostedTo { get; set; }
    }

    /// <summary>
    /// Query of ReportController.GetApplicantReport and ExportApplicantReport (D9-9): the job, the status, the applied dates, only the "not qualified" ones,
    /// Search (a contained part of the applicant's name), SortBy "1" applied newest (default), "2" applied oldest, "3" name A to Z, "4" job title then newest.
    /// </summary>
    public class ApplicantReportQueryDTO: ReportQueryDTO
    {
        /// <summary>
        /// Gets or sets the job id, or null for every job of the unit (a job of another unit answers 404).
        /// </summary>
        public int? JobId { get; set; }

        /// <summary>
        /// Gets or sets the application status (1 to 5), or null for all.
        /// </summary>
        public int? Status { get; set; }

        /// <summary>
        /// Gets or sets the first applied date, or null.
        /// </summary>
        public DateTime? AppliedFrom { get; set; }

        /// <summary>
        /// Gets or sets the last applied date (inclusive), or null.
        /// </summary>
        public DateTime? AppliedTo { get; set; }

        /// <summary>
        /// Gets or sets the "not qualified" filter: true for only the applications marked not qualified, false for only the others, null for all.
        /// </summary>
        public bool? NotQualified { get; set; }
    }

    /// <summary>
    /// Query of ReportController.GetInterviewReport and ExportInterviewReport (D9-9): the start dates (required, at most ReportLimits.InterviewRangeMaxDays
    /// apart), the job, the interview status and mode, SortBy "1" start soonest (default), "2" start latest, "3" applicant name. The search is not used.
    /// </summary>
    public class InterviewReportQueryDTO: ReportQueryDTO
    {
        /// <summary>
        /// Gets or sets the job id, or null for every job of the unit (a job of another unit answers 404).
        /// </summary>
        public int? JobId { get; set; }

        /// <summary>
        /// Gets or sets the interview status (1 Proposed, 2 Accepted, 3 Another Time Asked, 4 Cancelled), or null for all.
        /// </summary>
        public int? Status { get; set; }

        /// <summary>
        /// Gets or sets the interview mode (1 in person, 2 online, 3 phone), or null for all.
        /// </summary>
        public int? Mode { get; set; }

        /// <summary>
        /// Gets or sets the first start date (required).
        /// </summary>
        public DateTime? StartsFrom { get; set; }

        /// <summary>
        /// Gets or sets the last start date (required, inclusive).
        /// </summary>
        public DateTime? StartsTo { get; set; }
    }
}
