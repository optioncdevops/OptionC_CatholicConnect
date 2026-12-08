namespace CatholicConnect.JobPortal.Infrastructure.Enums
{
    /// <summary>
    /// The Result code of JobPortal.usp_Dashboard_Manage (script 791, phase JP9 D9-16). Kept in its own file beside JobPortalEnums.cs.
    /// </summary>
    public enum DashboardStatus
    {
        /// <summary>The account is not a current Poster (action 1) or Job Seeker (action 2).</summary>
        NotAllowed = -2,

        /// <summary>Done.</summary>
        Done = 1
    }

    /// <summary>
    /// The Result code of JobPortal.usp_Report_Manage (scripts 792 and 793, phase JP9 D9-16).
    /// </summary>
    public enum ReportStatus
    {
        /// <summary>The job filter is not a job of the poster's unit (another unit's, deleted or unknown: one answer).</summary>
        JobNotFound = -1,

        /// <summary>The account is not a current Poster.</summary>
        NotAllowed = -2,

        /// <summary>A filter breaks a rule (dates reversed, the interview range missing or too long, a page below 1).</summary>
        Invalid = -3,

        /// <summary>The export would hold more rows than ReportLimits.ExportMaxRows (no row is read).</summary>
        TooManyRows = -4,

        /// <summary>Done.</summary>
        Done = 1
    }

    /// <summary>
    /// The three poster reports (the ActionId of usp_Report_Manage and the kind written in the export log line, D9-14).
    /// </summary>
    public enum ReportKind
    {
        /// <summary>The Job Report.</summary>
        Job = 1,

        /// <summary>The Applicant Report.</summary>
        Applicant = 2,

        /// <summary>The Interview Report.</summary>
        Interview = 3
    }
}
