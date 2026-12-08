namespace CatholicConnect.JobPortal.API.Constants
{
    /// <summary>
    /// Swagger text of the JobPortal microservice, grouped per feature. The controller description is used in [SwaggerTag(...)] on the controller; the operation
    /// summary and description pair in [SwaggerOperation(...)] on every action (rule 0.22).
    /// </summary>
    public static class JobPortalSwaggerOperationDocs
    {
        /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
        public const string JobPortalControllerDescription = "Endpoints for JobPortal operations.";

        /// <summary>
        /// Swagger text of AuthenticationController.
        /// </summary>
        public static class Authentication
        {
            /// <summary>Text shown under the controller name.</summary>
            public const string ControllerDescription = "Sign-in to Job Portal from the CFR app hub or with the parish-site password, forgot and reset password, the signed-in account and the switch between the accounts of one e-mail.";

            /// <summary>Summary of AuthenticateLaunch.</summary>
            public const string AuthenticateLaunchSummary = "Sign in from CFR";

            /// <summary>Description of AuthenticateLaunch.</summary>
            public const string AuthenticateLaunchDescription = "Exchanges a one-time CFR launch code for the person's e-mail and signs them in when the e-mail belongs to an account of Catholic Connect.";

            /// <summary>Summary of GetSession.</summary>
            public const string GetSessionSummary = "Signed-in account";

            /// <summary>Description of GetSession.</summary>
            public const string GetSessionDescription = "Returns the signed-in account with its role and place, as the database holds them now.";

            /// <summary>Summary of GetAccounts.</summary>
            public const string GetAccountsSummary = "Accounts of my e-mail";

            /// <summary>Description of GetAccounts.</summary>
            public const string GetAccountsDescription = "Returns the active accounts of the signed-in person's e-mail, for Choose Your Account: every account after a CFR launch, only the own account after a password sign-in.";

            /// <summary>Summary of ChooseAccount.</summary>
            public const string ChooseAccountSummary = "Switch account";

            /// <summary>Description of ChooseAccount.</summary>
            public const string ChooseAccountDescription = "Issues a token for another account of the signed-in person's e-mail (after a CFR launch only; a password session can choose only its own account).";

            /// <summary>Summary of SignIn.</summary>
            public const string SignInSummary = "Sign in with a password";

            /// <summary>Description of SignIn.</summary>
            public const string SignInDescription = "Signs a person in with the e-mail and the password of the parish site, into that user's own account only. Every refusal answers the same text; five wrong passwords lock the e-mail for 15 minutes.";

            /// <summary>Summary of ForgotPassword.</summary>
            public const string ForgotPasswordSummary = "Forgot password";

            /// <summary>Description of ForgotPassword.</summary>
            public const string ForgotPasswordDescription = "Mails a one-time reset link (valid for a day) when the e-mail belongs to a user with a password. The answer is the same for every e-mail.";

            /// <summary>Summary of ResetPassword.</summary>
            public const string ResetPasswordSummary = "Reset password";

            /// <summary>Description of ResetPassword.</summary>
            public const string ResetPasswordDescription = "Sets a new password with the token of the reset link. The token works once; the password is the one of the parish site.";
        }

        /// <summary>
        /// Swagger text of JobController.
        /// </summary>
        public static class Job
        {
            /// <summary>Text shown under the controller name.</summary>
            public const string ControllerDescription = "The jobs of the poster's diocese, parish or organization: the job form, My Jobs, save, publish, close, reopen, duplicate, delete and the job files. Posters only.";

            /// <summary>Summary of GetJobOptions.</summary>
            public const string GetJobOptionsSummary = "Job form options";

            /// <summary>Description of GetJobOptions.</summary>
            public const string GetJobOptionsDescription = "Returns what the poster may hire for (the own unit and the institutions it sponsors) and the lists of the job form, the listed skills included.";

            /// <summary>Summary of GetMyJobs.</summary>
            public const string GetMyJobsSummary = "My jobs";

            /// <summary>Description of GetMyJobs.</summary>
            public const string GetMyJobsDescription = "Returns one page of the jobs of the poster's unit, searched by title, filtered by state and sorted on the server.";

            /// <summary>Summary of GetJob.</summary>
            public const string GetJobSummary = "One job";

            /// <summary>Description of GetJob.</summary>
            public const string GetJobDescription = "Returns one job of the poster's unit with its skills (marked when no longer listed), languages and requirements.";

            /// <summary>Summary of GetJobCover.</summary>
            public const string GetJobCoverSummary = "Job cover photo";

            /// <summary>Description of GetJobCover.</summary>
            public const string GetJobCoverDescription = "Returns the cover photo of a job of the poster's unit.";

            /// <summary>Summary of GetJobFile.</summary>
            public const string GetJobFileSummary = "Job description file";

            /// <summary>Description of GetJobFile.</summary>
            public const string GetJobFileDescription = "Returns the job-description PDF of a job of the poster's unit.";

            /// <summary>Summary of SaveJob.</summary>
            public const string SaveJobSummary = "Add job";

            /// <summary>Description of SaveJob.</summary>
            public const string SaveJobDescription = "Saves a new job as a draft of the poster's unit and returns its id.";

            /// <summary>Summary of UpdateJob.</summary>
            public const string UpdateJobSummary = "Edit job";

            /// <summary>Description of UpdateJob.</summary>
            public const string UpdateJobDescription = "Changes a draft, scheduled or open job of the poster's unit. A closed job is reopened first.";

            /// <summary>Summary of PublishJob.</summary>
            public const string PublishJobSummary = "Publish job";

            /// <summary>Description of PublishJob.</summary>
            public const string PublishJobDescription = "Publishes a draft now, or on a later moment when one is given; also re-schedules a scheduled job.";

            /// <summary>Summary of CloseJob.</summary>
            public const string CloseJobSummary = "Close job";

            /// <summary>Description of CloseJob.</summary>
            public const string CloseJobDescription = "Closes a scheduled or open job before its closing date.";

            /// <summary>Summary of ReopenJob.</summary>
            public const string ReopenJobSummary = "Reopen job";

            /// <summary>Description of ReopenJob.</summary>
            public const string ReopenJobDescription = "Reopens a closed job with a new closing date.";

            /// <summary>Summary of DuplicateJob.</summary>
            public const string DuplicateJobSummary = "Duplicate job";

            /// <summary>Description of DuplicateJob.</summary>
            public const string DuplicateJobDescription = "Copies a job of the poster's unit, with copies of its files, as a new draft and returns its id.";

            /// <summary>Summary of SaveJobCover.</summary>
            public const string SaveJobCoverSummary = "Upload cover photo";

            /// <summary>Description of SaveJobCover.</summary>
            public const string SaveJobCoverDescription = "Stores a JPEG, PNG or WebP image of at most 2 MB as the cover photo of a job, replacing the one it had.";

            /// <summary>Summary of SaveJobFile.</summary>
            public const string SaveJobFileSummary = "Upload job description file";

            /// <summary>Description of SaveJobFile.</summary>
            public const string SaveJobFileDescription = "Stores a PDF of at most 5 MB as the job-description file of a job, replacing the one it had.";

            /// <summary>Summary of DeleteJob.</summary>
            public const string DeleteJobSummary = "Delete draft";

            /// <summary>Description of DeleteJob.</summary>
            public const string DeleteJobDescription = "Deletes a draft of the poster's unit and its files. A published job is closed instead.";

            /// <summary>Summary of DeleteJobCover.</summary>
            public const string DeleteJobCoverSummary = "Remove cover photo";

            /// <summary>Description of DeleteJobCover.</summary>
            public const string DeleteJobCoverDescription = "Removes the cover photo of a job of the poster's unit.";

            /// <summary>Summary of DeleteJobFile.</summary>
            public const string DeleteJobFileSummary = "Remove job description file";

            /// <summary>Description of DeleteJobFile.</summary>
            public const string DeleteJobFileDescription = "Removes the job-description file of a job of the poster's unit.";

            /// <summary>Summary of GetJobForm.</summary>
            public const string GetJobFormSummary = "Application form";

            /// <summary>Description of GetJobForm.</summary>
            public const string GetJobFormDescription = "Returns the application form of a job of the poster's unit: whether it is locked, its questions and their options.";

            /// <summary>Summary of SaveJobForm.</summary>
            public const string SaveJobFormSummary = "Save application form";

            /// <summary>Description of SaveJobForm.</summary>
            public const string SaveJobFormDescription = "Replaces the questions of a draft, scheduled or open job. Once the form is locked only unchanged questions and new optional ones are accepted.";

            /// <summary>Summary of GetJobAudience.</summary>
            public const string GetJobAudienceSummary = "Job audience";

            /// <summary>Description of GetJobAudience.</summary>
            public const string GetJobAudienceDescription = "Returns who can see a job of the poster's unit: Everyone or the chosen dioceses, deaneries and parishes with their names, whether it is also open to people who want to work there, whether the poster may choose any place, and the job's version (send it back with the save).";

            /// <summary>Summary of SaveJobAudience.</summary>
            public const string SaveJobAudienceSummary = "Save job audience";

            /// <summary>Description of SaveJobAudience.</summary>
            public const string SaveJobAudienceDescription = "Replaces who can see a draft, scheduled or open job: Everyone alone, or up to 50 dioceses, deaneries and parishes, each once, and up to 20 groups (people must then also belong to one of them; the list must be sent, empty for no limit). An empty place list leaves the job without an audience, so it cannot be published or reopened. The version read with the audience must be sent; a job changed since then answers 409. A change of a live job is logged.";

            /// <summary>Summary of GetAudiencePlaces.</summary>
            public const string GetAudiencePlacesSummary = "Audience places";

            /// <summary>Description of GetAudiencePlaces.</summary>
            public const string GetAudiencePlacesDescription = "Returns one page of the dioceses, deaneries or parishes a poster may choose, searched by name and optionally limited to one diocese. A parish poster gets only its own parish, deanery and diocese.";

            /// <summary>Summary of GetAudienceGroups.</summary>
            public const string GetAudienceGroupsSummary = "Audience groups";

            /// <summary>Description of GetAudienceGroups.</summary>
            public const string GetAudienceGroupsDescription = "Returns one page of the ministry bodies or congregations a poster may choose to limit who can see a job, searched by name (a congregation also by its abbreviation) and optionally limited to one diocese. A parish poster gets only those of its own diocese. 422 for a kind without choices.";
        }

        /// <summary>
        /// Swagger text of EmployerController.
        /// </summary>
        public static class Employer
        {
            /// <summary>Text shown under the controller name.</summary>
            public const string ControllerDescription = "The employer profile of the poster's diocese, parish or organization: about text, website and logo. Posters only.";

            /// <summary>Summary of GetEmployer.</summary>
            public const string GetEmployerSummary = "Employer profile";

            /// <summary>Description of GetEmployer.</summary>
            public const string GetEmployerDescription = "Returns the employer profile of the poster's unit.";

            /// <summary>Summary of GetEmployerLogo.</summary>
            public const string GetEmployerLogoSummary = "Employer logo";

            /// <summary>Description of GetEmployerLogo.</summary>
            public const string GetEmployerLogoDescription = "Returns the logo of the poster's unit.";

            /// <summary>Summary of SaveEmployer.</summary>
            public const string SaveEmployerSummary = "Save employer profile";

            /// <summary>Description of SaveEmployer.</summary>
            public const string SaveEmployerDescription = "Saves the about text and website of the poster's unit.";

            /// <summary>Summary of SaveEmployerLogo.</summary>
            public const string SaveEmployerLogoSummary = "Upload logo";

            /// <summary>Description of SaveEmployerLogo.</summary>
            public const string SaveEmployerLogoDescription = "Stores a JPEG, PNG or WebP image of at most 2 MB as the logo of the poster's unit, replacing the one it had.";

            /// <summary>Summary of DeleteEmployerLogo.</summary>
            public const string DeleteEmployerLogoSummary = "Remove logo";

            /// <summary>Description of DeleteEmployerLogo.</summary>
            public const string DeleteEmployerLogoDescription = "Removes the logo of the poster's unit.";
        }

        /// <summary>
        /// Swagger text of FormTemplateController.
        /// </summary>
        public static class FormTemplate
        {
            /// <summary>Text shown under the controller name.</summary>
            public const string ControllerDescription = "The application form templates of the poster's diocese, parish or organization: list, one template, add, edit and delete. Posters only.";

            /// <summary>Summary of GetFormTemplates.</summary>
            public const string GetFormTemplatesSummary = "Form templates";

            /// <summary>Description of GetFormTemplates.</summary>
            public const string GetFormTemplatesDescription = "Returns one page of the form templates of the poster's unit with their question counts, searched by name and sorted by Name or UpdatedAt.";

            /// <summary>Summary of GetFormTemplate.</summary>
            public const string GetFormTemplateSummary = "One form template";

            /// <summary>Description of GetFormTemplate.</summary>
            public const string GetFormTemplateDescription = "Returns one form template of the poster's unit with its resume and cover letter modes, questions and options.";

            /// <summary>Summary of SaveFormTemplate.</summary>
            public const string SaveFormTemplateSummary = "Add form template";

            /// <summary>Description of SaveFormTemplate.</summary>
            public const string SaveFormTemplateDescription = "Saves a new form template of the poster's unit and returns its id. The name is unique within the unit.";

            /// <summary>Summary of UpdateFormTemplate.</summary>
            public const string UpdateFormTemplateSummary = "Edit form template";

            /// <summary>Description of UpdateFormTemplate.</summary>
            public const string UpdateFormTemplateDescription = "Changes the name and modes of a form template and replaces its questions. Jobs that used it keep their own copies.";

            /// <summary>Summary of DeleteFormTemplate.</summary>
            public const string DeleteFormTemplateSummary = "Delete form template";

            /// <summary>Description of DeleteFormTemplate.</summary>
            public const string DeleteFormTemplateDescription = "Deletes a form template of the poster's unit. Jobs that used it keep their own copies.";
        }

        /// <summary>
        /// Swagger text of ProfileController (phase JP3).
        /// </summary>
        public static class Profile
        {
            /// <summary>Text shown under the controller name.</summary>
            public const string ControllerDescription = "The profile of the signed-in Job Seeker: summary, experience, education, certifications, skills, languages and verified badges. Job Seekers only.";

            /// <summary>Summary of GetMyProfile.</summary>
            public const string GetMyProfileSummary = "My profile";

            /// <summary>Description of GetMyProfile.</summary>
            public const string GetMyProfileDescription = "Returns the profile of the signed-in Job Seeker: every section, the verified badges with their Show choice, the completeness percent with the missing items, and the account details.";

            /// <summary>Summary of GetProfileOptions.</summary>
            public const string GetProfileOptionsSummary = "Profile options";

            /// <summary>Description of GetProfileOptions.</summary>
            public const string GetProfileOptionsDescription = "Returns the active skills, the education levels and the language levels used by the profile forms.";

            /// <summary>Summary of SaveProfileSummary.</summary>
            public const string SaveProfileSummarySummary = "Save summary";

            /// <summary>Description of SaveProfileSummary.</summary>
            public const string SaveProfileSummaryDescription = "Saves the headline (up to 150 characters) and the about text (up to 2,000 characters, plain text).";

            /// <summary>Summary of SaveExperiences.</summary>
            public const string SaveExperiencesSummary = "Save experience";

            /// <summary>Description of SaveExperiences.</summary>
            public const string SaveExperiencesDescription = "Replaces the experience list (up to 20). Months are sent as the first day of the month; an empty end month means current.";

            /// <summary>Summary of SaveEducation.</summary>
            public const string SaveEducationSummary = "Save education";

            /// <summary>Description of SaveEducation.</summary>
            public const string SaveEducationDescription = "Replaces the education list (up to 10), with an optional education level and years from 1950 to ten years from now.";

            /// <summary>Summary of SaveCertifications.</summary>
            public const string SaveCertificationsSummary = "Save certifications";

            /// <summary>Description of SaveCertifications.</summary>
            public const string SaveCertificationsDescription = "Replaces the certification list (up to 20); a link must be an https address.";

            /// <summary>Summary of SaveSkills.</summary>
            public const string SaveSkillsSummary = "Save skills";

            /// <summary>Description of SaveSkills.</summary>
            public const string SaveSkillsDescription = "Replaces the skills (up to 50 ids of the fixed list, each once). A skill that became inactive may stay.";

            /// <summary>Summary of SaveLanguages.</summary>
            public const string SaveLanguagesSummary = "Save languages";

            /// <summary>Description of SaveLanguages.</summary>
            public const string SaveLanguagesDescription = "Replaces the languages (up to 10, each once, with a level of 1 to 4).";

            /// <summary>Summary of SaveBadges.</summary>
            public const string SaveBadgesSummary = "Save badge choices";

            /// <summary>Description of SaveBadges.</summary>
            public const string SaveBadgesDescription = "Saves which verified badges are shown. Only badges the account has now are accepted; a badge is hidden until it is shown.";
        }

        /// <summary>
        /// Swagger text of ResumeController (phase JP3).
        /// </summary>
        public static class Resume
        {
            /// <summary>Text shown under the controller name.</summary>
            public const string ControllerDescription = "The résumés of the signed-in Job Seeker: up to five PDF, DOC or DOCX files of at most 5 MB. Job Seekers only.";

            /// <summary>Summary of GetResumes.</summary>
            public const string GetResumesSummary = "My résumés";

            /// <summary>Description of GetResumes.</summary>
            public const string GetResumesDescription = "Returns the résumés of the signed-in Job Seeker with name, type, size, upload time and the default flag.";

            /// <summary>Summary of GetResumeFile.</summary>
            public const string GetResumeFileSummary = "Download résumé";

            /// <summary>Description of GetResumeFile.</summary>
            public const string GetResumeFileDescription = "Returns one résumé file of the signed-in Job Seeker, named by its display name. 404 for a résumé of another account.";

            /// <summary>Summary of UploadResume.</summary>
            public const string UploadResumeSummary = "Upload résumé";

            /// <summary>Description of UploadResume.</summary>
            public const string UploadResumeDescription = "Stores a résumé (multipart: file and an optional name). 413 over 5 MB, 415 not a PDF, DOC or DOCX by its content, 409 when five are kept already.";

            /// <summary>Summary of RenameResume.</summary>
            public const string RenameResumeSummary = "Rename résumé";

            /// <summary>Description of RenameResume.</summary>
            public const string RenameResumeDescription = "Changes the display name of a résumé of the signed-in Job Seeker.";

            /// <summary>Summary of SetDefaultResume.</summary>
            public const string SetDefaultResumeSummary = "Set default résumé";

            /// <summary>Description of SetDefaultResume.</summary>
            public const string SetDefaultResumeDescription = "Makes a résumé of the signed-in Job Seeker the default one.";

            /// <summary>Summary of DeleteResume.</summary>
            public const string DeleteResumeSummary = "Delete résumé";

            /// <summary>Description of DeleteResume.</summary>
            public const string DeleteResumeDescription = "Deletes a résumé of the signed-in Job Seeker; when it was the default, the newest remaining one becomes the default.";
        }

        /// <summary>
        /// Swagger text of PreferenceController (phase JP3).
        /// </summary>
        public static class Preference
        {
            /// <summary>Text shown under the controller name.</summary>
            public const string ControllerDescription = "The job preferences of the signed-in Job Seeker: employment and workplace types, places I would work and Open to Work. Job Seekers only.";

            /// <summary>Summary of GetPreferences.</summary>
            public const string GetPreferencesSummary = "Job preferences";

            /// <summary>Description of GetPreferences.</summary>
            public const string GetPreferencesDescription = "Returns the chosen employment types, workplace types and places, Open to Work, whether the account is adult, and the type options.";

            /// <summary>Summary of GetPreferencePlaces.</summary>
            public const string GetPreferencePlacesSummary = "Preference places";

            /// <summary>Description of GetPreferencePlaces.</summary>
            public const string GetPreferencePlacesDescription = "Returns one page of the live dioceses, deaneries or parishes, searched by name prefix and optionally within a diocese.";

            /// <summary>Summary of SavePreferences.</summary>
            public const string SavePreferencesSummary = "Save job preferences";

            /// <summary>Description of SavePreferences.</summary>
            public const string SavePreferencesDescription = "Replaces the types and the places (up to five) and sets Open to Work, which only an adult account can turn on.";
        }

        /// <summary>
        /// Swagger texts of JobSearchController (phase JP4: Find Jobs, the job page, the employer page).
        /// </summary>
        public static class JobSearch
        {
            /// <summary>Text shown under the controller name.</summary>
            public const string ControllerDescription = "Find Jobs, the job page and the employer page of the signed-in Job Seeker. Only the jobs the seeker may see; any other job or employer is 404. Job Seekers only.";

            /// <summary>Summary of GetJobFilters.</summary>
            public const string GetJobFiltersSummary = "Find Jobs filters";

            /// <summary>Description of GetJobFilters.</summary>
            public const string GetJobFiltersDescription = "Returns the categories, employment types, workplace types and the dioceses that have a job visible to the seeker.";

            /// <summary>Summary of FindJobs.</summary>
            public const string FindJobsSummary = "Find jobs";

            /// <summary>Description of FindJobs.</summary>
            public const string FindJobsDescription = "Returns one page (at most 50) of the visible jobs: search in the title and the hiring name, filters (repeated employmentTypeIds and workplaceTypeIds), sortBy 1 newest, 2 closing soon, 3 title.";

            /// <summary>Summary of GetJobDetail.</summary>
            public const string GetJobDetailSummary = "Job page";

            /// <summary>Description of GetJobDetail.</summary>
            public const string GetJobDetailDescription = "Returns the job page of a visible job with the employer, Similar Jobs, how to apply and the seeker's marks, and records Recently Viewed. 404 for any other job.";

            /// <summary>Summary of GetJobCover.</summary>
            public const string GetJobCoverSummary = "Job cover photo";

            /// <summary>Description of GetJobCover.</summary>
            public const string GetJobCoverDescription = "Returns the cover photo of a visible job. 404 when the job is out of reach or has no cover.";

            /// <summary>Summary of GetJobDescriptionFile.</summary>
            public const string GetJobDescriptionFileSummary = "Job-description file";

            /// <summary>Description of GetJobDescriptionFile.</summary>
            public const string GetJobDescriptionFileDescription = "Returns the job-description PDF of a visible job under its title. 404 when the job is out of reach or has no file.";

            /// <summary>Summary of GetEmployer.</summary>
            public const string GetEmployerSummary = "Employer page";

            /// <summary>Description of GetEmployer.</summary>
            public const string GetEmployerDescription = "Returns the employer (unitKind 1 diocese, 2 parish, 3 organization, and unitId) while it has a job the seeker may see; 404 otherwise.";

            /// <summary>Summary of GetEmployerJobs.</summary>
            public const string GetEmployerJobsSummary = "Employer jobs";

            /// <summary>Description of GetEmployerJobs.</summary>
            public const string GetEmployerJobsDescription = "Returns one page (at most 50) of the employer's jobs the seeker may see, newest first.";

            /// <summary>Summary of GetEmployerLogo.</summary>
            public const string GetEmployerLogoSummary = "Employer logo";

            /// <summary>Description of GetEmployerLogo.</summary>
            public const string GetEmployerLogoDescription = "Returns the logo of an employer that has a job the seeker may see. 404 otherwise or when it has no logo.";

            /// <summary>Summary of GetJobsForYou.</summary>
            public const string GetJobsForYouSummary = "Jobs for You";

            /// <summary>Description of GetJobsForYou.</summary>
            public const string GetJobsForYouDescription = "Returns one page (at most 50) of the visible jobs of the last 60 days ranked from the seeker's skills, preferred types and places, each with the reasons it is shown, and hasSignals.";
        }

        /// <summary>
        /// Swagger texts of SavedJobController (phase JP4: Saved Jobs, Recently Viewed).
        /// </summary>
        public static class SavedJob
        {
            /// <summary>Text shown under the controller name.</summary>
            public const string ControllerDescription = "Saved Jobs and Recently Viewed of the signed-in Job Seeker; the lists show only the jobs visible now. Job Seekers only.";

            /// <summary>Summary of SaveJob.</summary>
            public const string SaveJobSummary = "Save job";

            /// <summary>Description of SaveJob.</summary>
            public const string SaveJobDescription = "Saves a visible job (saving twice keeps one). 404 for a job out of reach, 422 at 200 saved jobs.";

            /// <summary>Summary of UnsaveJob.</summary>
            public const string UnsaveJobSummary = "Unsave job";

            /// <summary>Description of UnsaveJob.</summary>
            public const string UnsaveJobDescription = "Removes a job from the saved jobs (a job not saved also answers success).";

            /// <summary>Summary of GetSavedJobs.</summary>
            public const string GetSavedJobsSummary = "Saved jobs";

            /// <summary>Description of GetSavedJobs.</summary>
            public const string GetSavedJobsDescription = "Returns one page (at most 50) of the saved jobs visible now, newest saved first, with savedAt.";

            /// <summary>Summary of GetRecentlyViewed.</summary>
            public const string GetRecentlyViewedSummary = "Recently viewed";

            /// <summary>Description of GetRecentlyViewed.</summary>
            public const string GetRecentlyViewedDescription = "Returns one page (at most 50) of the viewed jobs visible now, newest first, with viewedAt.";
        }

        /// <summary>
        /// Swagger texts of ApplicationController (phase JP4: Easy Apply, Apply on the employer's website, My Applications).
        /// </summary>
        public static class Application
        {
            /// <summary>Text shown under the controller name.</summary>
            public const string ControllerDescription = "Easy Apply, Apply on the employer's website and My Applications of the signed-in Job Seeker. Job Seekers only.";

            /// <summary>Summary of GetApplyForm.</summary>
            public const string GetApplyFormSummary = "Apply form";

            /// <summary>Description of GetApplyForm.</summary>
            public const string GetApplyFormDescription = "Returns the apply form of a visible job applied to in Job Portal: the modes, the questions with their options, the seeker's résumés and the profile completeness. 404 a job out of reach, 409 already applied.";

            /// <summary>Summary of Apply.</summary>
            public const string ApplySummary = "Apply";

            /// <summary>Description of Apply.</summary>
            public const string ApplyDescription = "Sends an application (multipart: jobId, resumeId or resumeFile, coverLetter, answers JSON, answerFiles with answerFileQuestionIds). 409 already applied, 413 too large, 415 a file type, 422 a rule of the job.";

            /// <summary>Summary of OpenExternalLink.</summary>
            public const string OpenExternalLinkSummary = "Open employer link";

            /// <summary>Description of OpenExternalLink.</summary>
            public const string OpenExternalLinkDescription = "Records a click on the employer's link of a visible job applied to on the employer's website and returns the link.";

            /// <summary>Summary of MarkExternalApplied.</summary>
            public const string MarkExternalAppliedSummary = "Mark applied";

            /// <summary>Description of MarkExternalApplied.</summary>
            public const string MarkExternalAppliedDescription = "Sets or clears \"I applied\" on a job whose employer link the seeker opened; 409 before a click.";

            /// <summary>Summary of GetMyApplications.</summary>
            public const string GetMyApplicationsSummary = "My applications";

            /// <summary>Description of GetMyApplications.</summary>
            public const string GetMyApplicationsDescription = "Returns one page (at most 50) of the applications and the external jobs marked applied, newest first; status 1 to 5 filters the applications.";

            /// <summary>Summary of GetMyApplication.</summary>
            public const string GetMyApplicationSummary = "My application";

            /// <summary>Description of GetMyApplication.</summary>
            public const string GetMyApplicationDescription = "Returns one application of the seeker with its history, cover letter, résumé name and answers. 404 for another account's application.";

            /// <summary>Summary of WithdrawApplication.</summary>
            public const string WithdrawApplicationSummary = "Withdraw application";

            /// <summary>Description of WithdrawApplication.</summary>
            public const string WithdrawApplicationDescription = "Withdraws an application while it is Applied or Shortlisted; 409 otherwise.";

            /// <summary>Summary of GetApplicationMessages.</summary>
            public const string GetApplicationMessagesSummary = "Application messages";

            /// <summary>Description of GetApplicationMessages.</summary>
            public const string GetApplicationMessagesDescription = "Returns one page (at most 50) of the messages of the seeker's application, newest first, the employer shown by its hiring name; marks the employer's messages read. 404 for another account's application.";

            /// <summary>Summary of SendApplicationMessage.</summary>
            public const string SendApplicationMessageSummary = "Send message";

            /// <summary>Description of SendApplicationMessage.</summary>
            public const string SendApplicationMessageDescription = "Sends a plain-text message (1 to 2,000 characters, body at most 16 KB) to the employer. 409 when withdrawn or after 3 messages without a reply, 429 over 10 an hour per application or 100 an hour.";

            /// <summary>Summary of AcceptInterview.</summary>
            public const string AcceptInterviewSummary = "Accept interview";

            /// <summary>Description of AcceptInterview.</summary>
            public const string AcceptInterviewDescription = "Accepts a proposed interview that has not started. 404 for another account's interview, 409 when it can no longer be answered.";

            /// <summary>Summary of AskAnotherTime.</summary>
            public const string AskAnotherTimeSummary = "Ask for another time";

            /// <summary>Description of AskAnotherTime.</summary>
            public const string AskAnotherTimeDescription = "Asks for another interview time with the times that suit the seeker (1 to 500 characters). 409 when the proposal can no longer be answered.";
        }

        /// <summary>
        /// Swagger texts of ApplicantController (phase JP5: the poster's side of the applications).
        /// </summary>
        public static class Applicant
        {
            /// <summary>Text shown under the controller name.</summary>
            public const string ControllerDescription = "The applicants of the jobs of the poster's unit: the list, the details sent, the files, the status and notes, the messages and the interviews. Anything of another unit is 404. Posters only.";

            /// <summary>Summary of GetApplicantCounts.</summary>
            public const string GetApplicantCountsSummary = "Applicant counts";

            /// <summary>Description of GetApplicantCounts.</summary>
            public const string GetApplicantCountsDescription = "Returns the job title, state, openings and the count of each application status of a job of the unit. 404 for a job of another unit.";

            /// <summary>Summary of GetApplicants.</summary>
            public const string GetApplicantsSummary = "Applicants";

            /// <summary>Description of GetApplicants.</summary>
            public const string GetApplicantsDescription = "Returns one page (at most 50) of the applicants of a job of the unit: status (default the active ones), not qualified and not viewed filters, name search, sort 1 newest, 2 oldest, 3 name, 4 status.";

            /// <summary>Summary of GetApplicant.</summary>
            public const string GetApplicantSummary = "Applicant details";

            /// <summary>Description of GetApplicant.</summary>
            public const string GetApplicantDescription = "Returns the profile sent, the cover letter, the answers with the screen-out marks, the history, the notes and the interviews of an applicant of the unit, and marks it viewed. A withdrawn one shows the name, the dates, the history and the notes only.";

            /// <summary>Summary of GetApplicantFile.</summary>
            public const string GetApplicantFileSummary = "Applicant file";

            /// <summary>Description of GetApplicantFile.</summary>
            public const string GetApplicantFileDescription = "Returns the résumé or a file answer of an applicant of the unit as an attachment and marks it viewed. 404 for another unit, another application's file or a withdrawn application.";

            /// <summary>Summary of ChangeApplicantStatus.</summary>
            public const string ChangeApplicantStatusSummary = "Change status";

            /// <summary>Description of ChangeApplicantStatus.</summary>
            public const string ChangeApplicantStatusDescription = "Changes the status (2 Shortlisted, 3 Selected, 4 Not Selected) against the status the poster saw, with an optional note. 409 when it changed, was withdrawn or the change is not allowed.";

            /// <summary>Summary of AddApplicantNote.</summary>
            public const string AddApplicantNoteSummary = "Add note";

            /// <summary>Description of AddApplicantNote.</summary>
            public const string AddApplicantNoteDescription = "Adds a private note of the unit (1 to 1,000 characters), never shown to the seeker. 422 at 200 notes.";

            /// <summary>Summary of GetApplicantMessages.</summary>
            public const string GetApplicantMessagesSummary = "Applicant messages";

            /// <summary>Description of GetApplicantMessages.</summary>
            public const string GetApplicantMessagesDescription = "Returns one page (at most 50) of the messages of an application of the unit, newest first; marks the applicant's messages read.";

            /// <summary>Summary of SendApplicantMessage.</summary>
            public const string SendApplicantMessageSummary = "Send message";

            /// <summary>Description of SendApplicantMessage.</summary>
            public const string SendApplicantMessageDescription = "Sends a plain-text message (1 to 2,000 characters, body at most 16 KB) to the applicant. 409 when withdrawn, 429 over 10 an hour per application or 100 an hour.";

            /// <summary>Summary of ProposeInterview.</summary>
            public const string ProposeInterviewSummary = "Propose interview";

            /// <summary>Description of ProposeInterview.</summary>
            public const string ProposeInterviewDescription = "Proposes an interview on a shortlisted application: start in UTC 1 hour to 180 days ahead, IANA time zone, 15 to 480 minutes, in person, online (https link) or phone. 409 when not shortlisted or one is waiting.";

            /// <summary>Summary of CancelInterview.</summary>
            public const string CancelInterviewSummary = "Cancel interview";

            /// <summary>Description of CancelInterview.</summary>
            public const string CancelInterviewDescription = "Cancels a proposed or accepted interview of the unit that has not started, with an optional note. 409 when it can no longer be cancelled.";
        }

        /// <summary>
        /// Swagger texts of NoticeController (phase JP5: the in-app notices).
        /// </summary>
        public static class Notice
        {
            /// <summary>Text shown under the controller name.</summary>
            public const string ControllerDescription = "The in-app notices of the signed-in account, for posters and job seekers: the list, the unread count and the read marks.";

            /// <summary>Summary of GetNotices.</summary>
            public const string GetNoticesSummary = "Notices";

            /// <summary>Description of GetNotices.</summary>
            public const string GetNoticesDescription = "Returns one page (at most 50) of the notices of the account, newest first, each with its sentence and its target; unreadOnly for the unread ones.";

            /// <summary>Summary of GetUnreadNoticeCount.</summary>
            public const string GetUnreadNoticeCountSummary = "Unread notice count";

            /// <summary>Description of GetUnreadNoticeCount.</summary>
            public const string GetUnreadNoticeCountDescription = "Returns the number of unread notices (the bell).";

            /// <summary>Summary of MarkNoticeRead.</summary>
            public const string MarkNoticeReadSummary = "Mark notice read";

            /// <summary>Description of MarkNoticeRead.</summary>
            public const string MarkNoticeReadDescription = "Marks one notice of the account read. 404 for another account's notice.";

            /// <summary>Summary of MarkAllNoticesRead.</summary>
            public const string MarkAllNoticesReadSummary = "Mark all notices read";

            /// <summary>Description of MarkAllNoticesRead.</summary>
            public const string MarkAllNoticesReadDescription = "Marks every unread notice of the account read.";
        }

        /// <summary>
        /// Swagger texts of JobAlertController (phase JP6).
        /// </summary>
        public static class JobAlert
        {
            /// <summary>Text shown under the controller name.</summary>
            public const string ControllerDescription = "The job alerts of the signed-in Job Seeker (saved searches that look for new jobs every day or week) and the jobs each alert found that are visible now. Job Seekers only.";

            /// <summary>Summary of GetJobAlerts.</summary>
            public const string GetJobAlertsSummary = "Job alerts";

            /// <summary>Description of GetJobAlerts.</summary>
            public const string GetJobAlertsDescription = "Returns every alert of the seeker (at most 10, newest first) with the summary of its filters, the last and next run and the new jobs not yet seen.";

            /// <summary>Summary of GetJobAlert.</summary>
            public const string GetJobAlertSummary = "One job alert";

            /// <summary>Description of GetJobAlert.</summary>
            public const string GetJobAlertDescription = "Returns one alert of the seeker with its filters as ids, for the edit form. Another account's alert is 404.";

            /// <summary>Summary of GetJobAlertJobs.</summary>
            public const string GetJobAlertJobsSummary = "Jobs of a job alert";

            /// <summary>Description of GetJobAlertJobs.</summary>
            public const string GetJobAlertJobsDescription = "Returns one page (at most 50) of the jobs an alert found that the seeker may see now, newest sent first, and marks the alert's notices read.";

            /// <summary>Summary of AddJobAlert.</summary>
            public const string AddJobAlertSummary = "Add a job alert";

            /// <summary>Description of AddJobAlert.</summary>
            public const string AddJobAlertDescription = "Saves a new alert (name, Daily or Weekly, the Find Jobs filters); at most 10 per seeker, the name unique; answers the new id.";

            /// <summary>Summary of UpdateJobAlert.</summary>
            public const string UpdateJobAlertSummary = "Update a job alert";

            /// <summary>Description of UpdateJobAlert.</summary>
            public const string UpdateJobAlertDescription = "Updates the name, the frequency and the filters of an alert of the seeker.";

            /// <summary>Summary of DeleteJobAlert.</summary>
            public const string DeleteJobAlertSummary = "Delete a job alert";

            /// <summary>Description of DeleteJobAlert.</summary>
            public const string DeleteJobAlertDescription = "Deletes an alert of the seeker with its notices and the jobs it sent.";

            /// <summary>Summary of SetJobAlertPaused.</summary>
            public const string SetJobAlertPausedSummary = "Pause or resume a job alert";

            /// <summary>Description of SetJobAlertPaused.</summary>
            public const string SetJobAlertPausedDescription = "Pauses or resumes an alert; a resume looks only for jobs posted from then on.";
        }

        /// <summary>
        /// Swagger texts of the TalentController actions (phase JP7).
        /// </summary>
        public static class Talent
        {
            /// <summary>Text shown under the controller name.</summary>
            public const string ControllerDescription = "Talent Search of the poster's diocese, parish or organization: the Open to Work adults in the places the unit may target, their profiles without contact details, invitations to apply and Sent Invitations. Anyone out of reach is 404. Posters only.";

            /// <summary>Summary of GetTalentFilters.</summary>
            public const string GetTalentFiltersSummary = "Talent Search filters";

            /// <summary>Description of GetTalentFilters.</summary>
            public const string GetTalentFiltersDescription = "Returns whether the poster may filter on any place, the own places of a Parish Poster, the skills, the employment types and the workplace types.";

            /// <summary>Summary of SearchTalent.</summary>
            public const string SearchTalentSummary = "Search talent";

            /// <summary>Description of SearchTalent.</summary>
            public const string SearchTalentDescription = "Returns one page (at most 50) of the Open to Work adults in the unit's reach, filtered by keywords, place, skills and wanted types and sorted by best match, recently updated or name; rate limited per account.";

            /// <summary>Summary of GetTalentProfile.</summary>
            public const string GetTalentProfileSummary = "Talent profile";

            /// <summary>Description of GetTalentProfile.</summary>
            public const string GetTalentProfileDescription = "Returns the live profile of one person in reach without e-mail, résumés or birth date, what they want and the unit's invitations; records the opening; at most 200 different people a day per account and 500 per employer unit; rate limited per account.";

            /// <summary>Summary of GetInviteJobs.</summary>
            public const string GetInviteJobsSummary = "Invite form";

            /// <summary>Description of GetInviteJobs.</summary>
            public const string GetInviteJobsDescription = "Returns the person's name and one page of the unit's Open jobs by title, each with whether it can be chosen or why not; rate limited per account.";

            /// <summary>Summary of InviteToApply.</summary>
            public const string InviteToApplySummary = "Invite to apply";

            /// <summary>Description of InviteToApply.</summary>
            public const string InviteToApplyDescription = "Invites a person in reach to apply for an Open job of the unit that the person can see, with an optional note; one invitation per job and person; limited per poster, unit and person; answers the new id.";

            /// <summary>Summary of GetSentInvitations.</summary>
            public const string GetSentInvitationsSummary = "Sent invitations";

            /// <summary>Description of GetSentInvitations.</summary>
            public const string GetSentInvitationsDescription = "Returns one page (at most 50) of the unit's invitations, filtered by job, status and name and sorted newest, oldest or by name.";

            /// <summary>Summary of WithdrawInvitation.</summary>
            public const string WithdrawInvitationSummary = "Withdraw an invitation";

            /// <summary>Description of WithdrawInvitation.</summary>
            public const string WithdrawInvitationDescription = "Withdraws a Pending invitation of the unit; the person no longer sees it.";
        }

        /// <summary>
        /// Swagger texts of the InvitationController actions (phase JP7).
        /// </summary>
        public static class Invitation
        {
            /// <summary>Text shown under the controller name.</summary>
            public const string ControllerDescription = "The invitations to apply the signed-in Job Seeker received: My Invitations, Not Interested with an optional block of the employer, Blocked Employers and Unblock. Job Seekers only.";

            /// <summary>Summary of GetMyInvitations.</summary>
            public const string GetMyInvitationsSummary = "My invitations";

            /// <summary>Description of GetMyInvitations.</summary>
            public const string GetMyInvitationsDescription = "Returns one page (at most 50) of the invitations received, Pending only or all, newest first, and marks the invitation notices read.";

            /// <summary>Summary of DeclineInvitation.</summary>
            public const string DeclineInvitationSummary = "Decline an invitation";

            /// <summary>Description of DeclineInvitation.</summary>
            public const string DeclineInvitationDescription = "Answers a Pending invitation Not Interested; optionally the employer can no longer find or invite the seeker.";

            /// <summary>Summary of GetBlockedEmployers.</summary>
            public const string GetBlockedEmployersSummary = "Blocked employers";

            /// <summary>Description of GetBlockedEmployers.</summary>
            public const string GetBlockedEmployersDescription = "Returns one page (at most 50) of the employers the seeker blocked, newest first.";

            /// <summary>Summary of UnblockEmployer.</summary>
            public const string UnblockEmployerSummary = "Unblock an employer";

            /// <summary>Description of UnblockEmployer.</summary>
            public const string UnblockEmployerDescription = "Removes the seeker's block of an employer, so it can invite the seeker again.";
        }

        /// <summary>
        /// Swagger text of DashboardController (phase JP9).
        /// </summary>
        public static class Dashboard
        {
            /// <summary>The text under the controller name.</summary>
            public const string ControllerDescription = "The landing page of each Job Portal role: the poster's figures of its unit and the seeker's own figures.";

            /// <summary>Summary of GetPosterDashboard.</summary>
            public const string GetPosterDashboardSummary = "Poster dashboard";

            /// <summary>Description of GetPosterDashboard.</summary>
            public const string GetPosterDashboardDescription = "Returns the unit's jobs by state, the applicants of its Open and Scheduled jobs by status, the jobs closing soon, the interviews of the next 7 days and the invitation counts.";

            /// <summary>Summary of GetSeekerDashboard.</summary>
            public const string GetSeekerDashboardSummary = "Seeker dashboard";

            /// <summary>Description of GetSeekerDashboard.</summary>
            public const string GetSeekerDashboardDescription = "Returns the seeker's applications by status, the interviews of the next 7 days, the new alert jobs, the pending invitations and the profile completeness.";
        }

        /// <summary>
        /// Swagger text of ReportController (phase JP9).
        /// </summary>
        public static class Report
        {
            /// <summary>The text under the controller name.</summary>
            public const string ControllerDescription = "The poster's reports of its unit (jobs, applicants, interviews): one page at a time or the same filter as an Excel file.";

            /// <summary>Summary of GetJobReport.</summary>
            public const string GetJobReportSummary = "Job Report";

            /// <summary>Description of GetJobReport.</summary>
            public const string GetJobReportDescription = "Returns one page (at most 50) of the unit's jobs with their application, interview, invitation and website counts.";

            /// <summary>Summary of ExportJobReport.</summary>
            public const string ExportJobReportSummary = "Export the Job Report";

            /// <summary>Description of ExportJobReport.</summary>
            public const string ExportJobReportDescription = "Returns the Job Report of the same filter as an Excel workbook (at most 10,000 rows).";

            /// <summary>Summary of GetApplicantReport.</summary>
            public const string GetApplicantReportSummary = "Applicant Report";

            /// <summary>Description of GetApplicantReport.</summary>
            public const string GetApplicantReportDescription = "Returns one page (at most 50) of the applications to the unit's jobs, without contact details.";

            /// <summary>Summary of ExportApplicantReport.</summary>
            public const string ExportApplicantReportSummary = "Export the Applicant Report";

            /// <summary>Description of ExportApplicantReport.</summary>
            public const string ExportApplicantReportDescription = "Returns the Applicant Report of the same filter as an Excel workbook; a minor is never named and has no e-mail.";

            /// <summary>Summary of GetInterviewReport.</summary>
            public const string GetInterviewReportSummary = "Interview Report";

            /// <summary>Description of GetInterviewReport.</summary>
            public const string GetInterviewReportDescription = "Returns one page (at most 50) of the unit's interviews starting in a date range of at most 366 days.";

            /// <summary>Summary of ExportInterviewReport.</summary>
            public const string ExportInterviewReportSummary = "Export the Interview Report";

            /// <summary>Description of ExportInterviewReport.</summary>
            public const string ExportInterviewReportDescription = "Returns the Interview Report of the same filter as an Excel workbook, with the times in UTC and each interview's time zone.";
        }
    }
}
