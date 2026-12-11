namespace CatholicConnect.JobPortal.Infrastructure
{
    /// <summary>
    /// SQL parameter names of the JobPortal microservice, used by the SQL texts (QueryText.cs) and the stored procedures
    /// (StoredProcedure.cs). Only parameter names live here: no SQL text, no procedure names.
    /// The names are grouped in nested static classes, the way the message catalog groups its texts:
    /// - Common: the parameters every procedure of every controller of this service can take (ActionId and the paging parameters), and any
    ///   parameter that two or more controllers of this service use. Use it as Params.Common.ActionId.
    /// - One class per API controller, named like the controller without the Controller suffix (JobPortal for JobPortalController), that holds the
    ///   parameters only that controller's procedures take. Use it as Params.JobPortal.Id. Add a class when a controller is added.
    /// Rules:
    /// - The value is the parameter name exactly as it is written in SQL Server, with the leading @.
    /// - One constant per parameter, named after it without the @ (for example Id, Status, PageNumber).
    /// - A parameter is declared once: in Common when two or more controllers use it, otherwise in the class of its controller.
    /// - ActionId is the first parameter of every procedure that serves more than one action; its value is always a DefaultNumber
    ///   member (CatholicConnect.Unified.Enums), never a literal number.
    /// </summary>
    /// <example>
    /// <code>
    /// // in the repository:
    /// var parameters = new DynamicParameters();
    /// parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
    /// parameters.Add(Params.JobPortal.Id, id, DbType.Int32);
    /// </code>
    /// </example>
    public static class Params
    {
        /// <summary>
        /// Parameters shared by every controller of the JobPortal microservice: the action selector and the server-side list parameters
        /// (the fields of PagedQueryDTO).
        /// </summary>
        public static class Common
        {
            /// <summary>The action the stored procedure performs; pass a DefaultNumber member, for example (int)DefaultNumber.One for an insert.</summary>
            public const string ActionId = "@ActionId";

            /// <summary>The page to return, starting at 1 (PagedQueryDTO.PageNumber).</summary>
            public const string PageNumber = "@PageNumber";

            /// <summary>The number of rows in a page (PagedQueryDTO.PageSize).</summary>
            public const string PageSize = "@PageSize";

            /// <summary>The search text, or NULL for no search (PagedQueryDTO.Search).</summary>
            public const string Search = "@Search";

            /// <summary>The sort column name, matched against a whitelist in the procedure (PagedQueryDTO.SortBy).</summary>
            public const string SortBy = "@SortBy";

            /// <summary>1 for a descending sort, 0 for ascending (PagedQueryDTO.SortDescending).</summary>
            public const string SortDescending = "@SortDescending";

            /// <summary>The id of the row an action works on (JobPortal.Account.Id for the Authentication procedures, JobPortal.Job.Id for the Job procedures).</summary>
            public const string Id = "@Id";

            /// <summary>The signed-in Job Portal account (UserContextData.UserId): the procedures read the poster's unit from it (JobPortal.fn_PosterUnit).</summary>
            public const string AccountId = "@AccountId";

            /// <summary>The résumé mode of a job or a form template (1 Required, 2 Optional, 3 Hidden).</summary>
            public const string ResumeMode = "@ResumeMode";

            /// <summary>The cover letter mode of a job or a form template (1 Required, 2 Optional, 3 Hidden).</summary>
            public const string CoverLetterMode = "@CoverLetterMode";

            /// <summary>The questions of a job's form or a form template as a JSON array (usp_JobForm_Manage, usp_FormTemplate_Manage; script 694).</summary>
            public const string Questions = "@Questions";

            /// <summary>The name of a row: a form template (usp_FormTemplate_Manage), the display name of a résumé (usp_Resume_Manage), a job alert
            /// (usp_JobAlert_Manage 1 and 2, JobAlertController) or the lease of the background worker (usp_AlertRun_Manage, BackgroundJobService).</summary>
            public const string Name = "@Name";

            /// <summary>A server-chosen stored file name: a job-description file (usp_Job_Manage) or a résumé (usp_Resume_Manage).</summary>
            public const string FileName = "@FileName";

            /// <summary>Skill ids as a JSON array: of a job (usp_Job_Manage) or of a profile (usp_Profile_Manage).</summary>
            public const string SkillIds = "@SkillIds";

            /// <summary>Places as a JSON array: a job's audience {"PlaceKind","PlaceId"} (usp_JobAudience_Manage 2) or the Places I Would Work {"Kind","Id"}
            /// (usp_Preference_Manage 2).</summary>
            public const string Places = "@Places";

            /// <summary>The kind of place a picker lists (1 dioceses, 2 vicariates, 3 parishes; usp_JobAudience_Manage 3, usp_Preference_Manage 3).</summary>
            public const string PlaceKind = "@PlaceKind";

            /// <summary>The diocese a place picker is limited to (usp_JobAudience_Manage 3, usp_Preference_Manage 3), or the hiring diocese Find Jobs filters on
            /// (usp_JobSearch_Manage 2); NULL for none.</summary>
            public const string DioceseId = "@DioceseId";

            /// <summary>The kind of the hiring unit (1 diocese, 2 parish, 3 organization, 4 institution): of a job (usp_Job_Manage) or the Find Jobs filter
            /// (usp_JobSearch_Manage 2).</summary>
            public const string HiringKind = "@HiringKind";

            /// <summary>The category (dbo.InstitutionRoleCategory id): of a job (usp_Job_Manage) or the Find Jobs filter (usp_JobSearch_Manage 2).</summary>
            public const string CategoryId = "@CategoryId";

            /// <summary>Employment type ids as a JSON array: the preferences (usp_Preference_Manage 2) or the Find Jobs filter (usp_JobSearch_Manage 2).</summary>
            public const string EmploymentTypeIds = "@EmploymentTypeIds";

            /// <summary>Workplace type ids as a JSON array: the preferences (usp_Preference_Manage 2) or the Find Jobs filter (usp_JobSearch_Manage 2).</summary>
            public const string WorkplaceTypeIds = "@WorkplaceTypeIds";

            /// <summary>The job of an application, an apply form, an external link (ApplicationController), or of the applicant counts and list (ApplicantController).</summary>
            public const string JobId = "@JobId";

            /// <summary>A status: the My Applications filter (ApplicationController, 1 to 5, or NULL), the applicants list filter (1 to 5, NULL = the active ones) or the new status of a change (2 to 4) (ApplicantController).</summary>
            public const string Status = "@Status";

            /// <summary>The location of a job (JobController) or the place of an in-person or phone interview (usp_Interview_Manage 1, ApplicantController).</summary>
            public const string Location = "@Location";

            /// <summary>The length of a counting window in minutes: sign-in and password reset (SignInLimits.WindowMinutes, PasswordResetLimits.WindowMinutes; AuthenticationController) or the message rate (HiringLimits.MessageWindowMinutes; usp_ApplicationMessage_Manage 1).</summary>
            public const string WindowMinutes = "@WindowMinutes";

            /// <summary>A note: of the unit (usp_Applicant_Manage 1 and 2), of an interview proposal or cancellation, or the seeker's "times that suit me" (usp_Interview_Manage); plain text.</summary>
            public const string Note = "@Note";

            /// <summary>The longest note: of the unit (HiringLimits.NoteMaxLength, usp_Applicant_Manage) or of an interview proposal or cancellation (HiringLimits.InterviewNoteMaxLength, usp_Interview_Manage).</summary>
            public const string NoteMaxLength = "@NoteMaxLength";

            /// <summary>The message text (usp_ApplicationMessage_Manage 1; the poster through ApplicantController, the seeker through ApplicationController).</summary>
            public const string Body = "@Body";

            /// <summary>The longest message (HiringLimits.MessageMaxLength).</summary>
            public const string BodyMaxLength = "@BodyMaxLength";

            /// <summary>The most messages of a sender on one application in the window.</summary>
            public const string PerApplicationMax = "@PerApplicationMax";

            /// <summary>The most messages of a sender account in the window.</summary>
            public const string PerAccountMax = "@PerAccountMax";

            /// <summary>The most seeker messages in a row without a reply.</summary>
            public const string UnansweredMax = "@UnansweredMax";

            /// <summary>The start of the interview (UTC; usp_Interview_Manage 1).</summary>
            public const string StartsAt = "@StartsAt";

            /// <summary>The IANA time zone id the poster chose.</summary>
            public const string TimeZoneId = "@TimeZoneId";

            /// <summary>The length of an interview in minutes.</summary>
            public const string DurationMinutes = "@DurationMinutes";

            /// <summary>The interview mode (InterviewMode).</summary>
            public const string Mode = "@Mode";

            /// <summary>The https link of an online interview.</summary>
            public const string MeetingLink = "@MeetingLink";

            /// <summary>The seeker's answer to an interview (2 accept, 3 ask for another time; ApplicationController).</summary>
            public const string Answer = "@Answer";

            /// <summary>How far ahead an interview must start at least, in minutes.</summary>
            public const string MinLeadMinutes = "@MinLeadMinutes";

            /// <summary>How far ahead an interview may start at most, in days.</summary>
            public const string MaxAheadDays = "@MaxAheadDays";

            /// <summary>The shortest interview, in minutes.</summary>
            public const string DurationMin = "@DurationMin";

            /// <summary>The longest interview, in minutes.</summary>
            public const string DurationMax = "@DurationMax";

            /// <summary>The longest interview place.</summary>
            public const string LocationMaxLength = "@LocationMaxLength";

            /// <summary>The longest meeting link.</summary>
            public const string LinkMaxLength = "@LinkMaxLength";

            /// <summary>The longest answer note of the seeker.</summary>
            public const string AnswerNoteMaxLength = "@AnswerNoteMaxLength";

            /// <summary>The most interviews of one application.</summary>
            public const string InterviewsMax = "@InterviewsMax";

            /// <summary>The "not qualified" filter (NULL, 1, 0): the applicants list (usp_Applicant_Manage 5, ApplicantController) and the Applicant Report
            /// (usp_Report_Manage 2, ReportController); moved here from Params.Applicant when the second controller used it (phase JP9).</summary>
            public const string NotQualified = "@NotQualified";
        }

        /// <summary>
        /// Parameters of the JobPortalController procedures that no other controller uses; constants are added per feature.
        /// </summary>
        public static class JobPortal
        {
        }

        /// <summary>
        /// Parameters of the JobController procedure (JobPortal.usp_Job_Manage) that no other controller uses.
        /// </summary>
        public static class Job
        {
            /// <summary>The id of the hiring unit.</summary>
            public const string HiringId = "@HiringId";

            /// <summary>The Curia office of a diocese job.</summary>
            public const string CuriaOffice = "@CuriaOffice";

            /// <summary>The job title.</summary>
            public const string Title = "@Title";

            /// <summary>The employment type id.</summary>
            public const string EmploymentTypeId = "@EmploymentTypeId";

            /// <summary>The number of openings.</summary>
            public const string Openings = "@Openings";

            /// <summary>About the Role (sanitised HTML).</summary>
            public const string AboutRole = "@AboutRole";

            /// <summary>The responsibilities (sanitised HTML).</summary>
            public const string Responsibilities = "@Responsibilities";

            /// <summary>The required qualifications (sanitised HTML).</summary>
            public const string RequiredQualifications = "@RequiredQualifications";

            /// <summary>The preferred qualifications (sanitised HTML).</summary>
            public const string PreferredQualifications = "@PreferredQualifications";

            /// <summary>The benefits (sanitised HTML).</summary>
            public const string Benefits = "@Benefits";

            /// <summary>The experience level id.</summary>
            public const string ExperienceLevelId = "@ExperienceLevelId";

            /// <summary>The education level id.</summary>
            public const string EducationLevelId = "@EducationLevelId";

            /// <summary>The workplace type id.</summary>
            public const string WorkplaceTypeId = "@WorkplaceTypeId";

            /// <summary>The lowest salary.</summary>
            public const string SalaryFrom = "@SalaryFrom";

            /// <summary>The highest salary.</summary>
            public const string SalaryTo = "@SalaryTo";

            /// <summary>The currency code.</summary>
            public const string CurrencyCode = "@CurrencyCode";

            /// <summary>The salary period (1 hour, 2 month, 3 year).</summary>
            public const string SalaryPer = "@SalaryPer";

            /// <summary>Whether seekers see the salary.</summary>
            public const string ShowSalary = "@ShowSalary";

            /// <summary>The start date.</summary>
            public const string StartDate = "@StartDate";

            /// <summary>The closing date (also the new closing date of a reopen).</summary>
            public const string ClosingDate = "@ClosingDate";

            /// <summary>The contact person's name.</summary>
            public const string ContactName = "@ContactName";

            /// <summary>The contact e-mail.</summary>
            public const string ContactEmail = "@ContactEmail";

            /// <summary>The contact phone.</summary>
            public const string ContactPhone = "@ContactPhone";

            /// <summary>How to apply (1 in Job Portal, 2 on the employer's website).</summary>
            public const string ApplyMethod = "@ApplyMethod";

            /// <summary>The https link of the employer's application page.</summary>
            public const string ApplyUrl = "@ApplyUrl";

            /// <summary>The languages as a JSON array.</summary>
            public const string Languages = "@Languages";

            /// <summary>The stated requirements as a JSON array.</summary>
            public const string Requirements = "@Requirements";

            /// <summary>The publish moment (UTC); NULL publishes now.</summary>
            public const string PublishAt = "@PublishAt";

            /// <summary>The name the job-description file is downloaded as.</summary>
            public const string FileTitle = "@FileTitle";

            /// <summary>The state filter of My Jobs (1 Draft, 2 Scheduled, 3 Open, 4 Closed).</summary>
            public const string State = "@State";

            /// <summary>Whether people who want to work in the job's places may also see it (JobPortal.Job.OpenToMovers, JP-D12; usp_JobAudience_Manage 2).</summary>
            public const string OpenToMovers = "@OpenToMovers";

            /// <summary>The groups of a job's audience as a JSON array of {GroupKind, GroupId} (usp_JobAudience_Manage 2, phase JP8).</summary>
            public const string Groups = "@Groups";

            /// <summary>The version of the job read by GetJobAudience, sent back by the save (usp_JobAudience_Manage 2, script 778).</summary>
            public const string Version = "@Version";

            /// <summary>The kind of group the group picker lists (usp_JobAudience_Manage 4, phase JP8).</summary>
            public const string GroupKind = "@GroupKind";
        }

        /// <summary>
        /// Parameters of the FormTemplateController procedure (JobPortal.usp_FormTemplate_Manage) that no other controller uses; its @Name (the template name,
        /// unique per unit among live templates) is Common.Name since JP3 shares it.
        /// </summary>
        public static class FormTemplate
        {
        }

        /// <summary>
        /// Parameters of the EmployerController procedure (JobPortal.usp_Employer_Manage) that no other controller uses.
        /// </summary>
        public static class Employer
        {
            /// <summary>The about text of the employer (sanitised HTML).</summary>
            public const string About = "@About";

            /// <summary>The website of the employer.</summary>
            public const string Website = "@Website";

            /// <summary>The stored name of the logo; NULL removes it.</summary>
            public const string LogoFileName = "@LogoFileName";
        }

        /// <summary>
        /// Parameters of the AuthenticationController procedures and queries (JobPortal.usp_Account_Manage, QueryText.OrganizationUsersByEmail,
        /// JobPortal.usp_Authentication_SignIn, JobPortal.usp_PasswordReset_Manage).
        /// </summary>
        public static class Authentication
        {
            /// <summary>The e-mail CFR proved, or the e-mail typed on the sign-in and forgot-password forms.</summary>
            public const string Email = "@Email";

            /// <summary>The organization users of the e-mail read from optionccom_ed, as a JSON array (ActionId 1).</summary>
            public const string OrganizationUsers = "@OrganizationUsers";

            /// <summary>The password typed on the sign-in form; checked in SQL Server only (dbo.fn_PasswordMatches), never logged.</summary>
            public const string Password = "@Password";

            /// <summary>The wrong passwords within the window that lock an e-mail (SignInLimits.MaxFailures).</summary>
            public const string MaxFailures = "@MaxFailures";

            /// <summary>How long a locked e-mail stays locked, in minutes (SignInLimits.LockMinutes).</summary>
            public const string LockMinutes = "@LockMinutes";

            /// <summary>The SHA-256 of a reset token as lower-case hexadecimal (the token itself is never stored).</summary>
            public const string TokenHash = "@TokenHash";

            /// <summary>The new password of a reset; encrypted in SQL Server (dbo.usp_Password_Encrypt), never logged.</summary>
            public const string NewPassword = "@NewPassword";

            /// <summary>The minutes a reset token stays valid (PasswordResetLimits.ExpiryMinutes).</summary>
            public const string ExpiryMinutes = "@ExpiryMinutes";

            /// <summary>The most reset tokens one user can be sent within the window (PasswordResetLimits.MaxRequests).</summary>
            public const string MaxRequests = "@MaxRequests";

            /// <summary>The dbo.UserDetails id the password check matched (JobPortal.usp_Account_PasswordSignIn).</summary>
            public const string UserId = "@UserId";
        }

        /// <summary>
        /// Parameters of the ProfileController procedure (JobPortal.usp_Profile_Manage, script 704) that no other controller uses.
        /// </summary>
        public static class Profile
        {
            /// <summary>The headline of the profile (plain text).</summary>
            public const string Headline = "@Headline";

            /// <summary>The about text of the profile (plain text).</summary>
            public const string About = "@About";

            /// <summary>The list of a profile section as a JSON array (experiences, education, certifications, languages or badge choices).</summary>
            public const string Items = "@Items";
        }

        /// <summary>
        /// Parameters of the ResumeController procedure (JobPortal.usp_Resume_Manage, script 705) that no other controller uses.
        /// </summary>
        public static class Resume
        {
            /// <summary>The type of a résumé ("pdf", "doc", "docx").</summary>
            public const string FileType = "@FileType";

            /// <summary>The size of a résumé file in bytes.</summary>
            public const string SizeBytes = "@SizeBytes";
        }

        /// <summary>
        /// Parameters of the PreferenceController procedure (JobPortal.usp_Preference_Manage, script 706) that no other controller uses.
        /// </summary>
        public static class Preference
        {
            /// <summary>Open to Work (1 only for an adult account).</summary>
            public const string OpenToWork = "@OpenToWork";
        }

        /// <summary>
        /// Parameters of the JobSearchController procedure (JobPortal.usp_JobSearch_Manage, scripts 709, 713 to 715) that no other controller uses.
        /// </summary>
        public static class JobSearch
        {
            /// <summary>Find Jobs: only jobs published within this many days (1, 7 or 30), or NULL.</summary>
            public const string PostedWithinDays = "@PostedWithinDays";

            /// <summary>Find Jobs: only jobs closing within this many days (7), or NULL.</summary>
            public const string ClosingWithinDays = "@ClosingWithinDays";

            /// <summary>The kind of a posting unit of the employer page (1 diocese, 2 parish, 3 organization).</summary>
            public const string UnitKind = "@UnitKind";

            /// <summary>The id of a posting unit of the employer page.</summary>
            public const string UnitId = "@UnitId";
        }

        /// <summary>
        /// Parameters of the SavedJobController procedure (JobPortal.usp_SavedJob_Manage, script 710) that no other controller uses: none (it takes the job as
        /// Common.Id and the paging of Common).
        /// </summary>
        public static class SavedJob
        {
        }

        /// <summary>
        /// Parameters of the ApplicationController procedures (JobPortal.usp_Application_Manage, script 711, and usp_ExternalApply_Manage, script 712) that no other
        /// controller uses.
        /// </summary>
        public static class Application
        {
            /// <summary>The cover letter of an application (plain text).</summary>
            public const string CoverLetter = "@CoverLetter";

            /// <summary>The answers of an application as a JSON array of {"QuestionId", "Value", "OptionIds"}.</summary>
            public const string Answers = "@Answers";

            /// <summary>The stored files of an application as a JSON array of {"Kind", "QuestionId", "FileName", "DisplayName", "FileType", "SizeBytes"}.</summary>
            public const string Files = "@Files";

            /// <summary>"I applied" set (1) or cleared (0) on a job of the employer's website.</summary>
            public const string Applied = "@Applied";
        }

        /// <summary>
        /// Parameters of the ApplicantController poster procedure (JobPortal.usp_Applicant_Manage, scripts 719, 724 and 725) that no other controller uses. Its
        /// @JobId, @Status, @Note and @NoteMaxLength, and every parameter of the message and interview procedures (usp_ApplicationMessage_Manage,
        /// usp_Interview_Manage, which the ApplicantController and the ApplicationController both reach through the hiring repository), are in Common.
        /// </summary>
        public static class Applicant
        {
            /// <summary>The ApplicationFile row of an applicant file download.</summary>
            public const string FileId = "@FileId";

            /// <summary>The status the poster saw (the race guard of D5-6).</summary>
            public const string ExpectedStatus = "@ExpectedStatus";

            /// <summary>The "not yet viewed" filter (1 = only not opened).</summary>
            public const string NotViewed = "@NotViewed";

            /// <summary>The most notes of one application (HiringLimits.NotesMax).</summary>
            public const string NotesMax = "@NotesMax";
        }

        /// <summary>
        /// Parameters of the NoticeController procedure (JobPortal.usp_Notice_Manage, script 722) that no other controller uses.
        /// </summary>
        public static class Notice
        {
            /// <summary>Only the unread notices (1) or all (0).</summary>
            public const string UnreadOnly = "@UnreadOnly";
        }

        /// <summary>
        /// Parameters of the JobAlertController procedure (JobPortal.usp_JobAlert_Manage, script 728) that no other controller uses. Its search and filters
        /// (@Search, @CategoryId, @EmploymentTypeIds, @WorkplaceTypeIds, @HiringKind, @DioceseId) and @Name are in Common.
        /// </summary>
        public static class JobAlert
        {
            /// <summary>How often the alert runs (AlertFrequency: 1 Daily, 2 Weekly).</summary>
            public const string Frequency = "@Frequency";

            /// <summary>Pause (1) or resume (0) the alert (usp_JobAlert_Manage 6).</summary>
            public const string IsPaused = "@IsPaused";

            /// <summary>The most alerts of one account (JobAlertLimits.AlertsMax).</summary>
            public const string AlertsMax = "@AlertsMax";
        }

        /// <summary>
        /// Parameters of the procedure of the background worker (JobPortal.usp_AlertRun_Manage, scripts 729, 732, 736 and 737; BackgroundJobService, no controller). The
        /// lease name is Common.Name.
        /// </summary>
        public static class AlertRun
        {
            /// <summary>The instance that takes or holds the lease (machine name, process id and a GUID; no secret, no user data).</summary>
            public const string Holder = "@Holder";

            /// <summary>How long the lease lasts after it is taken or renewed, in minutes.</summary>
            public const string LeaseMinutes = "@LeaseMinutes";

            /// <summary>The most alerts (action 3), accounts (action 4) or rows (action 5) of one batch.</summary>
            public const string BatchSize = "@BatchSize";

            /// <summary>The most jobs one run sends to one alert (JobAlertLimits.JobsPerRunMax).</summary>
            public const string JobsPerRunMax = "@JobsPerRunMax";

            /// <summary>The failed runs in a row after which an alert is paused by the system (JobAlertLimits.FailMax).</summary>
            public const string FailMax = "@FailMax";

            /// <summary>How long a failed alert waits, in minutes (JobAlertLimits.RetryMinutes).</summary>
            public const string RetryMinutes = "@RetryMinutes";

            /// <summary>Only notices created within this many hours are mailed (NoticeMail:MaxAgeHours).</summary>
            public const string MaxAgeHours = "@MaxAgeHours";

            /// <summary>Read notices older than this many days are deleted (BackgroundJob:NoticeRetentionDays).</summary>
            public const string RetentionDays = "@RetentionDays";
        }

        /// <summary>
        /// Parameters of the TalentController procedures (JobPortal.usp_TalentSearch_Manage, script 751, and the poster actions of usp_Invitation_Manage, script
        /// 752) that no other controller uses. The search, the place kind, the skill and type lists, the job, the status and the paging are in Common.
        /// </summary>
        public static class Talent
        {
            /// <summary>The id of the place filter of the search (with Common.PlaceKind).</summary>
            public const string PlaceId = "@PlaceId";

            /// <summary>The person's account id of the invite form and the invite.</summary>
            public const string SeekerId = "@SeekerId";

            /// <summary>The note of an invitation (plain text).</summary>
            public const string Message = "@Message";

            /// <summary>The longest note (InvitationLimits.MessageMaxLength).</summary>
            public const string MessageMaxLength = "@MessageMaxLength";

            /// <summary>The most invitations of one poster in the rate window (InvitationLimits.PerPosterMax).</summary>
            public const string PerPosterMax = "@PerPosterMax";

            /// <summary>The most invitations of one unit in the rate window (InvitationLimits.PerUnitMax).</summary>
            public const string PerUnitMax = "@PerUnitMax";

            /// <summary>The rate window in hours (InvitationLimits.RateWindowHours).</summary>
            public const string RateWindowHours = "@RateWindowHours";

            /// <summary>The most invitations of one unit to one person in its window (InvitationLimits.PerPersonUnitMax).</summary>
            public const string PerPersonUnitMax = "@PerPersonUnitMax";

            /// <summary>The window of the per-person-per-unit count in days (InvitationLimits.PersonUnitWindowDays).</summary>
            public const string PersonUnitWindowDays = "@PersonUnitWindowDays";

            /// <summary>The most invitations one person receives in its window (InvitationLimits.PerPersonMax).</summary>
            public const string PerPersonMax = "@PerPersonMax";

            /// <summary>The window of the per-person count in days (InvitationLimits.PersonWindowDays).</summary>
            public const string PersonWindowDays = "@PersonWindowDays";

            /// <summary>The deepest row a search page may reach (InvitationLimits.SearchMaxRows).</summary>
            public const string SearchMaxRows = "@SearchMaxRows";

            /// <summary>The most skills of a search (InvitationLimits.SearchSkillsMax).</summary>
            public const string SkillsMax = "@SkillsMax";

            /// <summary>The most different people a poster opens in the view window (InvitationLimits.ProfileViewsMax).</summary>
            public const string ViewsMax = "@ViewsMax";

            /// <summary>The most different people the poster's unit opens in the view window (InvitationLimits.ProfileViewsUnitMax).</summary>
            public const string UnitViewsMax = "@UnitViewsMax";

            /// <summary>The view window in hours (InvitationLimits.ProfileViewWindowHours).</summary>
            public const string ViewWindowHours = "@ViewWindowHours";

            /// <summary>How long a record of an opening is kept in days (InvitationLimits.ProfileViewRetentionDays).</summary>
            public const string ViewRetentionDays = "@ViewRetentionDays";

            /// <summary>The most old records one profile read deletes (InvitationLimits.ProfileViewCleanupBatch).</summary>
            public const string ViewCleanupBatch = "@ViewCleanupBatch";
        }

        /// <summary>
        /// Parameters of the InvitationController procedure (the seeker actions of JobPortal.usp_Invitation_Manage, script 752) that no other controller uses. The
        /// invitation id and the paging are in Common.
        /// </summary>
        public static class Invitation
        {
            /// <summary>"Do Not Invite Me Again From This Employer" of a decline (1) or not (0).</summary>
            public const string BlockEmployer = "@BlockEmployer";

            /// <summary>The kind of the employer of an unblock (1 diocese, 2 parish, 3 organization).</summary>
            public const string EmployerKind = "@EmployerKind";

            /// <summary>The id of the employer of an unblock.</summary>
            public const string EmployerId = "@EmployerId";

            /// <summary>Only the Pending invitations (1) or all (0).</summary>
            public const string PendingOnly = "@PendingOnly";
        }

        /// <summary>
        /// Parameters of the DashboardController procedure (JobPortal.usp_Dashboard_Manage, script 791) that no other controller uses: none; it takes only
        /// @ActionId and @AccountId of Common.
        /// </summary>
        public static class Dashboard
        {
        }

        /// <summary>
        /// Parameters of the ReportController procedure (JobPortal.usp_Report_Manage, scripts 792 and 793) that no other controller uses. Its @AccountId, the
        /// paging, @Search, @SortBy, @JobId, @Status, @Mode and @NotQualified are in Common.
        /// </summary>
        public static class Report
        {
            /// <summary>1 for an export (every matching row, the page ignored), 0 for one page.</summary>
            public const string IsExport = "@IsExport";

            /// <summary>The most rows of an export (ReportLimits.ExportMaxRows); more answers -4 with the total and no row.</summary>
            public const string ExportMaxRows = "@ExportMaxRows";

            /// <summary>The shown job state filter of the Job Report (1 to 4), or NULL.</summary>
            public const string State = "@State";

            /// <summary>The first publish date of the Job Report, or NULL.</summary>
            public const string PostedFrom = "@PostedFrom";

            /// <summary>The last publish date of the Job Report (inclusive), or NULL.</summary>
            public const string PostedTo = "@PostedTo";

            /// <summary>The first applied date of the Applicant Report, or NULL.</summary>
            public const string AppliedFrom = "@AppliedFrom";

            /// <summary>The last applied date of the Applicant Report (inclusive), or NULL.</summary>
            public const string AppliedTo = "@AppliedTo";

            /// <summary>The first start date of the Interview Report (required).</summary>
            public const string StartsFrom = "@StartsFrom";

            /// <summary>The last start date of the Interview Report (required, inclusive).</summary>
            public const string StartsTo = "@StartsTo";

            /// <summary>The most days between the two start dates (ReportLimits.InterviewRangeMaxDays).</summary>
            public const string RangeMaxDays = "@RangeMaxDays";

            /// <summary>The earliest date a date filter may hold (ReportLimits.DateMin, script 794); an earlier one answers -3.</summary>
            public const string DateMin = "@DateMin";

            /// <summary>The latest date a date filter may hold (ReportLimits.DateMax, script 794); a later one answers -3.</summary>
            public const string DateMax = "@DateMax";
        }
    }
}
