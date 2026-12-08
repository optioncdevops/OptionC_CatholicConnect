namespace CatholicConnect.JobPortal.API.Constants
{
    /// <summary>
    /// The action names of the phase JP9 poster reports (ReportController). They belong in ApiActionName.JobPortal of CatholicConnect.Unified (rule 0.22); this
    /// build was not allowed to change a shared project, so they are kept here as HiringActionName, AlertActionName and TalentActionName are (a recorded
    /// deviation, known-deviations.md). The values are the action names, so the routes do not change when they move.
    /// </summary>
    public static class ReportActionName
    {
        /// <summary>Returns one page of the Job Report.</summary>
        public const string GetJobReport = nameof(GetJobReport);

        /// <summary>Returns the Job Report as an Excel workbook.</summary>
        public const string ExportJobReport = nameof(ExportJobReport);

        /// <summary>Returns one page of the Applicant Report.</summary>
        public const string GetApplicantReport = nameof(GetApplicantReport);

        /// <summary>Returns the Applicant Report as an Excel workbook.</summary>
        public const string ExportApplicantReport = nameof(ExportApplicantReport);

        /// <summary>Returns one page of the Interview Report.</summary>
        public const string GetInterviewReport = nameof(GetInterviewReport);

        /// <summary>Returns the Interview Report as an Excel workbook.</summary>
        public const string ExportInterviewReport = nameof(ExportInterviewReport);
    }
}
