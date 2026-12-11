namespace CatholicConnect.JobPortal.Application.Constants
{
    /// <summary>
    /// User-facing messages of the dashboards and the poster reports (phase JP9), in addition to JobPortalMessages (sentence case, rule 0.27). A feature catalog
    /// file beside JobPortalMessageCatalog.cs (rule 0.12 allows {Feature}MessageCatalog.cs). The validator texts name the field in Title Case inside a sentence,
    /// the wording the frontend previews.
    /// </summary>
    public static class ReportMessages
    {
        /// <summary>The export would hold more than ReportLimits.ExportMaxRows rows (422).</summary>
        public const string ReportTooManyRows = "Too many rows to export. Narrow the filters.";

        /// <summary>A filter breaks a rule of the procedure after the validator (422; the JP6 text).</summary>
        public const string ReportFilterInvalid = "Some filters are not valid. Check them and try again.";

        /// <summary>Validation: the shown state is not 1 to 4.</summary>
        public const string ReportStateInvalid = "Choose a state from the list.";

        /// <summary>Validation: the application or interview status is not in the list.</summary>
        public const string ReportStatusInvalid = "Choose a status from the list.";

        /// <summary>Validation: the interview mode is not 1 to 3.</summary>
        public const string ReportModeInvalid = "Choose a mode from the list.";

        /// <summary>Validation: the sort is not one of the report's values.</summary>
        public const string ReportSortInvalid = "Choose a sort from the list.";

        /// <summary>Validation: the job id is not above 0.</summary>
        public const string ReportJobInvalid = "Choose a job from the list.";

        /// <summary>Validation: Posted To is before Posted From.</summary>
        public const string PostedToBeforeFrom = "Posted To must be on or after Posted From.";

        /// <summary>Validation: Applied To is before Applied From.</summary>
        public const string AppliedToBeforeFrom = "Applied To must be on or after Applied From.";

        /// <summary>Validation: Starts From is missing.</summary>
        public const string StartsFromRequired = "Starts From is required.";

        /// <summary>Validation: Starts To is missing.</summary>
        public const string StartsToRequired = "Starts To is required.";

        /// <summary>Validation: Starts To is before Starts From.</summary>
        public const string StartsToBeforeFrom = "Starts To must be on or after Starts From.";

        /// <summary>Validation: Starts To is more than ReportLimits.InterviewRangeMaxDays days after Starts From.</summary>
        public const string StartsRangeTooLong = "Starts To must be at most 366 days after Starts From.";

        /// <summary>Validation: Posted From is outside ReportLimits.DateMin to ReportLimits.DateMax (review fix S2).</summary>
        public const string PostedFromOutOfRange = "Posted From must be between 2000-01-01 and 2100-12-31.";

        /// <summary>Validation: Posted To is outside ReportLimits.DateMin to ReportLimits.DateMax (review fix S2).</summary>
        public const string PostedToOutOfRange = "Posted To must be between 2000-01-01 and 2100-12-31.";

        /// <summary>Validation: Applied From is outside ReportLimits.DateMin to ReportLimits.DateMax (review fix S2).</summary>
        public const string AppliedFromOutOfRange = "Applied From must be between 2000-01-01 and 2100-12-31.";

        /// <summary>Validation: Applied To is outside ReportLimits.DateMin to ReportLimits.DateMax (review fix S2).</summary>
        public const string AppliedToOutOfRange = "Applied To must be between 2000-01-01 and 2100-12-31.";

        /// <summary>Validation: Starts From is outside ReportLimits.DateMin to ReportLimits.DateMax (review fix S2).</summary>
        public const string StartsFromOutOfRange = "Starts From must be between 2000-01-01 and 2100-12-31.";

        /// <summary>Validation: Starts To is outside ReportLimits.DateMin to ReportLimits.DateMax (review fix S2).</summary>
        public const string StartsToOutOfRange = "Starts To must be between 2000-01-01 and 2100-12-31.";
    }

    /// <summary>
    /// Log templates of the dashboards and the reports (phase JP9). Ids and counts only: never a name, an e-mail, a search text or a filter value (D9-14).
    /// </summary>
    public static class ReportLogMessages
    {
        /// <summary>A dashboard read failed: the account and the action (1 poster, 2 seeker).</summary>
        public const string DashboardFailed = "Dashboard {DashboardKind} of account {AccountId} failed.";

        /// <summary>A report read or export failed: the account and the report kind.</summary>
        public const string ReportFailed = "Report {ReportKind} of account {AccountId} failed.";

        /// <summary>The record of an export (Information): the account, the report kind and the row count only.</summary>
        public const string ReportExported = "Account {AccountId} exported report {ReportKind} with {RowCount} rows.";
    }

    /// <summary>
    /// The words of the report workbooks (phase JP9, D9-12, D9-13): titles, Title Case column headers, the state / status / mode words, Yes and No, the footer.
    /// One place, so a word changes once.
    /// </summary>
    public static class ReportTexts
    {
        /// <summary>The worksheet name of every export.</summary>
        public const string SheetName = "Report";

        /// <summary>The download name of the Job Report.</summary>
        public const string JobReportFileName = "JobReport.xlsx";

        /// <summary>The download name of the Applicant Report.</summary>
        public const string ApplicantReportFileName = "ApplicantReport.xlsx";

        /// <summary>The download name of the Interview Report.</summary>
        public const string InterviewReportFileName = "InterviewReport.xlsx";

        /// <summary>The title of the Job Report.</summary>
        public const string JobReportTitle = "Job Report";

        /// <summary>The title of the Applicant Report.</summary>
        public const string ApplicantReportTitle = "Applicant Report";

        /// <summary>The title of the Interview Report.</summary>
        public const string InterviewReportTitle = "Interview Report";

        /// <summary>The filter line: {0} the filters in words, separated by "; ".</summary>
        public static readonly CompositeFormat FiltersLine = CompositeFormat.Parse("Filters: {0}");

        /// <summary>The filter line when no filter is set.</summary>
        public const string NoFilters = "Filters: none";

        /// <summary>One filter in words: {0} the field, {1} the value.</summary>
        public static readonly CompositeFormat FilterPart = CompositeFormat.Parse("{0} {1}");

        /// <summary>The separator of the filters in the filter line.</summary>
        public const string FilterSeparator = "; ";

        /// <summary>The footer: {0} the UTC time, {1} the first and last name of the person who exported.</summary>
        public static readonly CompositeFormat Footer = CompositeFormat.Parse("Exported on {0} (UTC) by {1}");

        /// <summary>The value of a true flag.</summary>
        public const string Yes = "Yes";

        /// <summary>The value of a false flag.</summary>
        public const string No = "No";

        /// <summary>Filter and header: Search.</summary>
        public const string Search = "Search";

        /// <summary>
        /// The filter part of the Applicant Report export when a name search was used (review fix S1): the searched text is part of a person's name, so the file
        /// says only that a name search was applied, never the text.
        /// </summary>
        public const string SearchByNameUsed = "Search By Name: Yes";

        /// <summary>Filter and header: State.</summary>
        public const string State = "State";

        /// <summary>Filter: Posted From.</summary>
        public const string PostedFrom = "Posted From";

        /// <summary>Filter: Posted To.</summary>
        public const string PostedTo = "Posted To";

        /// <summary>Filter: Job (the id the poster chose).</summary>
        public const string Job = "Job";

        /// <summary>Filter and header: Status.</summary>
        public const string Status = "Status";

        /// <summary>Filter: Applied From.</summary>
        public const string AppliedFrom = "Applied From";

        /// <summary>Filter: Applied To.</summary>
        public const string AppliedTo = "Applied To";

        /// <summary>Filter: Not Qualified.</summary>
        public const string NotQualified = "Not Qualified";

        /// <summary>Filter: Starts From.</summary>
        public const string StartsFrom = "Starts From";

        /// <summary>Filter: Starts To.</summary>
        public const string StartsTo = "Starts To";

        /// <summary>Filter and header: Mode.</summary>
        public const string Mode = "Mode";

        /// <summary>Header: Job Title.</summary>
        public const string JobTitle = "Job Title";

        /// <summary>Header: Hiring For.</summary>
        public const string HiringFor = "Hiring For";

        /// <summary>Header: Published On (the publish time written as a date, D9-13).</summary>
        public const string PublishedOn = "Published On";

        /// <summary>Header: Closing Date.</summary>
        public const string ClosingDate = "Closing Date";

        /// <summary>Header: Openings.</summary>
        public const string Openings = "Openings";

        /// <summary>Header: Applied.</summary>
        public const string Applied = "Applied";

        /// <summary>Header: Shortlisted.</summary>
        public const string Shortlisted = "Shortlisted";

        /// <summary>Header: Selected.</summary>
        public const string Selected = "Selected";

        /// <summary>Header: Not Selected.</summary>
        public const string NotSelected = "Not Selected";

        /// <summary>Header: Withdrawn.</summary>
        public const string Withdrawn = "Withdrawn";

        /// <summary>Header: Total Applications.</summary>
        public const string TotalApplications = "Total Applications";

        /// <summary>Header: Not Yet Viewed.</summary>
        public const string NotViewed = "Not Yet Viewed";

        /// <summary>Header: Interviews.</summary>
        public const string Interviews = "Interviews";

        /// <summary>Header: Invitations.</summary>
        public const string Invitations = "Invitations";

        /// <summary>Header: Website Clicks.</summary>
        public const string WebsiteClicks = "Website Clicks";

        /// <summary>Header: Applied On Website.</summary>
        public const string WebsiteApplied = "Applied On Website";

        /// <summary>Header: Applicant.</summary>
        public const string Applicant = "Applicant";

        /// <summary>Header: Under 18.</summary>
        public const string UnderAge = "Under 18";

        /// <summary>Header: E-mail.</summary>
        public const string Email = "E-mail";

        /// <summary>Header: Applied On (UTC).</summary>
        public const string AppliedOn = "Applied On (UTC)";

        /// <summary>Header: Status Changed (UTC).</summary>
        public const string StatusChanged = "Status Changed (UTC)";

        /// <summary>Header: Viewed On (UTC).</summary>
        public const string ViewedOn = "Viewed On (UTC)";

        /// <summary>Header: Next Interview (UTC).</summary>
        public const string NextInterview = "Next Interview (UTC)";

        /// <summary>Header: Invited.</summary>
        public const string Invited = "Invited";

        /// <summary>Header: Starts (UTC).</summary>
        public const string Starts = "Starts (UTC)";

        /// <summary>Header: Time Zone.</summary>
        public const string TimeZone = "Time Zone";

        /// <summary>Header: Length (Minutes).</summary>
        public const string Length = "Length (Minutes)";

        /// <summary>Header: Proposed By.</summary>
        public const string ProposedBy = "Proposed By";

        /// <summary>Header: Proposed On (UTC).</summary>
        public const string ProposedOn = "Proposed On (UTC)";

        /// <summary>Header: Answered On (UTC).</summary>
        public const string AnsweredOn = "Answered On (UTC)";

        /// <summary>The words of the shown job states (JobState).</summary>
        public static readonly IReadOnlyDictionary<int, string> StateWords = new Dictionary<int, string>
        {
            [(int)JobState.Draft] = "Draft",
            [(int)JobState.Scheduled] = "Scheduled",
            [(int)JobState.Open] = "Open",
            [(int)JobState.Closed] = "Closed"
        };

        /// <summary>The words of the application statuses (ApplicationStatus).</summary>
        public static readonly IReadOnlyDictionary<int, string> ApplicationStatusWords = new Dictionary<int, string>
        {
            [(int)ApplicationStatus.Applied] = "Applied",
            [(int)ApplicationStatus.Shortlisted] = "Shortlisted",
            [(int)ApplicationStatus.Selected] = "Selected",
            [(int)ApplicationStatus.NotSelected] = "Not Selected",
            [(int)ApplicationStatus.Withdrawn] = "Withdrawn"
        };

        /// <summary>The words of the interview statuses (InterviewStatus).</summary>
        public static readonly IReadOnlyDictionary<int, string> InterviewStatusWords = new Dictionary<int, string>
        {
            [(int)InterviewStatus.Proposed] = "Proposed",
            [(int)InterviewStatus.Accepted] = "Accepted",
            [(int)InterviewStatus.AnotherTimeAsked] = "Another Time Asked",
            [(int)InterviewStatus.Cancelled] = "Canceled"
        };

        /// <summary>The words of the interview modes (InterviewMode).</summary>
        public static readonly IReadOnlyDictionary<int, string> ModeWords = new Dictionary<int, string>
        {
            [(int)InterviewMode.InPerson] = "In Person",
            [(int)InterviewMode.Online] = "Online",
            [(int)InterviewMode.Phone] = "Phone"
        };
    }
}
