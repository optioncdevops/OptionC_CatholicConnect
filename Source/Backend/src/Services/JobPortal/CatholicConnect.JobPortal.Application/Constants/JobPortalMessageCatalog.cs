namespace CatholicConnect.JobPortal.Application.Constants
{
    /// <summary>
    /// JobPortal-specific status codes returned in ResultArgs.StatusCode, in addition to the shared ErrorCodes.
    /// </summary>
    public static class JobPortalErrorCodes
    {
        /// <summary>HTTP 429: the message rate of phase JP5 was reached (D5-8). Not in the shared ErrorCodes; mapped to a 429 answer by TooManyRequestsResultFilter.</summary>
        public const int TooManyRequests = 429;
    }

    /// <summary>
    /// JobPortal-specific user-facing messages returned in ResultArgs.StatusMessage, in addition to the shared ErrorMessages (sentence case, rule 0.27).
    /// </summary>
    public static class JobPortalMessages
    {
        /// <summary>Validation: the CFR launch code is missing.</summary>
        public const string LaunchCodeRequired = "Launch code is required.";

        /// <summary>Validation: the CFR launch code is longer than AuthenticationLimits.LaunchCodeMaxLength.</summary>
        public const string LaunchCodeTooLong = "Launch code must be at most 200 characters.";

        /// <summary>CFR refused the launch code (used, expired or unknown).</summary>
        public const string LaunchFailed = "Sign-in from CFR failed. Open Job Portal from CFR again.";

        /// <summary>The e-mail CFR proved has no account in our system (decision JP-D2).</summary>
        public const string LaunchNoAccount = "Job Portal is open only to people who have an account in Catholic Connect.";

        /// <summary>Signed in with the only account of the e-mail.</summary>
        public const string SignedInSuccessfully = "Signed in successfully.";

        /// <summary>Signed in with the first of several accounts: the person chooses one.</summary>
        public const string ChooseAccount = "Choose the account to use in Job Portal.";

        /// <summary>The person switched to another account of their e-mail.</summary>
        public const string AccountChanged = "Account changed successfully.";

        /// <summary>Validation: no account was chosen.</summary>
        public const string AccountIdRequired = "Account is required.";

        /// <summary>The chosen account is not one of the signed-in person's accounts, or is no longer active.</summary>
        public const string AccountNotFound = "Account not found.";

        /// <summary>The account of the token is no longer active (its source account was removed or deactivated).</summary>
        public const string AccountInactive = "Your account is no longer active. Open Job Portal from CFR again.";

        /// <summary>The session of the e-mail has ended (the last CFR launch plus the token lifetime): switching the account does not extend it.</summary>
        public const string SessionEnded = "Your Job Portal session has ended. Open Job Portal from CFR again.";

        /// <summary>The rate limit of the anonymous sign-in refused the call (429).</summary>
        public const string TooManyRequests = "Too many requests. Try again in a minute.";

        /// <summary>Validation: the e-mail of a password form is missing.</summary>
        public const string EmailRequired = "E-mail is required.";

        /// <summary>Validation: the e-mail of a password form is not a valid address.</summary>
        public const string EmailInvalid = "Enter a valid e-mail address.";

        /// <summary>Validation: the e-mail of a password form is longer than AuthenticationLimits.EmailMaxLength.</summary>
        public const string EmailTooLong = "E-mail must be at most 255 characters.";

        /// <summary>Validation: the password of the sign-in form is missing.</summary>
        public const string PasswordRequired = "Password is required.";

        /// <summary>Validation: a password is longer than AuthenticationLimits.PasswordMaxLength.</summary>
        public const string PasswordTooLong = "Password must be at most 40 characters.";

        /// <summary>Validation: the new password of a reset is missing.</summary>
        public const string NewPasswordRequired = "New password is required.";

        /// <summary>Validation: the new password is shorter than AuthenticationLimits.PasswordMinLength.</summary>
        public const string NewPasswordTooShort = "New password must be at least 8 characters.";

        /// <summary>Validation: the new password does not match AuthenticationLimits.PasswordPattern.</summary>
        public const string NewPasswordWeak = "New password must contain an upper-case letter, a lower-case letter, a digit and a special character.";

        /// <summary>Validation: the token of the reset link is missing.</summary>
        public const string ResetTokenRequired = "The reset link is not complete. Open the link of the e-mail again.";

        /// <summary>Validation: the token of the reset link is longer than PasswordResetLimits.TokenMaxLength.</summary>
        public const string ResetTokenTooLong = "The reset link is invalid or has expired.";

        /// <summary>The password sign-in was refused: one text for a wrong password, an unknown e-mail and a person with no Job Portal account (no enumeration).</summary>
        public const string SignInFailed = "The e-mail or password is incorrect.";

        /// <summary>The e-mail is locked after too many wrong passwords (SignInLimits); the same text for a known and an unknown e-mail. {0} is SignInLimits.LockMinutes.</summary>
        public static readonly System.Text.CompositeFormat SignInLocked = System.Text.CompositeFormat.Parse("Too many attempts. Try again in {0} minutes.");

        /// <summary>The answer of every forgot-password request, whether or not the e-mail belongs to a user with a password.</summary>
        public const string ForgotPasswordNeutral = "If the e-mail belongs to an account with a password, a reset link has been sent.";

        /// <summary>The password was replaced with a reset link.</summary>
        public const string PasswordResetSuccessful = "Your password has been reset. Sign in with the new password.";

        /// <summary>The reset token is unknown, used or expired, or its user may no longer sign in.</summary>
        public const string ResetLinkInvalid = "The reset link is invalid or has expired.";

        /// <summary>A poster action asked by an account that is not a current Poster.</summary>
        public const string PosterOnly = "Only a job poster of a diocese, parish or organization can do this.";

        /// <summary>The job does not exist, was deleted or belongs to another unit.</summary>
        public const string JobNotFound = "Job not found.";

        /// <summary>The hiring unit is not the poster's unit or an active institution it sponsors (JobManageStatus.HiringNotAllowed).</summary>
        public const string HiringUnitNotAllowed = "You can post jobs only for your own diocese, parish or organization, or for an institution it sponsors.";

        /// <summary>A category or lookup id no longer exists (JobManageStatus.LookupInvalid).</summary>
        public const string LookupInvalid = "A chosen option is no longer available. Reload the page and try again.";

        /// <summary>The closing date has passed or is before the publish date (JobManageStatus.ClosingDatePassed).</summary>
        public const string ClosingDatePassed = "The closing date has passed or is before the publish date. Choose a later closing date.";

        /// <summary>UpdateJob of a Closed job.</summary>
        public const string JobNotEditable = "A closed job cannot be changed. Reopen it first.";

        /// <summary>PublishJob of a job that is not a Draft or Scheduled.</summary>
        public const string JobNotPublishable = "Only a draft or scheduled job can be published.";

        /// <summary>CloseJob of a job that is not Scheduled or Open.</summary>
        public const string JobNotClosable = "Only a scheduled or open job can be closed.";

        /// <summary>ReopenJob of a job that is not Closed.</summary>
        public const string JobNotReopenable = "Only a closed job can be reopened.";

        /// <summary>DeleteJob of a job that is not a Draft.</summary>
        public const string JobNotDeletable = "Only a draft can be deleted. Close the job instead.";

        /// <summary>A job was published now.</summary>
        public const string JobPublished = "Published successfully.";

        /// <summary>A job was scheduled for a later moment.</summary>
        public const string JobScheduled = "Scheduled successfully.";

        /// <summary>A job was closed by hand.</summary>
        public const string JobClosed = "Closed successfully.";

        /// <summary>A job was reopened.</summary>
        public const string JobReopened = "Reopened successfully.";

        /// <summary>A job was duplicated as a new Draft.</summary>
        public const string JobDuplicated = "Duplicated successfully. The copy is a draft.";

        /// <summary>A cover photo, job-description file or logo was removed.</summary>
        public const string FileRemoved = "Removed successfully.";

        /// <summary>A cover photo, job-description file or logo that does not exist (or is missing on disk).</summary>
        public const string FileNotFound = "File not found.";

        /// <summary>Validation: no hiring unit.</summary>
        public const string HiringUnitRequired = "Choose who you are hiring for.";

        /// <summary>Validation: the job title is missing or longer than JobLimits.TitleMaxLength.</summary>
        public const string TitleRequired = "Job title is required and must be at most 150 characters.";

        /// <summary>Validation: the Curia office is longer than JobLimits.CuriaOfficeMaxLength.</summary>
        public const string CuriaOfficeTooLong = "Curia office must be at most 150 characters.";

        /// <summary>Validation: no category.</summary>
        public const string CategoryRequired = "Category is required.";

        /// <summary>Validation: no employment type.</summary>
        public const string EmploymentTypeRequired = "Employment type is required.";

        /// <summary>Validation: openings outside 1 to JobLimits.OpeningsMax.</summary>
        public const string OpeningsInvalid = "Number of openings must be between 1 and 999.";

        /// <summary>Validation: About the Role has no text (also after sanitising).</summary>
        public const string AboutRoleRequired = "About the role is required.";

        /// <summary>Validation: a rich text part is longer than JobLimits.RichTextMaxLength.</summary>
        public const string RichTextTooLong = "Each description part must be at most 20,000 characters including formatting.";

        /// <summary>Validation: an experience or education level id below 1.</summary>
        public const string LevelInvalid = "Choose a level from the list.";

        /// <summary>Validation: no workplace type.</summary>
        public const string WorkplaceTypeRequired = "Workplace type is required.";

        /// <summary>Validation: the location is missing or longer than JobLimits.LocationMaxLength.</summary>
        public const string LocationRequired = "Location is required and must be at most 200 characters.";

        /// <summary>Validation: a salary figure outside 0 to JobLimits.SalaryMax.</summary>
        public const string SalaryInvalid = "Salary must be between 0 and 99,999,999.99.";

        /// <summary>Validation: SalaryTo below SalaryFrom.</summary>
        public const string SalaryRangeInvalid = "The highest salary must not be lower than the lowest salary.";

        /// <summary>Validation: the currency is not three capital letters.</summary>
        public const string CurrencyInvalid = "Currency must be a three-letter code such as USD.";

        /// <summary>Validation: a salary without its period, or a period outside 1 to 3.</summary>
        public const string SalaryPerRequired = "Choose whether the salary is per hour, month or year.";

        /// <summary>Validation: no closing date, or one before today anywhere.</summary>
        public const string ClosingDateRequired = "Closing date is required and must be today or later.";

        /// <summary>Validation: the contact name is longer than JobLimits.ContactNameMaxLength.</summary>
        public const string ContactNameTooLong = "Contact name must be at most 100 characters.";

        /// <summary>Validation: the contact e-mail is not an e-mail address or is too long.</summary>
        public const string ContactEmailInvalid = "Contact e-mail is not a valid e-mail address.";

        /// <summary>Validation: the contact phone has other characters or is too long.</summary>
        public const string ContactPhoneInvalid = "Contact phone may hold only digits, spaces and + ( ) - . and at most 20 characters.";

        /// <summary>Validation: an apply method outside 1 to 2.</summary>
        public const string ApplyMethodInvalid = "Choose how people apply.";

        /// <summary>Validation: the application link is missing (method 2), not an absolute https address or too long.</summary>
        public const string ApplyUrlInvalid = "The application link must be an https address of at most 500 characters.";

        /// <summary>Validation: a resume or cover letter mode outside 1 to 3.</summary>
        public const string FormModeInvalid = "Choose Required, Optional or Hidden.";

        /// <summary>Validation: more than 20 skills, an id that is not above 0, or a repeat (skills are chosen from the fixed list, JP1c).</summary>
        public const string SkillsInvalid = "Choose at most 20 skills from the list, each once.";

        /// <summary>Validation: too many languages, an empty or too long one, or a repeat.</summary>
        public const string LanguagesInvalid = "Add at most 10 languages of at most 50 characters each, without repeats.";

        /// <summary>Validation: too many requirements, or an empty or too long one.</summary>
        public const string RequirementsInvalid = "Add at most 20 requirements of at most 300 characters each.";

        /// <summary>Validation: no job id.</summary>
        public const string JobIdRequired = "Job is required.";

        /// <summary>Validation: a state filter outside 1 to 4.</summary>
        public const string StateInvalid = "Choose a state from the list.";

        /// <summary>Validation: no image, or one that is not JPEG, PNG or WebP by its first bytes and extension, or larger than 2 MB (JP-D21).</summary>
        public const string ImageInvalid = "The image must be a JPEG, PNG or WebP file of at most 2 MB.";

        /// <summary>Validation: no file, or one that is not a PDF by its first bytes and extension, or larger than 5 MB (JP-D21).</summary>
        public const string PdfInvalid = "The file must be a PDF of at most 5 MB.";

        /// <summary>Validation: the uploaded file name is longer than JobLimits.UploadNameMaxLength.</summary>
        public const string FileNameTooLong = "The file name must be at most 150 characters.";

        /// <summary>Validation: the employer about text is longer than EmployerLimits.AboutMaxLength.</summary>
        public const string AboutTooLong = "About must be at most 20,000 characters including formatting.";

        /// <summary>Validation: the website is not an absolute https address or is too long.</summary>
        public const string WebsiteInvalid = "Website must be an https address of at most 255 characters.";

        /// <summary>SaveJobForm of a locked form (JobManageStatus.FormLocked): an existing question was changed or removed, or a new question is required.</summary>
        public const string FormLocked = "This form is locked because people have applied. Existing questions cannot be changed or removed, and new questions must be optional.";

        /// <summary>The question set breaks a rule the procedure checks again, or names a question or option that is not the job's (JobManageStatus.LookupInvalid).</summary>
        public const string FormInvalid = "The application form is not valid. Reload the page, check the questions and try again.";

        /// <summary>The form template does not exist, was deleted or belongs to another unit.</summary>
        public const string FormTemplateNotFound = "Form template not found.";

        /// <summary>Another live form template of the unit has the name (JobManageStatus.NameTaken).</summary>
        public const string FormTemplateNameTaken = "A form template with this name already exists.";

        /// <summary>Validation: no question list, or more than FormLimits.QuestionsMax questions.</summary>
        public const string QuestionsTooMany = "A form can have at most 20 questions.";

        /// <summary>Validation: a question of the list is null (an empty element in the JSON array).</summary>
        public const string QuestionRequired = "Each question is required.";

        /// <summary>Validation: a question kind outside 1 to 9.</summary>
        public const string QuestionKindInvalid = "Choose a question type from the list.";

        /// <summary>Validation: a question without text, or longer than FormLimits.QuestionTextMaxLength.</summary>
        public const string QuestionTextRequired = "Question text is required and must be at most 300 characters.";

        /// <summary>Validation: a help text longer than FormLimits.HelpTextMaxLength.</summary>
        public const string HelpTextTooLong = "Help text must be at most 500 characters.";

        /// <summary>Validation: options on a question kind that has none, or no option list.</summary>
        public const string OptionsNotAllowed = "Only Yes / No, single choice and multiple choice questions have options.";

        /// <summary>Validation: a Yes / No question without exactly two options.</summary>
        public const string YesNoOptionsInvalid = "A Yes / No question has exactly two options, Yes and No.";

        /// <summary>Validation: a single or multiple choice question without 2 to 20 options.</summary>
        public const string ChoiceOptionsInvalid = "A choice question needs 2 to 20 options.";

        /// <summary>Validation: an option of a choice question without text, or longer than FormLimits.OptionTextMaxLength.</summary>
        public const string OptionTextRequired = "Each option text is required and must be at most 150 characters.";

        /// <summary>Validation: an option of a Yes / No question longer than FormLimits.OptionTextMaxLength (the server sets its text, but the request may not
        /// carry a longer one).</summary>
        public const string OptionTextTooLong = "Each option text must be at most 150 characters.";

        /// <summary>Validation: two options of one question with the same text.</summary>
        public const string OptionTextsNotUnique = "Option texts must be unique within a question.";

        /// <summary>Validation: every option of a question is a screen-out answer.</summary>
        public const string ScreenOutAllOptions = "At least one option of a question must not screen out the applicant.";

        /// <summary>Validation: a question or option id below 1, or the same id twice in the form.</summary>
        public const string FormIdsInvalid = "A question or option id is not valid. Reload the page and try again.";

        /// <summary>Validation: a template name missing or longer than FormLimits.TemplateNameMaxLength.</summary>
        public const string TemplateNameRequired = "Template name is required and must be at most 100 characters.";

        /// <summary>Validation: no form template id.</summary>
        public const string TemplateIdRequired = "Form template is required.";

        /// <summary>Validation: no place list was sent (an empty list is allowed: no audience).</summary>
        public const string AudienceRequired = "Choose Everyone or chosen places.";

        /// <summary>Validation: more places than AudienceLimits.PlacesMax.</summary>
        public const string AudienceTooManyPlaces = "A job can be shown to at most 50 places.";

        /// <summary>Validation: Everyone sent together with other places.</summary>
        public const string AudienceEveryoneExclusive = "Everyone cannot be combined with chosen places.";

        /// <summary>
        /// Validation and JobManageStatus.LookupInvalid (-6) of SaveJobAudience: a place of an unknown kind, an id that does not fit its kind, a place that is
        /// missing or deleted, or (for a Parish Poster) a place that is not its own parish, deanery or diocese.
        /// </summary>
        public const string AudienceInvalid = "Choose a diocese, deanery or parish from the list.";

        /// <summary>Validation: the same place twice in the list.</summary>
        public const string AudiencePlacesNotUnique = "Each place can be chosen only once.";

        /// <summary>JobManageStatus.AudienceMissing (-9): publishing or reopening a job that has no audience.</summary>
        public const string AudienceMissing = "Choose who can see this job before you publish or reopen it.";

        /// <summary>JobManageStatus.AudienceNotAllowed (-10): a stored place of the audience can no longer be chosen (deleted, or no longer the poster's own).</summary>
        public const string AudienceNotAllowed = "Some places this job is shown to can no longer be chosen. Check who can see it before you publish or reopen it.";

        /// <summary>Validation: the place picker was asked for a kind other than diocese, deanery or parish.</summary>
        public const string PlaceKindInvalid = "Choose diocese, deanery or parish as the kind of place.";

        /// <summary>Validation: the diocese filter of the place picker is not a valid id.</summary>
        public const string DioceseFilterInvalid = "Choose a diocese from the list.";

        /// <summary>Validation: the group list of SaveJobAudience was not sent (phase JP8 D8-15: a missing list never means "no groups").</summary>
        public const string AudienceGroupsRequired = "Choose the groups, or none.";

        /// <summary>Validation: more groups than AudienceLimits.GroupsMax (phase JP8).</summary>
        public const string AudienceTooManyGroups = "Choose at most 20 groups.";

        /// <summary>Validation: a group was sent more than once (phase JP8).</summary>
        public const string AudienceGroupsNotUnique = "Each group can be chosen only once.";

        /// <summary>
        /// Validation (a group kind or id out of range) and JobManageStatus.AudienceGroupNotAllowed (-11, 422) of SaveJobAudience: a group the poster may not choose
        /// now (phase JP8 D8-4); also the 422 of the group picker for a kind without choices.
        /// </summary>
        public const string AudienceGroupInvalid = "Some groups cannot be chosen for this job.";

        /// <summary>JobManageStatus.AudienceGroupNotAllowed (-11, 422) of PublishJob and ReopenJob: a stored group can no longer be chosen (phase JP8 D8-4).</summary>
        public const string AudienceGroupNotAllowed = "Some groups this job is shown to can no longer be chosen. Change who can see it, then try again.";

        /// <summary>Validation: SaveJobAudience was sent without the version read by GetJobAudience (script 778).</summary>
        public const string AudienceVersionRequired = "Reload who can see this job, then try again.";

        /// <summary>JobManageStatus.AudienceChanged (-12, 409) of SaveJobAudience: the job changed since its audience was read (script 778).</summary>
        public const string AudienceChanged = "Who can see this job was changed by someone else. Reload, then try again.";

        /// <summary>Validation: the group picker was asked for a kind that is not a valid id (phase JP8).</summary>
        public const string GroupKindInvalid = "Choose a kind of group from the list.";

        /// <summary>Validation: the group picker was asked for more than AudienceLimits.GroupPageSizeMax rows (phase JP8).</summary>
        public const string GroupPageSizeInvalid = "Choose a page size of at most 50.";

        /// <summary>SeekerAccessFilter and SeekerStatus.NotSeeker (-2): the account is not a current Job Seeker (phase JP3, D3-1).</summary>
        public const string SeekerOnly = "This page is for job seekers.";

        /// <summary>Validation: the headline is longer than ProfileLimits.HeadlineMaxLength.</summary>
        public const string HeadlineTooLong = "Headline must be at most 150 characters.";

        /// <summary>Validation: the about text is longer than ProfileLimits.TextMaxLength.</summary>
        public const string ProfileAboutTooLong = "About must be at most 2,000 characters.";

        /// <summary>Validation: no list was sent to a section save (an empty list clears the section).</summary>
        public const string ProfileItemsRequired = "Send the list of this section; an empty list clears it.";

        /// <summary>Validation: an entry of a section list is missing.</summary>
        public const string ProfileItemInvalid = "Each entry of the list must be filled in.";

        /// <summary>Validation: more experiences than ProfileLimits.ExperiencesMax.</summary>
        public const string ExperiencesTooMany = "A profile can have at most 20 experiences.";

        /// <summary>Validation: the job title of an experience is missing.</summary>
        public const string ExperienceTitleRequired = "Job title is required.";

        /// <summary>Validation: the job title of an experience is too long.</summary>
        public const string ExperienceTitleTooLong = "Job title must be at most 150 characters.";

        /// <summary>Validation: the organization of an experience is missing.</summary>
        public const string ExperienceOrganizationRequired = "Organization is required.";

        /// <summary>Validation: the organization of an experience is too long.</summary>
        public const string ExperienceOrganizationTooLong = "Organization must be at most 150 characters.";

        /// <summary>Validation: the location of an experience is too long.</summary>
        public const string ExperienceLocationTooLong = "Location must be at most 150 characters.";

        /// <summary>Validation: the start month of an experience is missing.</summary>
        public const string ExperienceStartRequired = "Start month is required.";

        /// <summary>Validation: a month that is not the first day of a month.</summary>
        public const string MonthInvalid = "Choose a month (the first day of the month).";

        /// <summary>Validation: the end month of an experience is before its start month.</summary>
        public const string ExperienceEndBeforeStart = "End month cannot be before the start month.";

        /// <summary>Validation: a description of an experience or a certification is too long.</summary>
        public const string DescriptionTooLong = "Description must be at most 2,000 characters.";

        /// <summary>Validation: more education entries than ProfileLimits.EducationMax.</summary>
        public const string EducationTooMany = "A profile can have at most 10 education entries.";

        /// <summary>Validation: the school of an education entry is missing.</summary>
        public const string SchoolRequired = "School is required.";

        /// <summary>Validation: the school of an education entry is too long.</summary>
        public const string SchoolTooLong = "School must be at most 150 characters.";

        /// <summary>Validation: the qualification of an education entry is too long.</summary>
        public const string QualificationTooLong = "Qualification must be at most 150 characters.";

        /// <summary>Validation: the field of study of an education entry is too long.</summary>
        public const string FieldTooLong = "Field of study must be at most 150 characters.";

        /// <summary>Validation: the education level id is not valid.</summary>
        public const string EducationLevelInvalid = "Choose an education level from the list.";

        /// <summary>Validation: a year of an education entry is outside 1950 to this year + 10.</summary>
        public const string YearInvalid = "Year must be between 1950 and ten years from now.";

        /// <summary>Validation: the end year of an education entry is before its start year.</summary>
        public const string EndYearBeforeStart = "End year cannot be before the start year.";

        /// <summary>Validation: more certifications than ProfileLimits.CertificationsMax.</summary>
        public const string CertificationsTooMany = "A profile can have at most 20 certifications.";

        /// <summary>Validation: the name of a certification is missing.</summary>
        public const string CertificationNameRequired = "Certification name is required.";

        /// <summary>Validation: the name of a certification is too long.</summary>
        public const string CertificationNameTooLong = "Certification name must be at most 150 characters.";

        /// <summary>Validation: the issuer of a certification is too long.</summary>
        public const string IssuerTooLong = "Issuer must be at most 150 characters.";

        /// <summary>Validation: the expiry month of a certification is before its issue month.</summary>
        public const string ExpiresBeforeIssued = "Expiry month cannot be before the issue month.";

        /// <summary>Validation: the link of a certification is not an https address of at most 500 characters.</summary>
        public const string CertificationLinkInvalid = "Link must be an https address of at most 500 characters.";

        /// <summary>Validation: no skill id list was sent.</summary>
        public const string SkillIdsRequired = "Send the list of skills; an empty list clears it.";

        /// <summary>Validation: more skills than ProfileLimits.SkillsMax.</summary>
        public const string SkillsTooMany = "A profile can have at most 50 skills.";

        /// <summary>Validation: a skill id is not valid, or is sent twice.</summary>
        public const string ProfileSkillInvalid = "Choose each skill from the list once.";

        /// <summary>Validation: more languages than ProfileLimits.LanguagesMax.</summary>
        public const string LanguagesTooMany = "A profile can have at most 10 languages.";

        /// <summary>Validation: the name of a language is missing.</summary>
        public const string LanguageNameRequired = "Language is required.";

        /// <summary>Validation: the name of a language is too long.</summary>
        public const string LanguageNameTooLong = "Language must be at most 50 characters.";

        /// <summary>Validation: the same language twice.</summary>
        public const string LanguagesNotUnique = "Each language can be added only once.";

        /// <summary>Validation: the level of a language is not valid.</summary>
        public const string LanguageLevelInvalid = "Choose a language level from the list.";

        /// <summary>Validation: more badge choices than ProfileLimits.BadgesMax, or a badge that is not valid or sent twice.</summary>
        public const string BadgesInvalid = "Choose each badge from your list once.";

        /// <summary>SeekerStatus.Invalid (-3) of a profile, résumé or preference save: the procedure found a value that breaks a rule.</summary>
        public const string SeekerValueInvalid = "Some values are not valid. Check them and try again.";

        /// <summary>SeekerStatus.LookupInvalid (-4) of a profile save: a skill, level or badge that is not available now.</summary>
        public const string ProfileLookupInvalid = "Some choices are no longer available. Reload the page and try again.";

        /// <summary>Validation: no résumé file, or an empty one.</summary>
        public const string ResumeFileRequired = "Choose a résumé file.";

        /// <summary>The résumé file is larger than ResumeLimits.MaxBytes (413).</summary>
        public const string ResumeTooLarge = "A résumé can be at most 5 MB.";

        /// <summary>The résumé file is not a PDF, DOC or DOCX by its extension and first bytes (415).</summary>
        public const string ResumeTypeInvalid = "A résumé must be a PDF, DOC or DOCX file.";

        /// <summary>Validation: the name of a résumé is missing (and the file name gives none).</summary>
        public const string ResumeNameRequired = "Résumé name is required.";

        /// <summary>Validation: the name of a résumé is too long or holds a character a file name cannot have.</summary>
        public const string ResumeNameInvalid = "Résumé name must be at most 100 characters, without \\ / : * ? \" < > |.";

        /// <summary>Validation: the résumé id is missing.</summary>
        public const string ResumeIdRequired = "Résumé id is required.";

        /// <summary>SeekerStatus.ResumeLimit (-5): the account already has ResumeLimits.ResumesMax résumés (409).</summary>
        public const string ResumeLimitReached = "You can keep at most 5 résumés. Delete one before you upload another.";

        /// <summary>SeekerStatus.NotFound (-1): the résumé does not exist or is not the account's (404).</summary>
        public const string ResumeNotFound = "Résumé not found.";

        /// <summary>Set default of My Résumés.</summary>
        public const string ResumeDefaultSet = "Default résumé updated successfully.";

        /// <summary>Validation: no employment type, workplace type or place list was sent.</summary>
        public const string PreferenceListsRequired = "Send the employment types, workplace types and places; an empty list is allowed.";

        /// <summary>Validation: an employment or workplace type id is not valid, or is sent twice.</summary>
        public const string PreferenceTypeInvalid = "Choose each type from the list once.";

        /// <summary>Validation: more places than PreferenceLimits.PlacesMax.</summary>
        public const string PreferencePlacesTooMany = "You can choose at most 5 places.";

        /// <summary>Validation and SeekerStatus.LookupInvalid (-4) of SavePreferences: a place of an unknown kind, an id that is not valid, a place twice, or a
        /// place, employment type or workplace type that does not exist or is not live.</summary>
        public const string PreferenceChoiceInvalid = "Choose each diocese, deanery, parish and type from the list once.";

        /// <summary>SeekerStatus.OpenToWorkAdultsOnly (-6): Open to Work for an account that is not adult (422, D3-8).</summary>
        public const string OpenToWorkAdultsOnly = "Open to Work is for people aged 18 or over.";

        /// <summary>Validation: a Find Jobs, Saved Jobs, Recently Viewed, employer jobs or My Applications page size above JobSearchLimits.PageSizeMax.</summary>
        public const string SeekerPageSizeInvalid = "Page size must be between 1 and 50.";

        /// <summary>Validation: a Find Jobs sort that is not 1, 2 or 3.</summary>
        public const string JobSortInvalid = "Choose a sort from the list.";

        /// <summary>Validation: a Find Jobs filter value that is not one of its choices (an id below 1, too many or repeated types, an unknown hiring kind or
        /// period).</summary>
        public const string JobFilterInvalid = "Choose each filter from the list.";

        /// <summary>Validation: the employer keys are missing or not valid (unit kind 1 to 3, unit id above 0).</summary>
        public const string EmployerKeyInvalid = "Choose an employer.";

        /// <summary>D4-4: the unit has no job the seeker may see, or does not exist (404).</summary>
        public const string EmployerNotFound = "Employer not found.";

        /// <summary>SavedJob/SaveJob done (also when the job was saved already).</summary>
        public const string JobSaved = "Job saved successfully.";

        /// <summary>SavedJob/UnsaveJob done (also when the job was not saved).</summary>
        public const string JobUnsaved = "Job removed from your saved jobs.";

        /// <summary>SeekerJobStatus.SavedLimit (-8): the account already has SavedJobLimits.SavedMax saved jobs (422, D4-5).</summary>
        public const string SavedJobLimitReached = "You can save at most 200 jobs. Remove one before you save another.";

        /// <summary>Validation: the choice of résumé is not valid (an id below 1, or both a library résumé and an upload).</summary>
        public const string ApplyResumeChoiceInvalid = "Choose one résumé from your list or upload one.";

        /// <summary>Validation: the cover letter is longer than ApplicationLimits.CoverLetterMaxLength.</summary>
        public const string CoverLetterTooLong = "Cover letter must be at most 4,000 characters.";

        /// <summary>Validation (400) and SeekerJobStatus.AnswersInvalid (-3, 422): an answer is missing, not for a question of the job, or breaks the rule of its
        /// kind (D4-8).</summary>
        public const string ApplyAnswersInvalid = "Some answers are missing or not valid. Check the form and try again.";

        /// <summary>Validation: an uploaded file of Apply has no name, or a name longer than ApplicationLimits.FileDisplayNameMaxLength.</summary>
        public const string ApplyFileNameInvalid = "Each file needs a name of at most 255 characters.";

        /// <summary>A file answer is larger than ResumeLimits.MaxBytes (413).</summary>
        public const string AnswerFileTooLarge = "Each file can be at most 5 MB.";

        /// <summary>A file answer is not a PDF, DOC or DOCX by its extension and first bytes (415).</summary>
        public const string AnswerFileTypeInvalid = "Each file must be a PDF, DOC or DOCX file.";

        /// <summary>SeekerJobStatus.ResumeRequired (-4): the job requires a résumé (422).</summary>
        public const string ApplyResumeRequired = "This job needs a résumé. Choose one or upload one.";

        /// <summary>SeekerJobStatus.CoverLetterRequired (-5): the job requires a cover letter (422).</summary>
        public const string ApplyCoverLetterRequired = "This job needs a cover letter.";

        /// <summary>SeekerJobStatus.AlreadyApplied (-6): one application per job and account, also after a withdrawal (409).</summary>
        public const string AlreadyApplied = "You have already applied to this job.";

        /// <summary>Apply done (201, D4-8).</summary>
        public const string ApplicationSent = "Your application has been sent.";

        /// <summary>D4-10: the application does not exist or is not the seeker's (404).</summary>
        public const string ApplicationNotFound = "Application not found.";

        /// <summary>Validation: the application id is missing.</summary>
        public const string ApplicationIdRequired = "Application is required.";

        /// <summary>Withdraw done (D4-11).</summary>
        public const string ApplicationWithdrawn = "Your application has been withdrawn.";

        /// <summary>SeekerJobStatus.NotWithdrawable (-7): the status is no longer Applied or Shortlisted (409).</summary>
        public const string ApplicationNotWithdrawable = "This application can no longer be withdrawn.";

        /// <summary>Validation: a My Applications status that is not 1 to 5.</summary>
        public const string ApplicationStatusInvalid = "Choose a status from the list.";

        /// <summary>SeekerJobStatus.NotClicked (-9): "I applied" before the employer's link was opened (409, D4-9).</summary>
        public const string ExternalNotOpened = "Open the employer's website before you mark this job as applied.";

        /// <summary>MarkExternalApplied done with applied = true.</summary>
        public const string ExternalAppliedSet = "Marked as applied.";

        /// <summary>MarkExternalApplied done with applied = false.</summary>
        public const string ExternalAppliedCleared = "Applied mark removed.";

        /// <summary>D5-1: the application is not of the poster's unit or does not exist (404).</summary>
        public const string ApplicantNotFound = "Applicant not found.";

        /// <summary>D5-1, D5-2: the interview is out of reach (404).</summary>
        public const string InterviewNotFound = "Interview not found.";

        /// <summary>D5-11: the notice is not the account's or does not exist (404).</summary>
        public const string NoticeNotFound = "Notice not found.";

        /// <summary>HiringStatus.Changed (-4, 409): the status is no longer the one the poster saw (D5-6).</summary>
        public const string ApplicationChanged = "This application has changed. Reload it and try again.";

        /// <summary>HiringStatus.Withdrawn (-6, 409): the seeker withdrew the application (D5-6, D5-15).</summary>
        public const string ApplicationWithdrawnBySeeker = "This application was withdrawn.";

        /// <summary>HiringStatus.NotAllowedChange (-5, 409): the change is not one of D5-5.</summary>
        public const string StatusChangeNotAllowed = "This status change is not allowed.";

        /// <summary>ChangeApplicantStatus done.</summary>
        public const string StatusUpdated = "Status updated.";

        /// <summary>AddApplicantNote done (201).</summary>
        public const string NoteAdded = "Note added.";

        /// <summary>Validation and HiringStatus.Invalid of a note (D5-7).</summary>
        public const string NoteInvalid = "Note must be 1 to 1,000 characters of plain text.";

        /// <summary>Validation: a status change note longer than HiringLimits.NoteMaxLength or holding a control character.</summary>
        public const string StatusNoteInvalid = "Note must be at most 1,000 characters of plain text.";

        /// <summary>HiringStatus.LimitReached (-11, 422) of the notes.</summary>
        public const string NotesLimitReached = "This application has reached the limit of 200 notes.";

        /// <summary>Validation: the expected status is not 1 to 5.</summary>
        public const string ExpectedStatusInvalid = "The status you saw is not valid. Reload the application.";

        /// <summary>Validation: the new status is not Shortlisted, Selected or Not Selected.</summary>
        public const string NewStatusInvalid = "Choose Shortlisted, Selected or Not Selected.";

        /// <summary>Validation: the applicants sort is not "1" to "4".</summary>
        public const string ApplicantSortInvalid = "Choose a sort from the list.";

        /// <summary>Validation: the file id is missing.</summary>
        public const string FileIdRequired = "File is required.";

        /// <summary>Send message done (201).</summary>
        public const string MessageSent = "Message sent.";

        /// <summary>Validation and HiringStatus.Invalid of a message (D5-8).</summary>
        public const string MessageInvalid = "Message must be 1 to 2,000 characters of plain text.";

        /// <summary>HiringStatus.Withdrawn (-6, 409) of a message: the thread is read only (D5-8).</summary>
        public const string MessagesClosed = "Messages are closed for this application.";

        /// <summary>HiringStatus.TooManyMessages (-9, 429).</summary>
        public const string MessagesTooFast = "You are sending messages too quickly. Try again later.";

        /// <summary>HiringStatus.WaitForReply (-10, 409).</summary>
        public const string WaitForReply = "Wait for a reply before you send more messages.";

        /// <summary>ProposeInterview done (201).</summary>
        public const string InterviewProposed = "Interview proposed.";

        /// <summary>HiringStatus.AlreadyProposed (-7, 409).</summary>
        public const string InterviewAlreadyProposed = "An interview proposal is already waiting for an answer.";

        /// <summary>HiringStatus.NotAllowedChange (-5, 409) of a proposal: only a Shortlisted application (README flow 4).</summary>
        public const string InterviewNeedsShortlist = "Shortlist the applicant before you propose an interview.";

        /// <summary>HiringStatus.Invalid (-3, 422) of an interview.</summary>
        public const string InterviewInvalid = "Some interview details are not valid. Check them and try again.";

        /// <summary>HiringStatus.LimitReached (-11, 422) of the interviews.</summary>
        public const string InterviewsLimitReached = "This application has reached the limit of 20 interviews.";

        /// <summary>CancelInterview done.</summary>
        public const string InterviewCancelled = "Interview cancelled.";

        /// <summary>HiringStatus.InterviewClosed (-8, 409) of an answer (D5-10).</summary>
        public const string InterviewNotAnswerable = "This interview can no longer be answered.";

        /// <summary>HiringStatus.InterviewClosed (-8, 409) of a cancellation (D5-10).</summary>
        public const string InterviewNotCancellable = "This interview can no longer be cancelled.";

        /// <summary>AcceptInterview done.</summary>
        public const string InterviewAccepted = "Interview accepted.";

        /// <summary>AskAnotherTime done.</summary>
        public const string AnotherTimeRequested = "Your request for another time has been sent.";

        /// <summary>Validation: the interview id is missing.</summary>
        public const string InterviewIdRequired = "Interview is required.";

        /// <summary>Validation: the start is not 60 minutes to 180 days ahead.</summary>
        public const string InterviewStartInvalid = "The interview must start at least 1 hour and at most 180 days from now.";

        /// <summary>Validation: the time zone is not a known IANA id.</summary>
        public const string TimeZoneInvalid = "Choose a valid time zone.";

        /// <summary>Validation: the length is not 15 to 480 minutes.</summary>
        public const string DurationInvalid = "Length must be between 15 and 480 minutes.";

        /// <summary>Validation: the mode is not 1 to 3.</summary>
        public const string InterviewModeInvalid = "Choose in person, online or phone.";

        /// <summary>Validation: the place of an in-person or phone interview is missing or too long.</summary>
        public const string InterviewLocationInvalid = "Place must be 1 to 300 characters.";

        /// <summary>Validation: the link of an online interview is not an https address of at most 500 characters without spaces.</summary>
        public const string MeetingLinkInvalid = "Meeting link must be an https address of at most 500 characters.";

        /// <summary>Validation: the note of a proposal or a cancellation is too long or holds a control character.</summary>
        public const string InterviewNoteInvalid = "Note must be at most 1,000 characters of plain text.";

        /// <summary>Validation: the "times that suit me" note is missing or too long.</summary>
        public const string AnswerNoteInvalid = "Tell the employer which times suit you, in at most 500 characters.";

        /// <summary>MarkNoticeRead done.</summary>
        public const string NoticeMarkedRead = "Marked as read.";

        /// <summary>MarkAllNoticesRead done.</summary>
        public const string AllNoticesMarkedRead = "All notices marked as read.";

        /// <summary>The applicant of a notice sentence that starts with the name when no name may be shown (a minor applicant in the notice digest, 737).</summary>
        public const string NoticeApplicantFallback = "An applicant";

        /// <summary>The same as NoticeApplicantFallback inside a sentence ("A new message from an applicant about ...").</summary>
        public const string NoticeApplicantFallbackInSentence = "an applicant";

        /// <summary>Notice kind 1 with a count of 1: {0} the job title.</summary>
        public static readonly CompositeFormat NoticeNewApplication = CompositeFormat.Parse("A new application for {0}.");

        /// <summary>Notice kind 1 with a count above 1: {0} the count, {1} the job title.</summary>
        public static readonly CompositeFormat NoticeNewApplications = CompositeFormat.Parse("{0} new applications for {1}.");

        /// <summary>Notice kind 2: {0} the applicant, {1} the job title.</summary>
        public static readonly CompositeFormat NoticeApplicationWithdrawn = CompositeFormat.Parse("{0} withdrew the application for {1}.");

        /// <summary>Notice kind 3: {0} the job title, {1} the status name.</summary>
        public static readonly CompositeFormat NoticeStatusChanged = CompositeFormat.Parse("Your application for {0} is now {1}.");

        /// <summary>Notice kind 4 with a count of 1: {0} the sender (the employer or the applicant), {1} the job title.</summary>
        public static readonly CompositeFormat NoticeNewMessage = CompositeFormat.Parse("A new message from {0} about {1}.");

        /// <summary>Notice kind 4 with a count above 1: {0} the count, {1} the sender, {2} the job title.</summary>
        public static readonly CompositeFormat NoticeNewMessages = CompositeFormat.Parse("{0} new messages from {1} about {2}.");

        /// <summary>Notice kind 5: {0} the employer, {1} the job title.</summary>
        public static readonly CompositeFormat NoticeInterviewProposed = CompositeFormat.Parse("{0} proposed an interview for {1}.");

        /// <summary>Notice kind 6: {0} the applicant, {1} the job title.</summary>
        public static readonly CompositeFormat NoticeInterviewAccepted = CompositeFormat.Parse("{0} accepted the interview for {1}.");

        /// <summary>Notice kind 7: {0} the applicant, {1} the job title.</summary>
        public static readonly CompositeFormat NoticeAnotherTimeAsked = CompositeFormat.Parse("{0} asked for another interview time for {1}.");

        /// <summary>Notice kind 8: {0} the employer, {1} the job title.</summary>
        public static readonly CompositeFormat NoticeInterviewCancelled = CompositeFormat.Parse("{0} cancelled the interview for {1}.");

        /// <summary>A notice of a kind this version does not know: {0} the job title.</summary>
        public static readonly CompositeFormat NoticeOther = CompositeFormat.Parse("An update about {0}.");

        /// <summary>The name of ApplicationStatus.Applied in a notice.</summary>
        public const string StatusNameApplied = "Applied";

        /// <summary>The name of ApplicationStatus.Shortlisted in a notice.</summary>
        public const string StatusNameShortlisted = "Shortlisted";

        /// <summary>The name of ApplicationStatus.Selected in a notice.</summary>
        public const string StatusNameSelected = "Selected";

        /// <summary>The name of ApplicationStatus.NotSelected in a notice.</summary>
        public const string StatusNameNotSelected = "Not Selected";

        /// <summary>The name of ApplicationStatus.Withdrawn in a notice.</summary>
        public const string StatusNameWithdrawn = "Withdrawn";

        /// <summary>Notice kind 9 with a count of 1 (phase JP6, D6-7): {0} the alert's name.</summary>
        public static readonly CompositeFormat NoticeNewAlertJob = CompositeFormat.Parse("1 new job matches your alert \"{0}\".");

        /// <summary>Notice kind 9 with a count above 1: {0} the count, {1} the alert's name.</summary>
        public static readonly CompositeFormat NoticeNewAlertJobs = CompositeFormat.Parse("{0} new jobs match your alert \"{1}\".");

        /// <summary>Another account's alert or an unknown id (404, D6-1).</summary>
        public const string JobAlertNotFound = "Job alert not found.";

        /// <summary>AddJobAlert done.</summary>
        public const string JobAlertSaved = "Job alert saved.";

        /// <summary>UpdateJobAlert done.</summary>
        public const string JobAlertUpdated = "Job alert updated.";

        /// <summary>DeleteJobAlert done.</summary>
        public const string JobAlertDeleted = "Job alert deleted.";

        /// <summary>SetJobAlertPaused done (paused).</summary>
        public const string JobAlertPaused = "Job alert paused.";

        /// <summary>SetJobAlertPaused done (resumed).</summary>
        public const string JobAlertResumed = "Job alert resumed.";

        /// <summary>AlertStatus.NameTaken (-7, 409).</summary>
        public const string JobAlertNameTaken = "You already have an alert with this name.";

        /// <summary>AlertStatus.FilterInvalid (-3, 422): a filter the procedure checks live (an id that does not exist or is no longer active).</summary>
        public const string JobAlertFiltersInvalid = "Some filters are not valid. Check them and try again.";

        /// <summary>Validation: the category id is not above 0 (the same text as the frontend's form).</summary>
        public const string JobAlertCategoryInvalid = "Category is not valid.";

        /// <summary>Validation: an employment type id is out of range or given twice (the same text as the frontend's form).</summary>
        public const string JobAlertEmploymentTypeInvalid = "Employment Type is not valid.";

        /// <summary>Validation: a workplace type id is out of range or given twice (the same text as the frontend's form).</summary>
        public const string JobAlertWorkplaceTypeInvalid = "Workplace Type is not valid.";

        /// <summary>Validation: the hiring kind is not 1 to 4 (the same text as the frontend's form).</summary>
        public const string JobAlertHiringKindInvalid = "Hiring For is not valid.";

        /// <summary>Validation: the diocese id is not above 0 (the same text as the frontend's form).</summary>
        public const string JobAlertDioceseInvalid = "Diocese is not valid.";

        /// <summary>AlertStatus.LimitReached (-8, 422): JobAlertLimits.AlertsMax.</summary>
        public const string JobAlertLimitReached = "You can have at most 10 job alerts.";

        /// <summary>Validation: the alert name is missing.</summary>
        public const string JobAlertNameRequired = "Alert name is required.";

        /// <summary>Validation: the alert name is longer than JobAlertLimits.NameMaxLength.</summary>
        public const string JobAlertNameTooLong = "Alert name must be at most 100 characters.";

        /// <summary>Validation: the frequency is not Daily or Weekly.</summary>
        public const string JobAlertFrequencyInvalid = "Frequency must be Daily or Weekly.";

        /// <summary>Validation: the search is longer than JobAlertLimits.SearchMaxLength.</summary>
        public const string JobAlertSearchTooLong = "Keywords must be at most 100 characters.";

        /// <summary>Validation: more than JobAlertLimits.EmploymentTypeIdsMax employment types.</summary>
        public const string JobAlertEmploymentTypesTooMany = "Choose at most 6 employment types.";

        /// <summary>Validation: more than JobAlertLimits.WorkplaceTypeIdsMax workplace types.</summary>
        public const string JobAlertWorkplaceTypesTooMany = "Choose at most 3 workplace types.";

        /// <summary>Notice kind 10 (phase JP7, D7-10): {0} the hiring unit's name, {1} the job title.</summary>
        public static readonly CompositeFormat NoticeInvitation = CompositeFormat.Parse("{0} invited you to apply for {1}.");

        /// <summary>Every person a poster cannot reach (no such account, not a Job Seeker, a minor, Open to Work off, out of reach, blocking the unit; one answer,
        /// D7-8).</summary>
        public const string TalentProfileNotFound = "Profile not found.";

        /// <summary>Another unit's or another person's invitation, or an unknown id (404, D7-8).</summary>
        public const string InvitationNotFound = "Invitation not found.";

        /// <summary>TalentStatus.Invalid of the search (-3, 422): a place the poster may not choose, or an unknown filter id.</summary>
        public const string TalentFiltersInvalid = "Some filters are not valid. Check them and try again.";

        /// <summary>TalentStatus.Invalid of the invite (-3, 422): the note breaks a rule.</summary>
        public const string InvitationMessageInvalid = "The message must be plain text of at most 500 characters.";

        /// <summary>TalentStatus.CannotSeeJob (-5, 409, owner question Q7-1: an invitation never widens who can see a job).</summary>
        public const string InvitationCannotSeeJob = "This person cannot see this job. Change who can see it, then invite them.";

        /// <summary>TalentStatus.GroupLimitedJob (-15, 409, phase JP8 D8-11): a job shown only to chosen groups is never offered for an invitation.</summary>
        public const string InvitationGroupLimitedJob = "Jobs shown only to chosen groups cannot be used for invitations.";

        /// <summary>TalentStatus.AlreadyApplied (-6, 409).</summary>
        public const string InvitationAlreadyApplied = "This person has already applied for this job.";

        /// <summary>TalentStatus.AlreadyInvited (-7, 409): one invitation per job and person, ever.</summary>
        public const string InvitationAlreadyInvited = "This person has already been invited to this job.";

        /// <summary>TalentStatus.NotChangeable (-8, 409).</summary>
        public const string InvitationNotChangeable = "This invitation can no longer be changed.";

        /// <summary>TalentStatus.TooManyInvitations (-9, 429): InvitationLimits.PerPosterMax or PerUnitMax; also TalentStatus.PersonLimit (-12), so a unit cannot
        /// learn about other units' invitations.</summary>
        public const string InvitationsTooFast = "You are sending invitations too quickly. Try again later.";

        /// <summary>TalentStatus.TooManyProfiles (-10, 429): InvitationLimits.ProfileViewsMax.</summary>
        public const string TalentProfilesTooMany = "You have opened many profiles today. Try again tomorrow.";

        /// <summary>TalentStatus.TooManyUnitProfiles (-14, 429): InvitationLimits.ProfileViewsUnitMax, all the poster accounts of the unit together.</summary>
        public const string TalentUnitProfilesTooMany = "Your employer has reached its daily limit of opened profiles. Try again tomorrow.";

        /// <summary>TalentStatus.PersonUnitLimit (-11, 422): InvitationLimits.PerPersonUnitMax.</summary>
        public const string InvitationPersonUnitLimit = "You can invite this person to at most 3 jobs in 30 days.";

        /// <summary>TalentStatus.PageTooFar (-13, 422): a search page past InvitationLimits.SearchMaxRows rows.</summary>
        public const string TalentSearchTooDeep = "Only the first 1,000 results can be shown. Add a filter or keywords to narrow the search.";

        /// <summary>InviteToApply done.</summary>
        public const string InvitationSent = "Invitation sent.";

        /// <summary>WithdrawInvitation done.</summary>
        public const string InvitationWithdrawn = "Invitation withdrawn.";

        /// <summary>DeclineInvitation done without a block.</summary>
        public const string InvitationDeclined = "Invitation declined.";

        /// <summary>DeclineInvitation done with the block of the employer.</summary>
        public const string InvitationDeclinedBlocked = "Invitation declined. This employer cannot invite you again.";

        /// <summary>UnblockEmployer done.</summary>
        public const string EmployerUnblocked = "This employer can invite you again.";

        /// <summary>Validation: a place type without a place, a place without a type, or a type other than 1 to 3.</summary>
        public const string TalentPlaceInvalid = "Choose a place type and a place together.";

        /// <summary>Validation: more than InvitationLimits.SearchSkillsMax skills, an id twice or an id below 1.</summary>
        public const string TalentSkillsInvalid = "Choose at most 5 different skills.";

        /// <summary>Validation: more than InvitationLimits.SearchEmploymentTypesMax employment types, an id twice or an id below 1.</summary>
        public const string TalentEmploymentTypesInvalid = "Choose at most 6 different employment types.";

        /// <summary>Validation: more than InvitationLimits.SearchWorkplaceTypesMax workplace types, an id twice or an id below 1.</summary>
        public const string TalentWorkplaceTypesInvalid = "Choose at most 3 different workplace types.";

        /// <summary>Validation: the sort of Talent Search or Sent Invitations is not "1" to "3".</summary>
        public const string TalentSortInvalid = "Choose a sort from the list.";

        /// <summary>Validation: the person id is missing.</summary>
        public const string TalentPersonRequired = "Person is required.";

        /// <summary>Validation: the invitation id is missing.</summary>
        public const string InvitationIdRequired = "Invitation is required.";

        /// <summary>Validation: the Sent Invitations status is not 1 to 5.</summary>
        public const string InvitationStatusInvalid = "Choose a status from the list.";

        /// <summary>Validation: the employer of an unblock is not a kind of 1 to 3 with an id.</summary>
        public const string InvitationEmployerInvalid = "Employer is required.";
    }

    /// <summary>
    /// Log templates written by the JobPortal service.
    /// </summary>
    public static class JobPortalLogMessages
    {
        /// <summary>A CFR launch signed a person in.</summary>
        public const string LaunchSignedIn = "Job Portal launch signed in account {AccountId} ({AccountCount} accounts for the e-mail).";

        /// <summary>A CFR launch was refused.</summary>
        public const string LaunchRefused = "Job Portal launch refused with status {StatusCode}.";

        /// <summary>A CFR launch failed with an exception.</summary>
        public const string LaunchSignInFailed = "Job Portal launch sign-in failed.";

        /// <summary>A password sign-in signed a person in.</summary>
        public const string PasswordSignedIn = "Job Portal password sign-in signed in account {AccountId}.";

        /// <summary>A password sign-in was refused (the e-mail is never logged).</summary>
        public const string PasswordSignInRefused = "Job Portal password sign-in refused (outcome {Outcome}).";

        /// <summary>A password sign-in failed with an exception.</summary>
        public const string PasswordSignInFailed = "Job Portal password sign-in failed.";

        /// <summary>A forgot-password request failed with an exception.</summary>
        public const string ForgotPasswordFailed = "Job Portal forgot-password request failed.";

        /// <summary>PasswordReset:ResetUrl is not set: no reset link can be made.</summary>
        public const string PasswordResetUrlMissing = "PasswordReset:ResetUrl is not set; the Job Portal reset link was not sent.";

        /// <summary>Development only: the reset link, written to the log because mail is off (never in another environment).</summary>
        public const string PasswordResetLinkDevelopment = "Development: Job Portal reset link for user {UserId}: {ResetLink}";

        /// <summary>The mail service did not send the reset mail (mail switched off).</summary>
        public const string PasswordResetMailNotSent = "The Job Portal reset mail for user {UserId} was not sent (mail is switched off).";

        /// <summary>Sending the reset mail failed with an exception.</summary>
        public const string PasswordResetMailFailed = "Sending the Job Portal reset mail for user {UserId} failed.";

        /// <summary>A reset token was refused (the token is never logged).</summary>
        public const string ResetTokenRefused = "A Job Portal reset token was refused (unknown, used or expired).";

        /// <summary>A password reset failed with an exception.</summary>
        public const string ResetPasswordFailed = "Job Portal password reset failed.";

        /// <summary>Reading the session failed with an exception.</summary>
        public const string GetSessionFailed = "Reading the Job Portal session of account {AccountId} failed.";

        /// <summary>Reading the accounts of the e-mail failed with an exception.</summary>
        public const string GetAccountsFailed = "Reading the Job Portal accounts of account {AccountId} failed.";

        /// <summary>Switching the account failed with an exception.</summary>
        public const string ChooseAccountFailed = "Switching Job Portal account {AccountId} to account {ChosenAccountId} failed.";

        /// <summary>The poster access check failed with an exception.</summary>
        public const string AccessCheckFailed = "Checking the poster access of account {AccountId} failed.";

        /// <summary>A request of an account that is not a current Poster reached a poster action.</summary>
        public const string PosterAccessDenied = "Account {AccountId} with portal role {PortalRole} was refused a poster action.";

        /// <summary>Reading jobs or the job form failed with an exception.</summary>
        public const string JobReadFailed = "Reading the jobs of account {AccountId} failed (job {JobId}).";

        /// <summary>Reading the job form options or My Jobs failed with an exception.</summary>
        public const string JobListReadFailed = "Reading the jobs or the job form of account {AccountId} failed.";

        /// <summary>Changing a job failed with an exception.</summary>
        public const string JobWriteFailed = "Changing job {JobId} by account {AccountId} failed.";

        /// <summary>A stored file named by a job row is missing on disk.</summary>
        public const string JobFileMissing = "The stored file {FileName} of job {JobId} is missing.";

        /// <summary>Copying a stored file to a duplicated job failed; the copy stays without that file and the file written for it is removed.</summary>
        public const string JobFileCopyFailed = "Copying the stored file {FileName} to job {JobId} failed.";

        /// <summary>Reading or saving the employer profile failed with an exception.</summary>
        public const string EmployerFailed = "The employer profile of account {AccountId} failed.";

        /// <summary>The stored logo named by the employer row is missing on disk.</summary>
        public const string EmployerLogoMissing = "The stored logo {FileName} of the unit of account {AccountId} is missing.";

        /// <summary>Reading or saving the application form of a job failed with an exception.</summary>
        public const string JobFormFailed = "The application form of job {JobId} by account {AccountId} failed.";

        /// <summary>Reading the form template list failed with an exception.</summary>
        public const string FormTemplateListFailed = "Reading the form templates of account {AccountId} failed.";

        /// <summary>Reading, updating or deleting a form template failed with an exception.</summary>
        public const string FormTemplateFailed = "Form template {TemplateId} of account {AccountId} failed.";

        /// <summary>Saving a new form template failed with an exception.</summary>
        public const string FormTemplateSaveFailed = "Saving a new form template by account {AccountId} failed.";

        /// <summary>Reading or saving the audience of a job failed with an exception.</summary>
        public const string JobAudienceFailed = "The audience of job {JobId} by account {AccountId} failed.";

        /// <summary>Reading the place picker failed with an exception.</summary>
        public const string AudiencePlacesFailed = "Reading the audience places of account {AccountId} failed.";

        /// <summary>Reading the group picker failed with an exception (phase JP8).</summary>
        public const string AudienceGroupsFailed = "Reading the audience groups of account {AccountId} failed.";

        /// <summary>The seeker access check failed with an exception.</summary>
        public const string SeekerAccessCheckFailed = "Checking the seeker access of account {AccountId} failed.";

        /// <summary>A request of an account that is not a current Job Seeker reached a seeker action.</summary>
        public const string SeekerAccessDenied = "Account {AccountId} with portal role {PortalRole} was refused a seeker action.";

        /// <summary>Reading or saving My Profile failed with an exception.</summary>
        public const string ProfileFailed = "The profile of account {AccountId} failed.";

        /// <summary>Reading or changing My Résumés failed with an exception.</summary>
        public const string ResumeFailed = "The résumés of account {AccountId} failed (résumé {ResumeId}).";

        /// <summary>The stored file named by a résumé row is missing on disk.</summary>
        public const string ResumeFileMissing = "The stored file {FileName} of résumé {ResumeId} is missing.";

        /// <summary>The stored file of a deleted résumé could not be removed (the row is gone; the delete still answers success).</summary>
        public const string ResumeFileDeleteFailed = "The stored file {FileName} of deleted résumé {ResumeId} could not be removed.";

        /// <summary>Reading or saving Job Preferences failed with an exception.</summary>
        public const string PreferenceFailed = "The job preferences of account {AccountId} failed.";

        /// <summary>Find Jobs, the job page, the employer page or their files failed with an exception.</summary>
        public const string JobSearchFailed = "Find Jobs of account {AccountId} failed (job {JobId}).";

        /// <summary>The stored logo of an employer a seeker may see is missing on disk.</summary>
        public const string EmployerUnitLogoMissing = "The stored logo {FileName} of employer {UnitKind}/{UnitId} is missing.";

        /// <summary>Saved Jobs or Recently Viewed failed with an exception.</summary>
        public const string SavedJobFailed = "The saved jobs of account {AccountId} failed (job {JobId}).";

        /// <summary>Easy Apply, My Applications or Apply on the employer's website failed with an exception.</summary>
        public const string ApplicationFailed = "The applications of account {AccountId} failed (job or application {Id}).";

        /// <summary>The applicants, a status change, a note, the thread or an interview of the poster's side failed with an exception.</summary>
        public const string ApplicantFailed = "The applicants of account {AccountId} failed (job, application or interview {Id}).";

        /// <summary>A poster downloaded a file of an application (no personal data, D5-13).</summary>
        public const string ApplicantFileServed = "Account {AccountId} downloaded file {FileId} of application {ApplicationId}.";

        /// <summary>The stored file named by an application file row is missing on disk.</summary>
        public const string ApplicantFileMissing = "The stored file {FileName} of application {ApplicationId} is missing.";

        /// <summary>The profile snapshot of an application could not be read as JSON.</summary>
        public const string ApplicantSnapshotUnreadable = "The profile snapshot of application {ApplicationId} could not be read.";

        /// <summary>The notices of an account failed with an exception.</summary>
        public const string NoticeFailed = "The notices of account {AccountId} failed (notice {NoticeId}).";

        /// <summary>A job alert action failed with an exception (ids only, D6-12).</summary>
        public const string JobAlertFailed = "The job alerts of account {AccountId} failed (alert {AlertId}).";

        /// <summary>A Talent Search action failed with an exception (ids only: never a name, a search text or a note, D7-16).</summary>
        public const string TalentFailed = "Talent Search of account {AccountId} failed (person or invitation {Id}).";

        /// <summary>The profile JSON of a person of Talent Search could not be read (answered as an empty profile).</summary>
        public const string TalentProfileUnreadable = "The talent profile of account {SeekerId} could not be read.";

        /// <summary>An invitation action of a seeker failed with an exception (ids only).</summary>
        public const string InvitationFailed = "The invitations of account {AccountId} failed (invitation or employer {Id}).";

        /// <summary>A round of the background worker found the lease held by another instance (Information).</summary>
        public const string BackgroundRoundSkipped = "Job Portal background round skipped: the lease is held by another instance.";

        /// <summary>A round of the background worker lost its lease and stopped.</summary>
        public const string BackgroundLeaseLost = "Job Portal background round stopped: the lease was lost after {AlertBatches} alert batches.";

        /// <summary>The alerts of one account failed in a batch (the SQL error number, ids only); they are delayed and paused by the system after five failures.</summary>
        public const string BackgroundAlertAccountFailed = "Job Portal alert run failed for account {AccountId} (SQL error {ErrorNumber}); its alerts are delayed.";

        /// <summary>The alert counts of a round (Information).</summary>
        public const string BackgroundRoundAlerts = "Job Portal background round alerts: {AlertBatches} batches, {AlertsRun} alerts run, {AlertsFailed} failed, {JobsSent} jobs sent, {NoticesWritten} notices written, {NoticesRaised} raised.";

        /// <summary>The end of a round (Information).</summary>
        public const string BackgroundRoundDone = "Job Portal background round done: {MailsSent} mails sent, {MailsFailed} mails failed, {NoticesDeleted} notices deleted, {SentDeleted} sent rows deleted, {DurationMs} ms.";

        /// <summary>A round failed with an exception (the round ends; the host goes on).</summary>
        public const string BackgroundRoundFailed = "Job Portal background round failed after {DurationMs} ms.";

        /// <summary>The digest of one account could not be sent (not retried; the in-app notices stay).</summary>
        public const string NoticeMailFailed = "The notice digest of account {AccountId} could not be sent.";

        /// <summary>The mail step is switched on without a usable NoticeMail:AppUrl (empty, a placeholder or not an absolute http or https address).</summary>
        public const string NoticeMailNoAppUrl = "The notice digest is switched on but NoticeMail:AppUrl is not an absolute http or https address; no mail was sent.";
    }

    /// <summary>
    /// Texts of the mails Job Portal sends (the reset mail uses the shared MailContents templates; the notice digest of JP6 its own templates here).
    /// </summary>
    public static class JobPortalMailContents
    {
        /// <summary>The product named in the reset mail ("Reset Your Job Portal Password").</summary>
        public const string ProductName = "Job Portal";

        /// <summary>The subject of a digest of one notice (phase JP6, D6-13).</summary>
        public const string NoticeDigestSubjectOne = "You have 1 new notice in Job Portal.";

        /// <summary>The subject of a digest of several notices: {0} the count.</summary>
        public static readonly CompositeFormat NoticeDigestSubject = CompositeFormat.Parse("You have {0} new notices in Job Portal.");

        /// <summary>The HTML body of the digest: {0} the first name, {1} the subject line, {2} the list items, {3} the Job Portal address (all HTML-encoded).</summary>
        public static readonly CompositeFormat NoticeDigestBody = CompositeFormat.Parse("<p>Dear {0},</p><p>{1}</p><ul>{2}</ul><p><a href=\"{3}\">Open Job Portal</a> to see them.</p>");

        /// <summary>One notice of the digest: {0} the sentence (HTML-encoded).</summary>
        public static readonly CompositeFormat NoticeDigestItem = CompositeFormat.Parse("<li>{0}</li>");
    }
}
