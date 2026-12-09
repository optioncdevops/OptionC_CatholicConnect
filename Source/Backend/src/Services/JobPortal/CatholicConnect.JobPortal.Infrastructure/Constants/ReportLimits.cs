namespace CatholicConnect.JobPortal.Infrastructure.Constants
{
    /// <summary>
    /// Limits of the dashboards and the poster reports (phase JP9, PHASE.md D9-9, D9-11, D9-17; scripts 791 to 793), shared by the validators and the parameters
    /// the report repository passes to the procedure (the D5-16 pattern), so SQL and the API check the same value.
    /// </summary>
    public static class ReportLimits
    {
        /// <summary>The most rows of one export (D9-11, the Donor value and the owner's expected volume); more answers 422.</summary>
        public const int ExportMaxRows = 10_000;

        /// <summary>The most rows of one report page.</summary>
        public const int PageSizeMax = 50;

        /// <summary>The longest search text (a job title or an applicant's name, after trimming).</summary>
        public const int SearchMaxLength = 100;

        /// <summary>The most days between Starts From and Starts To of the Interview Report.</summary>
        public const int InterviewRangeMaxDays = 366;

        /// <summary>The earliest date a report date filter may hold (review fix S2, script 794 @DateMin); an earlier date answers 400 (and -3 at the procedure).</summary>
        public static readonly DateTime DateMin = new(2000, 1, 1, 0, 0, 0, DateTimeKind.Unspecified);

        /// <summary>The latest date a report date filter may hold (review fix S2, script 794 @DateMax); a later date answers 400 (and -3 at the procedure).</summary>
        public static readonly DateTime DateMax = new(2100, 12, 31, 0, 0, 0, DateTimeKind.Unspecified);

        /// <summary>The lowest shown job state (JobState.Draft).</summary>
        public const int StateMin = (int)JobState.Draft;

        /// <summary>The highest shown job state (JobState.Closed).</summary>
        public const int StateMax = (int)JobState.Closed;

        /// <summary>The lowest application status (ApplicationStatus.Applied).</summary>
        public const int ApplicationStatusMin = (int)ApplicationStatus.Applied;

        /// <summary>The highest application status (ApplicationStatus.Withdrawn).</summary>
        public const int ApplicationStatusMax = (int)ApplicationStatus.Withdrawn;

        /// <summary>The lowest interview status (InterviewStatus.Proposed).</summary>
        public const int InterviewStatusMin = (int)InterviewStatus.Proposed;

        /// <summary>The highest interview status (InterviewStatus.Cancelled).</summary>
        public const int InterviewStatusMax = (int)InterviewStatus.Cancelled;

        /// <summary>The lowest interview mode (InterviewMode.InPerson).</summary>
        public const int ModeMin = (int)InterviewMode.InPerson;

        /// <summary>The highest interview mode (InterviewMode.Phone).</summary>
        public const int ModeMax = (int)InterviewMode.Phone;

        /// <summary>The sort values of the Job Report: "1" published newest (default), "2" title A to Z, "3" closing date soonest, "4" most applications.</summary>
        public static readonly IReadOnlyCollection<string> JobSortValues = ["1", "2", "3", "4"];

        /// <summary>The sort values of the Applicant Report: "1" applied newest (default), "2" applied oldest, "3" name A to Z, "4" job title then newest.</summary>
        public static readonly IReadOnlyCollection<string> ApplicantSortValues = ["1", "2", "3", "4"];

        /// <summary>The sort values of the Interview Report: "1" start soonest (default), "2" start latest, "3" applicant name.</summary>
        public static readonly IReadOnlyCollection<string> InterviewSortValues = ["1", "2", "3"];
    }
}
