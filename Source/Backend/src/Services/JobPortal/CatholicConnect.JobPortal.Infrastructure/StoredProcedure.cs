namespace CatholicConnect.JobPortal.Infrastructure
{
    /// <summary>
    /// Stored procedure names of the JobPortal microservice (SQL Server). A repository runs them through IDapperHandler with
    /// CommandType.StoredProcedure and the parameters named in Params.cs. Only procedure names live here.
    /// Rules:
    /// - The value is the schema-qualified procedure name. A procedure of this service is in the JobPortal schema (JobPortal.usp_{Feature}_Manage);
    ///   a procedure common to all services is in dbo (dbo.usp_{Feature}_{Purpose}). Never the sp_ prefix.
    /// - The read/write procedure of a feature is JobPortal.usp_{Feature}_Manage and takes @ActionId first (a DefaultNumber member); a procedure
    ///   for a distinct job is JobPortal.usp_{Feature}_{Purpose}.
    /// - One constant per procedure, named {Feature}Manage or {Feature}{Purpose} (for example JobPortalManage), with the feature's XML doc that lists the
    ///   ActionId values it handles.
    /// - The procedure itself is a numbered script in Source/Database/2.Script.
    /// </summary>
    /// <example>
    /// <code>
    /// /// &lt;summary&gt;JobPortal operations selected by @ActionId (1 insert, 2 update, 3 delete, 4 get by id, 5 get list).&lt;/summary&gt;
    /// public const string JobPortalManage = "JobPortal.usp_JobPortal_Manage";
    /// // in the repository: await dapperHandler.QueryAsync&lt;JobPortalResult&gt;(StoredProcedure.JobPortalManage, parameters, CommandType.StoredProcedure);
    /// </code>
    /// </example>
    public static class StoredProcedure
    {
        /// <summary>
        /// Job Portal accounts (script 674), selected by @ActionId: 1 sign-in sync of every account of an e-mail (which also starts the session), 2 get one
        /// current account, 3 the current accounts sharing the e-mail of an account (script 675).
        /// </summary>
        public const string AccountManage = "JobPortal.usp_Account_Manage";

        /// <summary>
        /// Jobs of the poster's unit (script 691, last re-created by 698), selected by @ActionId: 1 insert a Draft, 2 update, 3 delete a Draft, 4 get one job (four result sets), 5 My Jobs
        /// (page and total count), 6 publish or schedule, 7 close, 8 reopen, 9 duplicate, 10 set the cover photo, 11 set the job-description file, 12 the options
        /// of the job form (seven result sets, the listed skills last: 698).
        /// </summary>
        public const string JobManage = "JobPortal.usp_Job_Manage";

        /// <summary>
        /// The employer profile of the poster's unit (script 691), selected by @ActionId: 1 get, 2 save the about text and website, 3 set the logo.
        /// </summary>
        public const string EmployerManage = "JobPortal.usp_Employer_Manage";

        /// <summary>
        /// The application form of a job of the poster's unit (script 694), selected by @ActionId: 1 get the form (three result sets: the job, the questions, the
        /// options), 2 save the form from the @Questions JSON.
        /// </summary>
        public const string JobFormManage = "JobPortal.usp_JobForm_Manage";

        /// <summary>
        /// The form templates of the poster's unit (script 694), selected by @ActionId: 1 insert, 2 update, 3 delete (soft), 4 get one (three result sets: the
        /// template, the questions, the options), 5 list (page with the question counts, then the total count).
        /// </summary>
        public const string FormTemplateManage = "JobPortal.usp_FormTemplate_Manage";

        /// <summary>
        /// The audience of a job of the poster's unit (script 696), selected by @ActionId: 1 get the audience (two result sets: the job, its places), 2 save the
        /// audience from the @Places JSON and OpenToMovers, 3 the place picker (page of the places the poster may choose, then the total count).
        /// </summary>
        public const string JobAudienceManage = "JobPortal.usp_JobAudience_Manage";

        /// <summary>
        /// The password check of the password sign-in (script 699, one purpose, no @ActionId): one row Outcome 1 matched, 0 refused (counted), -1 the e-mail is
        /// locked (PasswordSignInOutcome).
        /// </summary>
        public const string AuthenticationSignIn = "JobPortal.usp_Authentication_SignIn";

        /// <summary>
        /// The account sync of a password sign-in (script 702, one purpose, no @ActionId): refreshes only the source-kind-1 account of one dbo.UserDetails user,
        /// starts its session and returns it; no row when the user may not sign in.
        /// </summary>
        public const string AccountPasswordSignIn = "JobPortal.usp_Account_PasswordSignIn";

        /// <summary>
        /// Forgot / reset password (scripts 699, 700), selected by @ActionId: 1 create a reset token for an e-mail (the user, or no row), 2 reset the password with a
        /// token (RowsAffected 1 or 0).
        /// </summary>
        public const string PasswordResetManage = "JobPortal.usp_PasswordReset_Manage";

        /// <summary>
        /// My Profile (script 704), selected by @ActionId: 1 get (nine result sets: the account, the summary, experiences, education, certifications, skills,
        /// languages, badges, completeness), 2 the form options (skills, education levels, language levels), 3 save the summary, 4 to 9 save the experiences,
        /// education, certifications, skills, languages and badge choices (one Result).
        /// </summary>
        public const string ProfileManage = "JobPortal.usp_Profile_Manage";

        /// <summary>
        /// My Résumés (script 705), selected by @ActionId: 1 insert, 2 rename, 3 delete, 4 get one, 5 list, 6 set the default.
        /// </summary>
        public const string ResumeManage = "JobPortal.usp_Resume_Manage";

        /// <summary>
        /// Job Preferences (script 706), selected by @ActionId: 1 get (six result sets), 2 save the whole set, 3 the place picker (page, then the total count).
        /// </summary>
        public const string PreferenceManage = "JobPortal.usp_Preference_Manage";

        /// <summary>
        /// Find Jobs, the job page and the employer page (scripts 709, 713 to 715), selected by @ActionId, every job through JobPortal.fn_VisibleJob: 1 the filters
        /// (four result sets), 2 Find Jobs (page, then the total count), 3 the job page (eight result sets; records Recently Viewed), 4 the employer, 5 the
        /// employer's jobs (page, then the total count), 6 the stored files of a job, 7 the stored logo of an employer.
        /// </summary>
        public const string JobSearchManage = "JobPortal.usp_JobSearch_Manage";

        /// <summary>
        /// Saved Jobs and Recently Viewed (script 710), selected by @ActionId: 1 save, 2 unsave (one Result), 3 Saved Jobs, 4 Recently Viewed (page, then the total
        /// count).
        /// </summary>
        public const string SavedJobManage = "JobPortal.usp_SavedJob_Manage";

        /// <summary>
        /// Easy Apply and My Applications (script 711), selected by @ActionId: 1 apply (Result and ResumeRecorded), 2 withdraw, 3 the apply form (five result
        /// sets), 4 one application (four result sets), 5 My Applications (page, then the total count).
        /// </summary>
        public const string ApplicationManage = "JobPortal.usp_Application_Manage";

        /// <summary>
        /// Apply on the employer's website (script 712), selected by @ActionId: 1 record a click and return the link (Result and Url), 2 set or clear "I applied".
        /// </summary>
        public const string ExternalApplyManage = "JobPortal.usp_ExternalApply_Manage";

        /// <summary>
        /// The poster's side of the applications of a job (script 719, re-created by 724), selected by @ActionId: 1 add a note, 2 change the status, 3 the counts
        /// of a job, 4 one applicant, 5 the applicants of a job, 6 the stored file of an applicant.
        /// </summary>
        public const string ApplicantManage = "JobPortal.usp_Applicant_Manage";

        /// <summary>
        /// The messages of an application, both sides (script 720), selected by @ActionId: 1 send, 2 one page of the thread (marks the other side read).
        /// </summary>
        public const string ApplicationMessageManage = "JobPortal.usp_ApplicationMessage_Manage";

        /// <summary>
        /// The interviews of an application (script 721), selected by @ActionId: 1 propose (poster), 2 answer (seeker), 3 cancel (poster).
        /// </summary>
        public const string InterviewManage = "JobPortal.usp_Interview_Manage";

        /// <summary>
        /// The in-app notices of the signed-in account (script 722, re-created by 731 with JobAlertId and AlertName in the list), selected by @ActionId: 1 mark one read, 2 mark all read, 3 the unread count, 4 one page.
        /// </summary>
        public const string NoticeManage = "JobPortal.usp_Notice_Manage";

        /// <summary>
        /// The job alerts of the signed-in Job Seeker (script 728), selected by @ActionId: 1 insert, 2 update, 3 delete, 4 get one (three result sets: the alert,
        /// the employment type ids, the workplace type ids), 5 the list (three result sets: the alerts, the employment type names, the workplace type names),
        /// 6 pause or resume, 7 Alert Jobs (the alert, one page of the jobs it sent that are visible now, the total; marks its notices read).
        /// </summary>
        public const string JobAlertManage = "JobPortal.usp_JobAlert_Manage";

        /// <summary>
        /// The work of the background worker (script 729, re-created by 732, 736 and 737), selected by @ActionId: 1 take or renew the lease, 2 release it, 3 one
        /// alert batch (set-based matching, one write transaction for the batch and, after a failure, one transaction per account; one row of counts), 4 claim
        /// one mail batch (three result sets: the Result, the recipients, their notices), 5 one clean-up batch (one row).
        /// </summary>
        public const string AlertRunManage = "JobPortal.usp_AlertRun_Manage";

        /// <summary>
        /// Jobs for You (script 730, re-created by 733 and 735: every visible job scored in one statement into #Scored, the page and the total read from it),
        /// @ActionId 1: HasSignals, one page of the ranked visible jobs with the reasons, then the total count.
        /// </summary>
        public const string JobForYouManage = "JobPortal.usp_JobForYou_Manage";

        /// <summary>
        /// Talent Search of a poster (script 751), selected by @ActionId: 1 the filters (six result sets: the Result, AnyPlace, the own places, the skills, the
        /// employment types, the workplace types), 2 the search (the Result, one page, its skills, its wanted employment and workplace types, the total), 3 one
        /// profile (the Result, the person with the profile JSON, the wanted employment and workplace types, the Places I Would Work, the unit's invitations).
        /// A refusal answers the Result only.
        /// </summary>
        public const string TalentSearchManage = "JobPortal.usp_TalentSearch_Manage";

        /// <summary>
        /// The invitations to apply (script 752), selected by @ActionId: 1 invite (poster), 2 Not Interested (seeker), 3 withdraw (poster), 4 the invite form
        /// (poster: the Result, the person's name, one page of jobs, the total), 5 Sent Invitations (poster), 6 My Invitations (seeker), 7 Blocked Employers
        /// (seeker), 8 unblock (seeker); the lists answer the Result, one page and the total. A refusal answers the Result only.
        /// </summary>
        public const string InvitationManage = "JobPortal.usp_Invitation_Manage";

        /// <summary>
        /// The dashboards (script 791), selected by @ActionId: 1 the poster dashboard (the Result, then six result sets: the unit name and job counts, the applicant
        /// counts, closing soon, the interview counts, the interview rows, the invitation counts), 2 the seeker dashboard (the Result, then five result sets: the
        /// account row, the application counts, the waiting count, the interview rows, the completeness items). A refusal answers the Result only.
        /// </summary>
        public const string DashboardManage = "JobPortal.usp_Dashboard_Manage";

        /// <summary>
        /// The poster reports (script 792, re-created by 793), selected by @ActionId: 1 Job Report, 2 Applicant Report, 3 Interview Report; each answers the Result,
        /// the rows (one page, or every row of an export) and the total; -4 (too many rows to export) answers the Result and the total; another refusal the Result only.
        /// </summary>
        public const string ReportManage = "JobPortal.usp_Report_Manage";
    }
}
