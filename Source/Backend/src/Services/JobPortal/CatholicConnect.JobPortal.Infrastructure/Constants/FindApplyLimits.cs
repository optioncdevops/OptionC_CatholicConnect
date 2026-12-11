namespace CatholicConnect.JobPortal.Infrastructure.Constants
{
    /// <summary>
    /// Limits of Find Jobs, the job page and the employer page (phase JP4, PHASE.md D4-2 to D4-4; scripts 709, 713 to 715), shared by the validators and the
    /// parameter sizes of the repository (rule 0.20). JobPortal.usp_JobSearch_Manage checks the lists again in SQL.
    /// </summary>
    public static class JobSearchLimits
    {
        /// <summary>The most rows of one page of every JP4 list (the frontend asks for at most this many).</summary>
        public const int PageSizeMax = 50;
        /// <summary>The longest search text of Find Jobs.</summary>
        public const int SearchMaxLength = 100;
        /// <summary>The sort of Find Jobs: newest first (the default).</summary>
        public const string SortNewest = "1";
        /// <summary>The sort of Find Jobs: closing soon (closing date, then newest).</summary>
        public const string SortClosingSoon = "2";
        /// <summary>The sort of Find Jobs: title A to Z.</summary>
        public const string SortTitle = "3";
        /// <summary>The sort values Find Jobs accepts (the procedure's CASE whitelist).</summary>
        public static readonly IReadOnlyCollection<string> SortValues = [SortNewest, SortClosingSoon, SortTitle];
        /// <summary>The "posted within" choices, in days.</summary>
        public static readonly IReadOnlyCollection<int> PostedWithinDays = [1, 7, 30];
        /// <summary>The "closing within" choices, in days.</summary>
        public static readonly IReadOnlyCollection<int> ClosingWithinDays = [7];
        /// <summary>The most employment type ids of one search (there are six employment types).</summary>
        public const int EmploymentTypeIdsMax = 6;
        /// <summary>The most workplace type ids of one search (there are three workplace types).</summary>
        public const int WorkplaceTypeIdsMax = 3;
        /// <summary>The longest JSON id list the procedure reads (@ListMaxLength of usp_JobSearch_Manage).</summary>
        public const int IdListMaxLength = 200;
    }

    /// <summary>
    /// Limits of Saved Jobs (phase JP4, PHASE.md D4-5; script 710).
    /// </summary>
    public static class SavedJobLimits
    {
        /// <summary>The most saved jobs of one account (@SavedMax of usp_SavedJob_Manage).</summary>
        public const int SavedMax = 200;
    }

    /// <summary>
    /// Limits of Easy Apply and My Applications (phase JP4, PHASE.md D4-8 to D4-11; script 711), shared by the validators, the controller and the parameter sizes
    /// of the repository. JobPortal.usp_Application_Manage checks every value again against the job's questions.
    /// </summary>
    public static class ApplicationLimits
    {
        /// <summary>The longest cover letter (plain text).</summary>
        public const int CoverLetterMaxLength = 4000;
        /// <summary>The longest answer text (a long-text answer; a short text is checked to 300 by the procedure).</summary>
        public const int AnswerMaxLength = 4000;
        /// <summary>The most answers of one application (the most questions of a form).</summary>
        public const int AnswersMax = FormLimits.QuestionsMax;
        /// <summary>The most options of one answer (the most options of a question).</summary>
        public const int OptionsMax = FormLimits.OptionsMax;
        /// <summary>The most file answers of one application (one per File question).</summary>
        public const int FileAnswersMax = FormLimits.QuestionsMax;
        /// <summary>The longest "answers" JSON text accepted before it is read (@AnswersMaxLength of usp_Application_Manage).</summary>
        public const int AnswersJsonMaxLength = 600_000;
        /// <summary>The longest display name of a stored file (column JobPortal.ApplicationFile.DisplayName).</summary>
        public const int FileDisplayNameMaxLength = 255;
        /// <summary>
        /// The largest request body of Apply, in bytes (50 MB, [RequestSizeLimit] and the multipart limit): a résumé and every file answer at 5 MB each with the
        /// multipart overhead fit; a larger body is cut off with 413 before it is read.
        /// </summary>
        public const long RequestMaxBytes = 50L * 1024 * 1024;
        /// <summary>The largest JSON body of MarkExternalApplied, in bytes.</summary>
        public const int MarkRequestMaxBytes = 1024;
        /// <summary>The lowest application status (ApplicationStatus.Applied).</summary>
        public const int StatusMin = (int)ApplicationStatus.Applied;
        /// <summary>The highest application status (ApplicationStatus.Withdrawn).</summary>
        public const int StatusMax = (int)ApplicationStatus.Withdrawn;
    }
}
