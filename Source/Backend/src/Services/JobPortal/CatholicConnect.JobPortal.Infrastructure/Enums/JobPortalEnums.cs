namespace CatholicConnect.JobPortal.Infrastructure.Enums
{
    /// <summary>
    /// The role a Job Portal account plays, derived at sign-in from the source account and JobPortal.PosterRole (column JobPortal.Account.PortalRole;
    /// values fixed once stored).
    /// </summary>
    public enum JobPortalRole
    {
        /// <summary>No account (an anonymous request).</summary>
        None = 0,

        /// <summary>Sees the jobs aimed at them and applies.</summary>
        JobSeeker = 1,

        /// <summary>Posts jobs for a diocese.</summary>
        DiocesePoster = 2,

        /// <summary>Posts jobs for a parish.</summary>
        ParishPoster = 3,

        /// <summary>Posts jobs for an organization of the Donor and Event database.</summary>
        OrganizationPoster = 4
    }

    /// <summary>
    /// Where a Job Portal account comes from (column JobPortal.Account.SourceKind; values fixed once stored).
    /// </summary>
    public enum AccountSource
    {
        /// <summary>A sign-in row of dbo.UserDetails in optionccom_parish.</summary>
        ParishUser = 1,

        /// <summary>A parishioner of Parish.Member with no sign-in row.</summary>
        Parishioner = 2,

        /// <summary>A user of dbo.UserDetails in optionccom_ed (Donor and Event organizations).</summary>
        OrganizationUser = 3
    }

    /// <summary>
    /// The outcome code of a write action of JobPortal.usp_Job_Manage and usp_Employer_Manage (the Result column, script 691), of usp_JobForm_Manage and
    /// usp_FormTemplate_Manage (script 694) and of usp_JobAudience_Manage (script 696): a positive value is done (or the new id), a negative value is the refusal.
    /// </summary>
    public enum JobManageStatus
    {
        /// <summary>The job does not exist, is deleted or belongs to another unit.</summary>
        NotFound = -1,

        /// <summary>The account is not a current Poster (a Job Seeker, or a source account locked or changed since the sign-in).</summary>
        NotPoster = -2,

        /// <summary>The hiring unit is not the poster's unit or an active institution it sponsors.</summary>
        HiringNotAllowed = -3,

        /// <summary>The job is not in a state that allows the action.</summary>
        WrongState = -4,

        /// <summary>The closing date has passed, or is before the publish date.</summary>
        ClosingDatePassed = -5,

        /// <summary>A category or lookup id does not exist; for a form, the question set (or a template's name or modes) breaks a rule or names an id that is not the job's;
        /// for an audience (script 696), the place set breaks a rule or names a place that does not exist or that the poster may not choose.</summary>
        LookupInvalid = -6,

        /// <summary>The job's form is locked (an application arrived): an existing question was changed or removed, or a new question is required.</summary>
        FormLocked = -7,

        /// <summary>Another live form template of the unit has the name.</summary>
        NameTaken = -8,

        /// <summary>The job has no audience, so it cannot be published or reopened (usp_Job_Manage 6 and 8, script 696).</summary>
        AudienceMissing = -9,

        /// <summary>A stored place of the job's audience is no longer one the poster may choose, or no longer live, so the job cannot be published or reopened
        /// (usp_Job_Manage 6 and 8, script 697).</summary>
        AudienceNotAllowed = -10,

        /// <summary>A group of the audience is not one the poster may choose now (usp_JobAudience_Manage 2, save), or a stored group can no longer be chosen, so
        /// the job cannot be published or reopened (usp_Job_Manage 6 and 8; script 771, phase JP8 D8-4).</summary>
        AudienceGroupNotAllowed = -11,

        /// <summary>The job changed since its audience was read: the version sent with SaveJobAudience is not the job's current one, so a stale save is refused
        /// (usp_JobAudience_Manage 2, script 778).</summary>
        AudienceChanged = -12,

        /// <summary>Done.</summary>
        Done = 1
    }

    /// <summary>
    /// The kind of a place of a job's audience (column JobPortal.JobAudience.PlaceKind, script 696, decisions JP-D2 to JP-D4; values fixed once stored). The UI
    /// calls a vicariate a deanery.
    /// </summary>
    public enum AudienceKind
    {
        /// <summary>Everyone inside the ecosystem (PlaceId 0); never combined with another place.</summary>
        Everyone = 0,

        /// <summary>The people of a diocese (dbo.Diocese).</summary>
        Diocese = 1,

        /// <summary>The people of a vicariate, shown as a deanery (dbo.Vicariate).</summary>
        Vicariate = 2,

        /// <summary>The people of a parish (dbo.Parish).</summary>
        Parish = 3
    }

    /// <summary>
    /// The kind of a question of an application form (column JobPortal.JobQuestion.Kind and FormTemplateQuestion.Kind, script 694; values fixed once stored).
    /// </summary>
    public enum QuestionKind
    {
        /// <summary>One line of text.</summary>
        ShortText = 1,

        /// <summary>Several lines of text.</summary>
        LongText = 2,

        /// <summary>Yes or No: always the two options "Yes" then "No".</summary>
        YesNo = 3,

        /// <summary>One of 2 to 20 options.</summary>
        SingleChoice = 4,

        /// <summary>Any of 2 to 20 options.</summary>
        MultipleChoice = 5,

        /// <summary>A number.</summary>
        Number = 6,

        /// <summary>A date.</summary>
        Date = 7,

        /// <summary>An uploaded file.</summary>
        File = 8,

        /// <summary>A web link.</summary>
        Link = 9
    }

    /// <summary>
    /// The state of a job as the poster sees it, read from its status and dates by JobPortal.usp_Job_Manage (script 691; values fixed).
    /// </summary>
    public enum JobState
    {
        /// <summary>Not published.</summary>
        Draft = 1,

        /// <summary>Published with a publish date in the future.</summary>
        Scheduled = 2,

        /// <summary>Published and not closed.</summary>
        Open = 3,

        /// <summary>Closed by hand, or its closing date has passed.</summary>
        Closed = 4
    }

    /// <summary>
    /// How a seeker applies to a job (column JobPortal.Job.ApplyMethod, decision JP-D19; values fixed once stored).
    /// </summary>
    public enum ApplyMethod
    {
        /// <summary>With the job's application form in Job Portal (default).</summary>
        JobPortal = 1,

        /// <summary>On the employer's website, through an https link.</summary>
        ExternalLink = 2
    }

    /// <summary>
    /// The kind of a hiring unit (column JobPortal.Job.HiringKind; 1 to 3 are also the posting unit kinds of Job.OwnerKind and Employer.UnitKind; values fixed once stored).
    /// </summary>
    public enum HiringKind
    {
        /// <summary>A diocese (dbo.Diocese).</summary>
        Diocese = 1,

        /// <summary>A parish (dbo.Parish).</summary>
        Parish = 2,

        /// <summary>An organization of the Donor and Event database (optionccom_ed).</summary>
        Organization = 3,

        /// <summary>An institution sponsored by the posting diocese or parish (dbo.Institution, JP-Q3).</summary>
        Institution = 4
    }

    /// <summary>
    /// The outcome of the password check of the password sign-in (JobPortal.usp_Authentication_SignIn, script 699).
    /// </summary>
    public enum PasswordSignInOutcome
    {
        /// <summary>The e-mail is locked: too many wrong passwords within the window (also the answer of the failure that locks it).</summary>
        Locked = -1,

        /// <summary>A wrong password, an unknown e-mail, or a user that may not sign in; counted toward the lockout.</summary>
        Refused = 0,

        /// <summary>The password matches a live dbo.UserDetails row of the e-mail.</summary>
        Matched = 1
    }

    /// <summary>
    /// How a Job Portal session was opened (the SignInMethod claim of the token, security review of JP0b): a CFR launch proves the e-mail to the ecosystem and
    /// reaches every account of the e-mail; a password proves only the dbo.UserDetails user it belongs to and reaches only that user's account.
    /// </summary>
    public enum JobPortalSignInMethod
    {
        /// <summary>The CFR app hub launch (phase JP0): Choose Your Account offers every account of the e-mail.</summary>
        CfrLaunch = 1,

        /// <summary>The e-mail and the password of the parish site (phase JP0b): the session reaches only its own account.</summary>
        Password = 2
    }

    /// <summary>
    /// Result codes of the seeker procedures (phase JP3: JobPortal.usp_Profile_Manage, usp_Resume_Manage, usp_Preference_Manage, scripts 704 to 706). A positive
    /// value is done (1, or the new résumé id of usp_Resume_Manage 1).
    /// </summary>
    public enum SeekerStatus
    {
        /// <summary>The résumé does not exist or belongs to another account.</summary>
        NotFound = -1,

        /// <summary>The account is not a current Job Seeker (a Poster, an inactive account, or a source account changed since the sign-in).</summary>
        NotSeeker = -2,

        /// <summary>A value breaks a rule (a length, a limit, a malformed list, an entry twice, a date order).</summary>
        Invalid = -3,

        /// <summary>An id is unknown or not available now (a skill, a level, a badge, a type, a place that is not live).</summary>
        LookupInvalid = -4,

        /// <summary>The account already has the most résumés (ResumeLimits.ResumesMax).</summary>
        ResumeLimit = -5,

        /// <summary>Open to Work for an account that is not adult (D3-8).</summary>
        OpenToWorkAdultsOnly = -6,

        /// <summary>Done.</summary>
        Done = 1
    }

    /// <summary>
    /// The kinds of Verified badge of a profile (phase JP3, D3-3), computed live by JobPortal.fn_AccountBadge (script 704) and shown only when the seeker chooses.
    /// </summary>
    public enum ProfileBadgeKind
    {
        /// <summary>Parishioner of a parish (Parish.Member; the source id is the member).</summary>
        Parishioner = 1,

        /// <summary>A clergy role at a parish (dbo.Parish.PastorId or dbo.ParishClergy; the source id is the parish).</summary>
        ParishClergy = 2,

        /// <summary>The clergy, religious or staff role of the user (dbo.UserDetails.PrimaryRoleId; the source id is the user).</summary>
        Role = 3,

        /// <summary>Member of a ministry (Diocese.MinistryMember; the source id is the ministry).</summary>
        Ministry = 4,

        /// <summary>Member of a congregation (dbo.CongregationMember; the source id is the congregation).</summary>
        Congregation = 5,

        /// <summary>Staff of an institution (dbo.InstitutionStaff; the source id is the institution).</summary>
        Institution = 6,

        /// <summary>User of an organization of the Donor and Event database (the source id is the organization).</summary>
        Organization = 7
    }

    /// <summary>
    /// Result codes of the find-and-apply procedures (phase JP4: JobPortal.usp_SavedJob_Manage, usp_Application_Manage, usp_ExternalApply_Manage, scripts 710 to
    /// 712). A positive value is done (1, or the new application id of usp_Application_Manage 1). A separate enum from SeekerStatus, whose switches list every member.
    /// </summary>
    public enum SeekerJobStatus
    {
        /// <summary>The job is not one the seeker may see now (does not exist, not Open, deleted, outside the audience, or the wrong apply method), or the
        /// application is not the seeker's.</summary>
        NotFound = -1,
        /// <summary>The account is not a current Job Seeker.</summary>
        NotSeeker = -2,
        /// <summary>An answer, the cover letter or a file breaks a rule of the job's form.</summary>
        AnswersInvalid = -3,
        /// <summary>The job requires a résumé and none was sent.</summary>
        ResumeRequired = -4,
        /// <summary>The job requires a cover letter and none was sent.</summary>
        CoverLetterRequired = -5,
        /// <summary>The seeker has an application to the job already (also a withdrawn one).</summary>
        AlreadyApplied = -6,
        /// <summary>The application is no longer Applied or Shortlisted, so it cannot be withdrawn.</summary>
        NotWithdrawable = -7,
        /// <summary>The account keeps the most saved jobs already (SavedJobLimits.SavedMax).</summary>
        SavedLimit = -8,
        /// <summary>"I applied" on a job whose employer's link the seeker never opened.</summary>
        NotClicked = -9,
        /// <summary>Done.</summary>
        Done = 1
    }

    /// <summary>
    /// The status of an application (column JobPortal.Application.Status and ApplicationHistory.Status, script 708, PHASE.md D4-12; values fixed once stored).
    /// </summary>
    public enum ApplicationStatus
    {
        /// <summary>Sent by the seeker.</summary>
        Applied = 1,
        /// <summary>Shortlisted by the poster (phase JP5).</summary>
        Shortlisted = 2,
        /// <summary>Selected by the poster (phase JP5).</summary>
        Selected = 3,
        /// <summary>Not selected by the poster (phase JP5).</summary>
        NotSelected = 4,
        /// <summary>Withdrawn by the seeker.</summary>
        Withdrawn = 5
    }

    /// <summary>
    /// The kind of a stored file of an application (column JobPortal.ApplicationFile.Kind, script 708; values fixed once stored).
    /// </summary>
    public enum ApplicationFileKind
    {
        /// <summary>The copy of the résumé sent with the application.</summary>
        Resume = 1,
        /// <summary>The file answer of a File question.</summary>
        Answer = 2
    }

    /// <summary>
    /// Result codes of the hiring procedures (phase JP5: JobPortal.usp_Applicant_Manage, usp_ApplicationMessage_Manage, usp_Interview_Manage, usp_Notice_Manage,
    /// scripts 719 to 722 and 724). A positive value is done (1, or the new id of an insert). Its own enum, so every switch lists only the codes of this feature.
    /// </summary>
    public enum HiringStatus
    {
        /// <summary>The application, job, file, interview or notice is out of reach (does not exist or is not of the unit or the account).</summary>
        NotFound = -1,
        /// <summary>The account is not a current Poster, Job Seeker or account for the action.</summary>
        NotAllowed = -2,
        /// <summary>A value breaks a rule (note, body, interview fields, answer).</summary>
        Invalid = -3,
        /// <summary>The application is no longer in the status the poster saw (expectedStatus).</summary>
        Changed = -4,
        /// <summary>The status change is not allowed, or the application is not Shortlisted for an interview.</summary>
        NotAllowedChange = -5,
        /// <summary>The application was withdrawn.</summary>
        Withdrawn = -6,
        /// <summary>An interview proposal is already waiting for an answer.</summary>
        AlreadyProposed = -7,
        /// <summary>The interview can no longer be answered or cancelled.</summary>
        InterviewClosed = -8,
        /// <summary>The message rate was reached.</summary>
        TooManyMessages = -9,
        /// <summary>The seeker must wait for a reply before more messages.</summary>
        WaitForReply = -10,
        /// <summary>A limit was reached (200 notes, 20 interviews).</summary>
        LimitReached = -11,
        /// <summary>Done.</summary>
        Done = 1
    }

    /// <summary>
    /// The status of an interview (column JobPortal.Interview.Status, script 718; values fixed once stored).
    /// </summary>
    public enum InterviewStatus
    {
        /// <summary>Proposed by the poster, waiting for the seeker.</summary>
        Proposed = 1,
        /// <summary>Accepted by the seeker.</summary>
        Accepted = 2,
        /// <summary>The seeker asked for another time.</summary>
        AnotherTimeAsked = 3,
        /// <summary>Cancelled (by the poster, a final status change or the seeker's withdraw).</summary>
        Cancelled = 4
    }

    /// <summary>
    /// How an interview takes place (column JobPortal.Interview.Mode, script 718; values fixed once stored).
    /// </summary>
    public enum InterviewMode
    {
        /// <summary>In person, at a place.</summary>
        InPerson = 1,
        /// <summary>Online, with a meeting link.</summary>
        Online = 2,
        /// <summary>By phone.</summary>
        Phone = 3
    }

    /// <summary>
    /// The kind of an in-app notice (column JobPortal.Notice.Kind, script 718, PHASE.md D5-11; values fixed once stored; kind 9 added by JP6, script 727).
    /// </summary>
    public enum NoticeKind
    {
        /// <summary>New applications for a job (poster).</summary>
        NewApplication = 1,
        /// <summary>An application was withdrawn (poster).</summary>
        ApplicationWithdrawn = 2,
        /// <summary>The status of the application changed (seeker).</summary>
        StatusChanged = 3,
        /// <summary>New messages on an application (both).</summary>
        NewMessage = 4,
        /// <summary>An interview was proposed (seeker).</summary>
        InterviewProposed = 5,
        /// <summary>An interview was accepted (poster).</summary>
        InterviewAccepted = 6,
        /// <summary>The seeker asked for another interview time (poster).</summary>
        AnotherTimeAsked = 7,
        /// <summary>An interview was cancelled (seeker).</summary>
        InterviewCancelled = 8,
        /// <summary>New jobs for a job alert (seeker, phase JP6 D6-7); the target is the Alert Jobs page of Notice.JobAlertId.</summary>
        NewAlertJobs = 9,
        /// <summary>An invitation to apply for Notice.JobId (seeker, phase JP7 D7-10); the target is My Invitations.</summary>
        InvitationToApply = 10
    }

    /// <summary>
    /// The side that wrote a message (column JobPortal.ApplicationMessage.SenderSide, script 718; values fixed once stored).
    /// </summary>
    public enum MessageSide
    {
        /// <summary>The employer (a poster of the unit).</summary>
        Employer = 1,
        /// <summary>The applicant (the seeker).</summary>
        Applicant = 2
    }

    /// <summary>
    /// Result codes of the job alert procedures (phase JP6: JobPortal.usp_JobAlert_Manage, script 728, and usp_AlertRun_Manage, scripts 729, 732, 736 and 737). A positive
    /// value is done (1, or the new id of an insert). Its own enum, so every switch lists only the codes of this feature.
    /// </summary>
    public enum AlertStatus
    {
        /// <summary>The alert does not exist or is another account's.</summary>
        NotFound = -1,
        /// <summary>The account is not a current Job Seeker.</summary>
        NotSeeker = -2,
        /// <summary>A filter or value is not valid (a lookup id that does not exist, a malformed list, a blank name).</summary>
        FilterInvalid = -3,
        /// <summary>The account already has an alert with this name.</summary>
        NameTaken = -7,
        /// <summary>The account has the most alerts it may have (JobAlertLimits.AlertsMax).</summary>
        LimitReached = -8,
        /// <summary>The lease of the background worker is held by another instance.</summary>
        LeaseHeld = -12,
        /// <summary>Done.</summary>
        Done = 1
    }

    /// <summary>
    /// How often a job alert runs (column JobPortal.JobAlert.Frequency, script 727; values fixed once stored).
    /// </summary>
    public enum AlertFrequency
    {
        /// <summary>Every 24 hours.</summary>
        Daily = 1,
        /// <summary>Every 7 days.</summary>
        Weekly = 2
    }

    /// <summary>
    /// Why the place of a job counts on Jobs for You (the PlaceMatch column of usp_JobForYou_Manage, script 730, PHASE.md D6-11; the "place" of the reasons).
    /// </summary>
    public enum PlaceMatch
    {
        /// <summary>The audience says nothing about the seeker's places (Everyone, or another place).</summary>
        None = 0,
        /// <summary>The audience names the seeker's own parish.</summary>
        OwnParish = 1,
        /// <summary>The audience names the seeker's own deanery (vicariate).</summary>
        OwnDeanery = 2,
        /// <summary>The audience names the seeker's own diocese.</summary>
        OwnDiocese = 3,
        /// <summary>An audience place overlaps a Place I Would Work of the seeker.</summary>
        PlaceYouWouldWork = 4
    }
    /// <summary>
    /// Result codes of the Talent Search and invitation procedures (phase JP7: JobPortal.usp_TalentSearch_Manage, script 751, and usp_Invitation_Manage, script
    /// 752, PHASE.md D7-14). A positive value is done (1, or the new id of an invitation). Its own enum, so every switch lists only the codes of this feature.
    /// </summary>
    public enum TalentStatus
    {
        /// <summary>The person is not reachable (one answer for every case, D7-8), or the invitation is not of the unit or the person.</summary>
        NotFound = -1,
        /// <summary>The account is not a current Poster or Job Seeker for the action.</summary>
        NotAllowed = -2,
        /// <summary>A value breaks a rule (a place the poster may not choose, an unknown filter id, a note with control characters).</summary>
        Invalid = -3,
        /// <summary>The job is not an Open job of the poster's unit.</summary>
        JobNotFound = -4,
        /// <summary>The person cannot see the job now (an invitation never widens who can see a job, Q7-1).</summary>
        CannotSeeJob = -5,
        /// <summary>The person already applied to the job.</summary>
        AlreadyApplied = -6,
        /// <summary>The person was already invited to the job (one invitation per job and person, ever).</summary>
        AlreadyInvited = -7,
        /// <summary>The invitation is no longer Pending, or the person applied.</summary>
        NotChangeable = -8,
        /// <summary>The poster or the unit sent the most invitations of the rate window.</summary>
        TooManyInvitations = -9,
        /// <summary>The poster opened the most different profiles of the window.</summary>
        TooManyProfiles = -10,
        /// <summary>The unit sent the person the most invitations of the window.</summary>
        PersonUnitLimit = -11,
        /// <summary>The person received the most invitations of the window from all units (answered like TooManyInvitations, so a unit learns nothing about
        /// other units' invitations).</summary>
        PersonLimit = -12,
        /// <summary>A search page would reach past InvitationLimits.SearchMaxRows rows (the scraping guard, script 759).</summary>
        PageTooFar = -13,
        /// <summary>The poster's unit (all its poster accounts together) opened the most different profiles of the window (InvitationLimits.ProfileViewsUnitMax,
        /// script 762).</summary>
        TooManyUnitProfiles = -14,
        /// <summary>The job is shown only to chosen groups, so it cannot be used for an invitation (usp_Invitation_Manage 1, script 774, phase JP8 D8-11; decided
        /// from the job alone, before the person's visibility, so the answer tells nothing about the person's groups).</summary>
        GroupLimitedJob = -15,
        /// <summary>Done.</summary>
        Done = 1
    }

    /// <summary>
    /// Why a person is in reach of the poster's unit (the Reach column of JobPortal.fn_TalentReach, script 750, PHASE.md D7-2).
    /// </summary>
    public enum TalentReach
    {
        /// <summary>The person's home place is in the reach.</summary>
        LivesHere = 1,
        /// <summary>Only a Place I Would Work of the person is in the reach.</summary>
        WouldWorkHere = 2
    }

    /// <summary>
    /// The stored status of an invitation (column JobPortal.Invitation.Status, script 750; values fixed once stored).
    /// </summary>
    public enum InvitationStatus
    {
        /// <summary>Sent, not answered.</summary>
        Pending = 1,
        /// <summary>The person answered Not Interested.</summary>
        NotInterested = 2,
        /// <summary>Withdrawn by a poster of the unit.</summary>
        Withdrawn = 3
    }

    /// <summary>
    /// The status of an invitation as the lists show it (computed at read time by usp_TalentSearch_Manage 3 and usp_Invitation_Manage 5 and 6, D7-6).
    /// </summary>
    public enum InvitationShownStatus
    {
        /// <summary>Pending and the job is Open.</summary>
        Pending = 1,
        /// <summary>The person applied (an application, or "I applied" on the employer's website).</summary>
        Applied = 2,
        /// <summary>The person answered Not Interested.</summary>
        NotInterested = 3,
        /// <summary>Withdrawn by the unit (never shown to the person).</summary>
        Withdrawn = 4,
        /// <summary>Pending and the job is no longer Open.</summary>
        Closed = 5
    }

    /// <summary>
    /// Why a job of the invite form can or cannot be chosen (the Reason column of usp_Invitation_Manage 4, script 752).
    /// </summary>
    public enum InviteJobReason
    {
        /// <summary>The job can be chosen.</summary>
        CanInvite = 0,
        /// <summary>The person was already invited to the job.</summary>
        AlreadyInvited = 1,
        /// <summary>The person already applied to the job.</summary>
        AlreadyApplied = 2,
        /// <summary>The person cannot see the job.</summary>
        CannotSeeJob = 3,
        /// <summary>The job is shown only to chosen groups and cannot be used for an invitation (script 774, phase JP8 D8-11): the same answer for every person.</summary>
        GroupLimited = 4
    }
}
