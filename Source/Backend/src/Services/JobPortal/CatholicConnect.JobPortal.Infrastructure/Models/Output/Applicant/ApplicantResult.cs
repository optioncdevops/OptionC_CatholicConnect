namespace CatholicConnect.JobPortal.Infrastructure.Models.Output.Applicant
{
    /// <summary>
    /// The count of one status of a job's applications (usp_Applicant_Manage 3): the status tabs of the Applicants page.
    /// </summary>
    public class ApplicantStatusCountResult
    {
        /// <summary>Gets or sets the status (ApplicationStatus 1 to 5).</summary>
        public int Status { get; set; }

        /// <summary>Gets or sets the number of applications in that status.</summary>
        public int Count { get; set; }
    }

    /// <summary>
    /// The answer of ApplicantController.GetApplicantCounts (usp_Applicant_Manage 3): the job title, its state, the openings and the count per status.
    /// </summary>
    public class ApplicantCountsResult
    {
        /// <summary>Gets or sets the job id.</summary>
        public int JobId { get; set; }

        /// <summary>Gets or sets the job title.</summary>
        public string JobTitle { get; set; } = string.Empty;

        /// <summary>Gets or sets the state (JobState: 1 Draft, 2 Scheduled, 3 Open, 4 Closed).</summary>
        public int State { get; set; }

        /// <summary>Gets or sets the openings of the job.</summary>
        public int Openings { get; set; }

        /// <summary>Gets or sets the count of each status, 1 to 5.</summary>
        public List<ApplicantStatusCountResult> Counts { get; set; } = [];
    }

    /// <summary>
    /// The columns the applicants list and the applicant details share (PHASE.md D5-3, D5-4).
    /// </summary>
    public class ApplicantBaseResult
    {
        /// <summary>Gets or sets the application id.</summary>
        public int ApplicationId { get; set; }

        /// <summary>Gets or sets the applicant's name as sent (the snapshot).</summary>
        public string ApplicantName { get; set; } = string.Empty;

        /// <summary>Gets or sets the status (ApplicationStatus).</summary>
        public int Status { get; set; }

        /// <summary>Gets or sets a value indicating whether an answer chose a screen-out option (false for a withdrawn application).</summary>
        public bool IsNotQualified { get; set; }

        /// <summary>Gets or sets a value indicating whether the applicant is under 18 (read live, JP-D16).</summary>
        public bool IsUnderAge { get; set; }

        /// <summary>Gets or sets when the seeker applied (UTC).</summary>
        public DateTime AppliedAt { get; set; }

        /// <summary>Gets or sets the applicant's messages not read yet by the posting unit (0 for a withdrawn row of the list).</summary>
        public int UnreadMessages { get; set; }
    }

    /// <summary>
    /// One row of the applicants list (ApplicantController.GetApplicants, usp_Applicant_Manage 5). A withdrawn row shows the name and the times only (D5-15).
    /// </summary>
    public class ApplicantRowResult: ApplicantBaseResult
    {
        /// <summary>Gets or sets the headline as sent, or null (always null when withdrawn).</summary>
        public string? Headline { get; set; }

        /// <summary>Gets or sets a value indicating whether a poster of the unit opened the application.</summary>
        public bool IsViewed { get; set; }

        /// <summary>Gets or sets the start of the next Proposed or Accepted interview (UTC), or null.</summary>
        public DateTime? NextInterviewAt { get; set; }

        /// <summary>Gets or sets when a withdrawn application was withdrawn (UTC), or null for the others.</summary>
        public DateTime? StatusChangedAt { get; set; }

        /// <summary>Gets or sets the withdrawal time as the procedure names it (WithdrawnAt); read into StatusChangedAt, never answered.</summary>
        [JsonIgnore]
        public DateTime? WithdrawnAt { get => StatusChangedAt; set => StatusChangedAt = value; }
    }

    /// <summary>
    /// A stored file of an application named on the applicant details: the id for the download and the name shown.
    /// </summary>
    public class ApplicantFileRefResult
    {
        /// <summary>Gets or sets the file id (the download takes it with the application id).</summary>
        public int FileId { get; set; }

        /// <summary>Gets or sets the name shown.</summary>
        public string DisplayName { get; set; } = string.Empty;
    }

    /// <summary>
    /// A stored file of an application with its type: the base of the résumé shown on the details and of the file row the download reads.
    /// </summary>
    public class ApplicantFileTypeResult: ApplicantFileRefResult
    {
        /// <summary>Gets or sets the type ("pdf", "doc" or "docx").</summary>
        public string FileType { get; set; } = string.Empty;
    }

    /// <summary>
    /// The résumé sent with an application (usp_Applicant_Manage 4).
    /// </summary>
    public class ApplicantResumeResult: ApplicantFileTypeResult
    {
        /// <summary>Gets or sets the size in bytes.</summary>
        public int SizeBytes { get; set; }
    }

    /// <summary>
    /// One chosen option of an answer with its screen-out mark (usp_Applicant_Manage 4; the poster sees the marks, the seeker never).
    /// </summary>
    public class ApplicantOptionResult
    {
        /// <summary>Gets or sets the question the option answers; used to group the options, never answered.</summary>
        [JsonIgnore]
        public int QuestionId { get; set; }

        /// <summary>Gets or sets the option text.</summary>
        public string Text { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether the option is a screen-out option.</summary>
        public bool IsScreenOut { get; set; }
    }

    /// <summary>
    /// One answer of an application as the poster sees it (usp_Applicant_Manage 4).
    /// </summary>
    public class ApplicantAnswerResult
    {
        /// <summary>Gets or sets the question id.</summary>
        public int QuestionId { get; set; }

        /// <summary>Gets or sets the question text.</summary>
        public string QuestionText { get; set; } = string.Empty;

        /// <summary>Gets or sets the kind (QuestionKind).</summary>
        public int Kind { get; set; }

        /// <summary>Gets or sets the value as text, or null.</summary>
        public string? Value { get; set; }

        /// <summary>Gets or sets the chosen options with their screen-out marks.</summary>
        public List<ApplicantOptionResult> Options { get; set; } = [];

        /// <summary>Gets or sets the file of a File answer, or null.</summary>
        public ApplicantFileRefResult? File { get; set; }

        /// <summary>Gets or sets the file id as the procedure answers it; read into File, never answered.</summary>
        [JsonIgnore]
        public int? FileId { get; set; }

        /// <summary>Gets or sets the file name shown as the procedure answers it; read into File, never answered.</summary>
        [JsonIgnore]
        public string? FileDisplayName { get; set; }
    }

    /// <summary>
    /// One status change of an application as the poster sees it (usp_Applicant_Manage 4): the status and time, who changed it and the note written with it.
    /// </summary>
    public class ApplicantHistoryResult: ApplicationHistoryResult
    {
        /// <summary>Gets or sets the name of the account that changed it (the seeker for Applied and Withdrawn), or null.</summary>
        public string? ByName { get; set; }

        /// <summary>Gets or sets the note written with the change, or null.</summary>
        public string? Note { get; set; }
    }

    /// <summary>
    /// One private note of the posting unit (usp_Applicant_Manage 4, D5-7; never shown to the seeker).
    /// </summary>
    public class ApplicantNoteResult
    {
        /// <summary>Gets or sets the note id.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the text.</summary>
        public string Note { get; set; } = string.Empty;

        /// <summary>Gets or sets the name of the poster who wrote it.</summary>
        public string? ByName { get; set; }

        /// <summary>Gets or sets when it was written (UTC).</summary>
        public DateTime At { get; set; }
    }

    /// <summary>
    /// One experience of the profile snapshot.
    /// </summary>
    public class SnapshotExperienceResult
    {
        /// <summary>Gets or sets the title.</summary>
        public string? Title { get; set; }

        /// <summary>Gets or sets the organization.</summary>
        public string? Organization { get; set; }

        /// <summary>Gets or sets the place.</summary>
        public string? Location { get; set; }

        /// <summary>Gets or sets the first month (yyyy-MM-dd).</summary>
        public string? StartMonth { get; set; }

        /// <summary>Gets or sets the last month (yyyy-MM-dd), or null while current.</summary>
        public string? EndMonth { get; set; }

        /// <summary>Gets or sets the description.</summary>
        public string? Description { get; set; }
    }

    /// <summary>
    /// One education entry of the profile snapshot.
    /// </summary>
    public class SnapshotEducationResult
    {
        /// <summary>Gets or sets the school.</summary>
        public string? School { get; set; }

        /// <summary>Gets or sets the qualification.</summary>
        public string? Qualification { get; set; }

        /// <summary>Gets or sets the field of study.</summary>
        public string? Field { get; set; }

        /// <summary>Gets or sets the education level name.</summary>
        public string? EducationLevel { get; set; }

        /// <summary>Gets or sets the first year.</summary>
        public int? StartYear { get; set; }

        /// <summary>Gets or sets the last year.</summary>
        public int? EndYear { get; set; }
    }

    /// <summary>
    /// One certification of the profile snapshot.
    /// </summary>
    public class SnapshotCertificationResult
    {
        /// <summary>Gets or sets the name.</summary>
        public string? Name { get; set; }

        /// <summary>Gets or sets the issuer.</summary>
        public string? Issuer { get; set; }

        /// <summary>Gets or sets the month issued (yyyy-MM-dd).</summary>
        public string? IssuedMonth { get; set; }

        /// <summary>Gets or sets the month it expires (yyyy-MM-dd), or null.</summary>
        public string? ExpiresMonth { get; set; }

        /// <summary>Gets or sets the link (shown as text).</summary>
        public string? Link { get; set; }

        /// <summary>Gets or sets the description.</summary>
        public string? Description { get; set; }
    }

    /// <summary>
    /// A named entry of the profile snapshot (a skill).
    /// </summary>
    public class SnapshotNameResult
    {
        /// <summary>Gets or sets the name.</summary>
        public string? Name { get; set; }
    }

    /// <summary>
    /// One language of the profile snapshot.
    /// </summary>
    public class SnapshotLanguageResult: SnapshotNameResult
    {
        /// <summary>Gets or sets the level name.</summary>
        public string? Level { get; set; }
    }

    /// <summary>
    /// One badge the seeker chose to show in the profile snapshot.
    /// </summary>
    public class SnapshotBadgeResult
    {
        /// <summary>Gets or sets the kind (ProfileBadgeKind).</summary>
        public int Kind { get; set; }

        /// <summary>Gets or sets the label.</summary>
        public string? Label { get; set; }
    }

    /// <summary>
    /// The keys of a profile shown to a poster without the e-mail: the base of the snapshot of an application (ApplicantProfileResult) and the live profile of
    /// Talent Search (phase JP7, PHASE.md D7-5: the same keys as the snapshot of script 723, minus Email, so one view shows both).
    /// </summary>
    public class SnapshotProfileResult
    {
        /// <summary>Gets or sets the first name.</summary>
        public string? FirstName { get; set; }

        /// <summary>Gets or sets the last name.</summary>
        public string? LastName { get; set; }

        /// <summary>Gets or sets the diocese name.</summary>
        public string? DioceseName { get; set; }

        /// <summary>Gets or sets the vicariate name.</summary>
        public string? VicariateName { get; set; }

        /// <summary>Gets or sets the parish name.</summary>
        public string? ParishName { get; set; }

        /// <summary>Gets or sets the organization name.</summary>
        public string? OrganizationName { get; set; }

        /// <summary>Gets or sets the headline.</summary>
        public string? Headline { get; set; }

        /// <summary>Gets or sets the about text.</summary>
        public string? About { get; set; }

        /// <summary>Gets or sets the experiences.</summary>
        public List<SnapshotExperienceResult> Experiences { get; set; } = [];

        /// <summary>Gets or sets the education.</summary>
        public List<SnapshotEducationResult> Education { get; set; } = [];

        /// <summary>Gets or sets the certifications.</summary>
        public List<SnapshotCertificationResult> Certifications { get; set; } = [];

        /// <summary>Gets or sets the skills.</summary>
        public List<SnapshotNameResult> Skills { get; set; } = [];

        /// <summary>Gets or sets the languages.</summary>
        public List<SnapshotLanguageResult> Languages { get; set; } = [];

        /// <summary>Gets or sets the badges shown.</summary>
        public List<SnapshotBadgeResult> Badges { get; set; } = [];
    }

    /// <summary>
    /// The profile snapshot of an application as it was sent (PHASE.md D5-4, JP-D13; the live profile is never shown), read from the JSON the apply stored: the
    /// keys of SnapshotProfileResult and the e-mail.
    /// </summary>
    public class ApplicantProfileResult: SnapshotProfileResult
    {
        /// <summary>Gets or sets the e-mail (D4-13).</summary>
        public string? Email { get; set; }
    }

    /// <summary>
    /// The applicant details (ApplicantController.GetApplicant, usp_Applicant_Manage 4, PHASE.md D5-4, D5-15). For a withdrawn application the profile, the
    /// cover letter and the résumé are null and the answers empty.
    /// </summary>
    public class ApplicantResult: ApplicantBaseResult
    {
        /// <summary>Gets or sets the job id.</summary>
        public int JobId { get; set; }

        /// <summary>Gets or sets the job title.</summary>
        public string JobTitle { get; set; } = string.Empty;

        /// <summary>Gets or sets when a poster of the unit first opened it (UTC), or null.</summary>
        public DateTime? FirstViewedAt { get; set; }

        /// <summary>Gets or sets when it was withdrawn (UTC), or null.</summary>
        public DateTime? WithdrawnAt { get; set; }

        /// <summary>Gets or sets the snapshot JSON as stored; read into Profile by the service, never answered.</summary>
        [JsonIgnore]
        public string? ProfileSnapshot { get; set; }

        /// <summary>Gets or sets the profile as sent, or null (withdrawn).</summary>
        public ApplicantProfileResult? Profile { get; set; }

        /// <summary>Gets or sets the cover letter, or null.</summary>
        public string? CoverLetter { get; set; }

        /// <summary>Gets or sets the résumé sent, or null.</summary>
        public ApplicantResumeResult? Resume { get; set; }

        /// <summary>Gets or sets the answers in the order of the questions.</summary>
        public List<ApplicantAnswerResult> Answers { get; set; } = [];

        /// <summary>Gets or sets the status changes, oldest first.</summary>
        public List<ApplicantHistoryResult> History { get; set; } = [];

        /// <summary>Gets or sets the notes of the unit, newest first.</summary>
        public List<ApplicantNoteResult> Notes { get; set; } = [];

        /// <summary>Gets or sets the interviews, oldest first.</summary>
        public List<PosterInterviewResult> Interviews { get; set; } = [];

        /// <summary>Gets or sets the statuses the poster may set now (worked out by the service from Status, D5-5).</summary>
        public List<int> AllowedStatuses { get; set; } = [];

        /// <summary>Gets or sets a value indicating whether messages may be sent (not withdrawn).</summary>
        public bool CanMessage { get; set; }

        /// <summary>Gets or sets a value indicating whether an interview may be proposed (Shortlisted and none waiting).</summary>
        public bool CanProposeInterview { get; set; }
    }

    /// <summary>
    /// A stored file of an applicant as usp_Applicant_Manage 6 answers it; only the service reads it (the stored name never leaves the API).
    /// </summary>
    public class ApplicantFileResult: ApplicantFileTypeResult
    {
        /// <summary>Gets or sets the server-chosen stored name.</summary>
        public string FileName { get; set; } = string.Empty;

        /// <summary>Gets or sets the kind (ApplicationFileKind: 1 the résumé, 2 a file answer).</summary>
        public int Kind { get; set; }
    }
}
