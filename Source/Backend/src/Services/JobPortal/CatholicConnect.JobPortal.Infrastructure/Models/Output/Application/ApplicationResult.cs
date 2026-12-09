namespace CatholicConnect.JobPortal.Infrastructure.Models.Output.Application
{
    /// <summary>
    /// The job named on the apply form, the application detail and a My Applications row: the job id, its title and the hiring name.
    /// </summary>
    public class ApplicationJobResult
    {
        /// <summary>Gets or sets the job id.</summary>
        public int JobId { get; set; }

        /// <summary>Gets or sets the job title.</summary>
        public string JobTitle { get; set; } = string.Empty;

        /// <summary>Gets or sets the name of the hiring unit.</summary>
        public string HiringName { get; set; } = string.Empty;
    }

    /// <summary>
    /// One option of a question of the apply form (usp_Application_Manage 3); the screen-out mark is never answered.
    /// </summary>
    public class ApplyOptionResult
    {
        /// <summary>Gets or sets the question the option belongs to; used to group the options, never answered.</summary>
        [JsonIgnore]
        public int QuestionId { get; set; }

        /// <summary>Gets or sets the option id.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the option text.</summary>
        public string Text { get; set; } = string.Empty;
    }

    /// <summary>
    /// One question of the apply form (usp_Application_Manage 3) with its options, in order.
    /// </summary>
    public class ApplyQuestionResult
    {
        /// <summary>Gets or sets the question id.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the kind (QuestionKind).</summary>
        public int Kind { get; set; }

        /// <summary>Gets or sets the question text.</summary>
        public string Text { get; set; } = string.Empty;

        /// <summary>Gets or sets the help text, or null.</summary>
        public string? HelpText { get; set; }

        /// <summary>Gets or sets a value indicating whether an answer is required.</summary>
        public bool IsRequired { get; set; }

        /// <summary>Gets or sets the options of a choice question (empty for the others).</summary>
        public List<ApplyOptionResult> Options { get; set; } = [];
    }

    /// <summary>
    /// The apply form of a job (ApplicationController.GetApplyForm, PHASE.md D4-8, usp_Application_Manage 3): the job, the modes, the questions, the seeker's
    /// résumés, the profile completeness and whether the seeker applied already.
    /// </summary>
    public class ApplyFormResult: ApplicationJobResult
    {
        /// <summary>Gets or sets the job title as the procedure names it (Title); read into JobTitle, never answered.</summary>
        [JsonIgnore]
        public string Title { get => JobTitle; set => JobTitle = value; }

        /// <summary>Gets or sets the résumé mode (1 Required, 2 Optional, 3 Hidden).</summary>
        public int ResumeMode { get; set; }

        /// <summary>Gets or sets the cover letter mode (1 Required, 2 Optional, 3 Hidden).</summary>
        public int CoverLetterMode { get; set; }

        /// <summary>Gets or sets the questions in order.</summary>
        public List<ApplyQuestionResult> Questions { get; set; } = [];

        /// <summary>Gets or sets the seeker's résumés (the My Résumés list).</summary>
        public List<ResumeResult> Resumes { get; set; } = [];

        /// <summary>Gets or sets the profile completeness (worked out by the service from CompletenessItems).</summary>
        public ProfileCompletenessResult Completeness { get; set; } = new();

        /// <summary>Gets or sets the completeness items as the procedure reports them; only the service reads them.</summary>
        [JsonIgnore]
        public List<CompletenessItemResult> CompletenessItems { get; set; } = [];

        /// <summary>Gets or sets a value indicating whether the seeker applied to the job already (also a withdrawn application); only the service reads it
        /// (GetApplyForm and the Apply pre-check answer 409 then), so it is never sent.</summary>
        [JsonIgnore]
        public bool HasApplied { get; set; }
    }

    /// <summary>
    /// One row of My Applications (ApplicationController.GetMyApplications, PHASE.md D4-10, usp_Application_Manage 5): kind 1 an application in Job Portal,
    /// kind 2 an external job marked "I applied" (no application id, no status, never viewed).
    /// </summary>
    public class MyApplicationRowResult: ApplicationJobResult
    {
        /// <summary>Gets or sets the kind (1 an application in Job Portal, 2 an external job marked "I applied").</summary>
        public int Kind { get; set; }

        /// <summary>Gets or sets the application id, or null for kind 2.</summary>
        public int? ApplicationId { get; set; }

        /// <summary>Gets or sets the status (ApplicationStatus), or null for kind 2.</summary>
        public int? Status { get; set; }

        /// <summary>Gets or sets when the seeker applied (UTC).</summary>
        public DateTime AppliedAt { get; set; }

        /// <summary>Gets or sets a value indicating whether the employer opened the application (false for kind 2).</summary>
        public bool ViewedByEmployer { get; set; }

        /// <summary>Gets or sets the employer's messages not read yet (phase JP5; 0 for kind 2).</summary>
        public int UnreadMessages { get; set; }

        /// <summary>Gets or sets a value indicating whether an interview proposal waits for the seeker's answer (phase JP5; false for kind 2).</summary>
        public bool HasProposedInterview { get; set; }
    }

    /// <summary>
    /// One status change of an application (usp_Application_Manage 4); poster notes are never answered.
    /// </summary>
    public class ApplicationHistoryResult
    {
        /// <summary>Gets or sets the status (ApplicationStatus).</summary>
        public int Status { get; set; }

        /// <summary>Gets or sets when the status was set (UTC).</summary>
        public DateTime At { get; set; }
    }

    /// <summary>
    /// One chosen option of an answer (usp_Application_Manage 4); only the repository reads it to fill ApplicationAnswerResult.Options.
    /// </summary>
    public class ApplicationAnswerOptionResult
    {
        /// <summary>Gets or sets the question the option answers.</summary>
        public int QuestionId { get; set; }

        /// <summary>Gets or sets the option text.</summary>
        public string Text { get; set; } = string.Empty;
    }

    /// <summary>
    /// One answer of an application as the seeker sees it (usp_Application_Manage 4): the question text, the kind, the value as text, the chosen option texts and
    /// the display name of a file answer.
    /// </summary>
    public class ApplicationAnswerResult
    {
        /// <summary>Gets or sets the question; used to group the options, never answered.</summary>
        [JsonIgnore]
        public int QuestionId { get; set; }

        /// <summary>Gets or sets the question text.</summary>
        public string QuestionText { get; set; } = string.Empty;

        /// <summary>Gets or sets the kind (QuestionKind).</summary>
        public int Kind { get; set; }

        /// <summary>Gets or sets the value as text, or null.</summary>
        public string? Value { get; set; }

        /// <summary>Gets or sets the texts of the chosen options.</summary>
        public List<string> Options { get; set; } = [];

        /// <summary>Gets or sets the display name of a file answer, or null.</summary>
        public string? FileName { get; set; }
    }

    /// <summary>
    /// One application of the seeker (ApplicationController.GetMyApplication, PHASE.md D4-10, usp_Application_Manage 4). The not-qualified mark, the profile
    /// snapshot and the stored file names are never answered.
    /// </summary>
    public class MyApplicationResult: ApplicationJobResult
    {
        /// <summary>Gets or sets the application id.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the status (ApplicationStatus).</summary>
        public int Status { get; set; }

        /// <summary>Gets or sets a value indicating whether the employer opened the application.</summary>
        public bool ViewedByEmployer { get; set; }

        /// <summary>Gets or sets when the seeker applied (UTC).</summary>
        public DateTime AppliedAt { get; set; }

        /// <summary>Gets or sets the status changes, oldest first.</summary>
        public List<ApplicationHistoryResult> History { get; set; } = [];

        /// <summary>Gets or sets the cover letter, or null.</summary>
        public string? CoverLetter { get; set; }

        /// <summary>Gets or sets the display name of the résumé sent, or null.</summary>
        public string? ResumeName { get; set; }

        /// <summary>Gets or sets the answers in the order of the questions.</summary>
        public List<ApplicationAnswerResult> Answers { get; set; } = [];

        /// <summary>Gets or sets a value indicating whether the seeker may still withdraw the application.</summary>
        public bool CanWithdraw { get; set; }

        /// <summary>Gets or sets the employer's messages not read yet (phase JP5, usp_Application_Manage 4 since 723).</summary>
        public int UnreadMessages { get; set; }

        /// <summary>Gets or sets a value indicating whether messages may be sent (phase JP5: not withdrawn).</summary>
        public bool CanMessage { get; set; }

        /// <summary>Gets or sets the interviews, oldest first (phase JP5).</summary>
        public List<SeekerInterviewResult> Interviews { get; set; } = [];
    }

    /// <summary>
    /// The outcome of usp_Application_Manage 1 (apply): the new application id or a SeekerJobStatus code, and whether the résumé copy was recorded (0 tells the
    /// service to remove the copy it stored).
    /// </summary>
    public class ApplyOutcomeResult
    {
        /// <summary>Gets or sets the new application id, or a negative SeekerJobStatus code.</summary>
        public int Result { get; set; }

        /// <summary>Gets or sets a value indicating whether the résumé copy was recorded.</summary>
        public bool ResumeRecorded { get; set; }
    }

    /// <summary>
    /// The answer of Apply: the new application id.
    /// </summary>
    public class ApplicationSavedResult
    {
        /// <summary>Gets or sets the new application id.</summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// The answer of OpenExternalLink: the employer's https link.
    /// </summary>
    public class ExternalLinkResult
    {
        /// <summary>Gets or sets the link.</summary>
        public string Url { get; set; } = string.Empty;
    }

    /// <summary>
    /// The outcome of usp_ExternalApply_Manage (1 the click, 2 "I applied"): 1 or a SeekerJobStatus code, and the link of a recorded click.
    /// </summary>
    public class ExternalApplyResult: ExternalLinkResult
    {
        /// <summary>Gets or sets 1, or a negative SeekerJobStatus code.</summary>
        public int Result { get; set; }
    }
}
