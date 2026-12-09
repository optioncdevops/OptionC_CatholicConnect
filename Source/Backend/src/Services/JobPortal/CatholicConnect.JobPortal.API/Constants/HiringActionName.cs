namespace CatholicConnect.JobPortal.API.Constants
{
    /// <summary>
    /// The action names of the phase JP5 hiring actions (ApplicantController, NoticeController and the four seeker actions of ApplicationController). They belong
    /// in ApiActionName.JobPortal of CatholicConnect.Unified (rule 0.22); the JP5 build was not allowed to change a shared project, so they are kept here until
    /// they are moved there in one change (a recorded deviation, known-deviations.md). The values are the action names, so the routes do not change when they move.
    /// </summary>
    public static class HiringActionName
    {
        /// <summary>Returns the job, its openings and the count of each status of its applications for a poster of the unit (ApplicantController).</summary>
        public const string GetApplicantCounts = nameof(GetApplicantCounts);

        /// <summary>Returns one page of the applicants of a job of the poster's unit (ApplicantController).</summary>
        public const string GetApplicants = nameof(GetApplicants);

        /// <summary>Returns one applicant of the poster's unit and marks it viewed (ApplicantController).</summary>
        public const string GetApplicant = nameof(GetApplicant);

        /// <summary>Returns the résumé or a file answer of an applicant of the poster's unit (ApplicantController).</summary>
        public const string GetApplicantFile = nameof(GetApplicantFile);

        /// <summary>Changes the status of an application of the poster's unit (ApplicantController).</summary>
        public const string ChangeApplicantStatus = nameof(ChangeApplicantStatus);

        /// <summary>Adds a private note of the poster's unit to an application (ApplicantController).</summary>
        public const string AddApplicantNote = nameof(AddApplicantNote);

        /// <summary>Returns one page of the messages of an application for a poster of the unit (ApplicantController).</summary>
        public const string GetApplicantMessages = nameof(GetApplicantMessages);

        /// <summary>Sends a message of the employer on an application (ApplicantController).</summary>
        public const string SendApplicantMessage = nameof(SendApplicantMessage);

        /// <summary>Proposes an interview on a shortlisted application (ApplicantController).</summary>
        public const string ProposeInterview = nameof(ProposeInterview);

        /// <summary>Cancels an interview of the poster's unit (ApplicantController).</summary>
        public const string CancelInterview = nameof(CancelInterview);

        /// <summary>Returns one page of the messages of the signed-in Job Seeker's application (ApplicationController).</summary>
        public const string GetApplicationMessages = nameof(GetApplicationMessages);

        /// <summary>Sends a message of the signed-in Job Seeker on the own application (ApplicationController).</summary>
        public const string SendApplicationMessage = nameof(SendApplicationMessage);

        /// <summary>Accepts an interview proposal of the signed-in Job Seeker (ApplicationController).</summary>
        public const string AcceptInterview = nameof(AcceptInterview);

        /// <summary>Asks for another interview time on a proposal of the signed-in Job Seeker (ApplicationController).</summary>
        public const string AskAnotherTime = nameof(AskAnotherTime);

        /// <summary>Returns one page of the notices of the signed-in account (NoticeController).</summary>
        public const string GetNotices = nameof(GetNotices);

        /// <summary>Returns the number of unread notices of the signed-in account (NoticeController).</summary>
        public const string GetUnreadNoticeCount = nameof(GetUnreadNoticeCount);

        /// <summary>Marks one notice of the signed-in account read (NoticeController).</summary>
        public const string MarkNoticeRead = nameof(MarkNoticeRead);

        /// <summary>Marks every notice of the signed-in account read (NoticeController).</summary>
        public const string MarkAllNoticesRead = nameof(MarkAllNoticesRead);
    }
}
