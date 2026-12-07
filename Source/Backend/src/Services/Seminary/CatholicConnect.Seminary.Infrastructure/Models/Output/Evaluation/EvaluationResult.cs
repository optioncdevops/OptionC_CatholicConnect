namespace CatholicConnect.Seminary.Infrastructure.Models.Output.Evaluation
{
    /// <summary>
    /// The columns an evaluation shows in the list and on its page: the seminarian, the cycle, the status, the version and the release.
    /// </summary>
    public class EvaluationBaseResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the seminarian.</summary>
        public int SeminarianId { get; set; }

        /// <summary>Gets or sets the seminarian's name.</summary>
        public string SeminarianName { get; set; } = string.Empty;

        /// <summary>Gets or sets the sponsor's name.</summary>
        public string? SponsorName { get; set; }

        /// <summary>Gets or sets the name of his current stage, or null.</summary>
        public string? StageName { get; set; }

        /// <summary>Gets or sets the cycle.</summary>
        public int CycleId { get; set; }

        /// <summary>Gets or sets the cycle name.</summary>
        public string CycleName { get; set; } = string.Empty;

        /// <summary>Gets or sets the cycle type: 1 Annual, 2 Mid-Year.</summary>
        public byte CycleType { get; set; }

        /// <summary>Gets or sets his Formator's name, or null.</summary>
        public string? FormatorName { get; set; }

        /// <summary>Gets or sets the self-evaluation: 1 Pending, 2 Submitted, 3 Waived.</summary>
        public byte SelfEvaluationStatus { get; set; }

        /// <summary>Gets or sets the status: 1 Draft, 2 Faculty Review, 3 Sent Back, 4 Admin Signed, 5 Seminarian Read, 6 Released, 7 Acknowledged.</summary>
        public byte Status { get; set; }

        /// <summary>Gets or sets the version (a correction is a new version).</summary>
        public int VersionNumber { get; set; }

        /// <summary>Gets or sets the number of staff who may vote (Formators and Faculty, without his spiritual director).</summary>
        public int VotersTotal { get; set; }

        /// <summary>Gets or sets when it was released, or null.</summary>
        public DateTime? ReleasedAt { get; set; }

        /// <summary>Gets or sets who acknowledged it for the sponsor, or null.</summary>
        public string? AcknowledgedByName { get; set; }

        /// <summary>Gets or sets when the sponsor acknowledged it, or null.</summary>
        public DateTime? AcknowledgedAt { get; set; }
    }

    /// <summary>
    /// One row of the list of evaluations.
    /// </summary>
    public class EvaluationListResult: EvaluationBaseResult
    {
        /// <summary>Gets or sets the number of votes cast.</summary>
        public int VotesCount { get; set; }

        /// <summary>Gets or sets the due date of the draft, or null.</summary>
        public DateTime? DueDate { get; set; }

        /// <summary>Gets or sets a value indicating whether the draft is past its due date.</summary>
        public bool Overdue { get; set; }

        /// <summary>Gets or sets a value indicating whether the sponsor replied.</summary>
        public bool HasReply { get; set; }

        /// <summary>Gets or sets a value indicating whether the caller is his spiritual director (the row is shown locked and has no action).</summary>
        public bool Locked { get; set; }
    }

    /// <summary>
    /// One evaluation with the caller's permissions.
    /// </summary>
    public class EvaluationResult: EvaluationBaseResult
    {
        /// <summary>Gets or sets the due date of the self-evaluation, or null.</summary>
        public DateTime? SelfEvaluationDue { get; set; }

        /// <summary>Gets or sets the due date of the draft, or null.</summary>
        public DateTime? DraftDue { get; set; }

        /// <summary>Gets or sets the day the faculty review closes, or null.</summary>
        public DateTime? FacultyReviewDue { get; set; }

        /// <summary>Gets or sets the due date of the release, or null.</summary>
        public DateTime? ReleaseDue { get; set; }

        /// <summary>Gets or sets his current year level, or null.</summary>
        public string? YearLevel { get; set; }

        /// <summary>Gets or sets who wrote (submitted) the draft, or null.</summary>
        public string? DraftAuthorName { get; set; }

        /// <summary>Gets or sets the version this one corrects, or null.</summary>
        public int? PreviousEvaluationId { get; set; }

        /// <summary>Gets or sets why the self-evaluation was waived, or null.</summary>
        public string? SelfWaiveReason { get; set; }

        /// <summary>Gets or sets when the self-evaluation was submitted, or null.</summary>
        public DateTime? SelfSubmittedAt { get; set; }

        /// <summary>Gets or sets the development goals, or null.</summary>
        public string? DevelopmentGoals { get; set; }

        /// <summary>Gets or sets the goals of his last released evaluation of another cycle, or null.</summary>
        public string? LastGoals { get; set; }

        /// <summary>Gets or sets when the draft was submitted, or null.</summary>
        public DateTime? SubmittedAt { get; set; }

        /// <summary>Gets or sets when the faculty review was closed, or null while it is open.</summary>
        public DateTime? ReviewClosedAt { get; set; }

        /// <summary>Gets or sets the note of the last send back, or null.</summary>
        public string? SendBackNote { get; set; }

        /// <summary>Gets or sets the Admin's recommendation (1 to 6), or null.</summary>
        public byte? Recommendation { get; set; }

        /// <summary>Gets or sets the conditions of Advance With Conditions, or null.</summary>
        public string? Conditions { get; set; }

        /// <summary>Gets or sets who signed as Admin, or null.</summary>
        public string? AdminSignedName { get; set; }

        /// <summary>Gets or sets when the Admin signed, or null.</summary>
        public DateTime? AdminSignedAt { get; set; }

        /// <summary>Gets or sets when the seminarian read it, or null.</summary>
        public DateTime? SeminarianReadAt { get; set; }

        /// <summary>Gets or sets a value indicating whether the seminarian refused to sign.</summary>
        public bool SeminarianRefused { get; set; }

        /// <summary>Gets or sets the seminarian's response, or null.</summary>
        public string? SeminarianResponse { get; set; }

        /// <summary>Gets or sets the sponsor's reply, or null.</summary>
        public string? SponsorReply { get; set; }

        /// <summary>Gets or sets his consent form: 0 Not Signed, 1 Signed, 2 Revoked.</summary>
        public byte ConsentStatus { get; set; }

        /// <summary>Gets or sets the caller's vote (1 to 4), or null.</summary>
        public byte? MyVote { get; set; }

        /// <summary>Gets or sets the comment of the caller's vote, or null.</summary>
        public string? MyVoteComment { get; set; }

        /// <summary>Gets or sets a value indicating whether the caller may edit the draft.</summary>
        public bool CanEditDraft { get; set; }

        /// <summary>Gets or sets a value indicating whether the caller may submit the draft (the self-evaluation is submitted or waived).</summary>
        public bool CanSubmit { get; set; }

        /// <summary>Gets or sets a value indicating whether the caller may waive the self-evaluation.</summary>
        public bool CanWaive { get; set; }

        /// <summary>Gets or sets a value indicating whether the caller may vote.</summary>
        public bool CanVote { get; set; }

        /// <summary>Gets or sets a value indicating whether the caller may close the review.</summary>
        public bool CanCloseReview { get; set; }

        /// <summary>Gets or sets a value indicating whether the caller may send it back.</summary>
        public bool CanSendBack { get; set; }

        /// <summary>Gets or sets a value indicating whether the caller may sign it as Admin.</summary>
        public bool CanSign { get; set; }

        /// <summary>Gets or sets a value indicating whether signing is closed to the caller because the caller submitted the draft.</summary>
        public bool SignBlocked { get; set; }

        /// <summary>Gets or sets a value indicating whether the caller may release it.</summary>
        public bool CanRelease { get; set; }

        /// <summary>Gets or sets a value indicating whether the caller may start a correction.</summary>
        public bool CanCorrect { get; set; }
    }

    /// <summary>
    /// One criterion of the cycle's templates.
    /// </summary>
    public class CriterionResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the template.</summary>
        public int TemplateId { get; set; }

        /// <summary>Gets or sets the template kind: 1 Formator Evaluation, 2 Self-Evaluation.</summary>
        public byte TemplateKind { get; set; }

        /// <summary>Gets or sets the dimension: 1 Human, 2 Spiritual, 3 Intellectual, 4 Pastoral.</summary>
        public byte Dimension { get; set; }

        /// <summary>Gets or sets the question or criterion.</summary>
        public string Prompt { get; set; } = string.Empty;
    }

    /// <summary>
    /// The author of a narrative or an answer: 1 the seminarian (self-evaluation), 2 the Formator.
    /// </summary>
    public class AuthoredResult
    {
        /// <summary>Gets or sets the author: 1 Seminarian, 2 Formator.</summary>
        public byte AuthorKind { get; set; }
    }

    /// <summary>
    /// One narrative per dimension.
    /// </summary>
    public class DimensionResult: AuthoredResult
    {
        /// <summary>Gets or sets the dimension.</summary>
        public byte Dimension { get; set; }

        /// <summary>Gets or sets the strengths, or null.</summary>
        public string? Strengths { get; set; }

        /// <summary>Gets or sets the areas for growth, or null.</summary>
        public string? GrowthAreas { get; set; }
    }

    /// <summary>
    /// One answer or rating per criterion.
    /// </summary>
    public class AnswerResult: AuthoredResult
    {
        /// <summary>Gets or sets the criterion.</summary>
        public int CriterionId { get; set; }

        /// <summary>Gets or sets the rating, or null.</summary>
        public int? RatingId { get; set; }

        /// <summary>Gets or sets the name of the rating, or null.</summary>
        public string? RatingName { get; set; }

        /// <summary>Gets or sets the written answer, or null.</summary>
        public string? AnswerText { get; set; }
    }

    /// <summary>
    /// One faculty vote (staff only: never shown to the seminarian or the sponsor).
    /// </summary>
    public class VoteResult
    {
        /// <summary>Gets or sets the staff member's name.</summary>
        public string StaffName { get; set; } = string.Empty;

        /// <summary>Gets or sets the vote: 1 Advance, 2 Advance With Conditions, 3 Do Not Advance, 4 Abstain.</summary>
        public byte Vote { get; set; }

        /// <summary>Gets or sets the comment, or null.</summary>
        public string? Comment { get; set; }

        /// <summary>Gets or sets when the vote was cast or last changed.</summary>
        public DateTime VotedAt { get; set; }
    }

    /// <summary>
    /// One version of the evaluation of the same cycle and seminarian.
    /// </summary>
    public class EvaluationVersionResult
    {
        /// <summary>Gets or sets the evaluation.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the version.</summary>
        public int VersionNumber { get; set; }

        /// <summary>Gets or sets the status.</summary>
        public byte Status { get; set; }

        /// <summary>Gets or sets when it was released, or null.</summary>
        public DateTime? ReleasedAt { get; set; }
    }

    /// <summary>
    /// One completed course (locked credits) of the Intellectual dimension.
    /// </summary>
    public class CompletedCourseResult
    {
        /// <summary>Gets or sets the course code.</summary>
        public string CourseCode { get; set; } = string.Empty;

        /// <summary>Gets or sets the title.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the course area.</summary>
        public string AreaName { get; set; } = string.Empty;

        /// <summary>Gets or sets the credit category of the area: 1 Philosophy, 2 Undergraduate Theology, or null.</summary>
        public byte? CreditCategory { get; set; }

        /// <summary>Gets or sets the credits earned.</summary>
        public decimal CreditsEarned { get; set; }

        /// <summary>Gets or sets the grade, or null.</summary>
        public string? Grade { get; set; }

        /// <summary>Gets or sets Pass or Fail, or null.</summary>
        public string? PassFail { get; set; }
    }

    /// <summary>
    /// One supervisor evaluation attached to the evaluation (Pastoral dimension).
    /// </summary>
    public class PastoralResult
    {
        /// <summary>Gets or sets the supervisor evaluation.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the site name.</summary>
        public string SiteName { get; set; } = string.Empty;

        /// <summary>Gets or sets the type: 1 Mid-Point, 2 Final.</summary>
        public byte EvaluationType { get; set; }

        /// <summary>Gets or sets the overall comment, or null.</summary>
        public string? OverallComment { get; set; }

        /// <summary>Gets or sets who submitted it, or null.</summary>
        public string? SubmittedByName { get; set; }

        /// <summary>Gets or sets when it was submitted, or null.</summary>
        public DateTime? SubmittedAt { get; set; }

        /// <summary>Gets or sets when the Admin reviewed it, or null.</summary>
        public DateTime? ReviewedAt { get; set; }
    }

    /// <summary>
    /// One evaluation page: the outcome, the evaluation and its parts.
    /// </summary>
    public class EvaluationDetailResult
    {
        /// <summary>Gets or sets the outcome: 1 found, -6 not found or not visible, -23 excluded.</summary>
        [JsonIgnore]
        public int Result { get; set; }

        /// <summary>Gets or sets the evaluation, or null when it is refused.</summary>
        public EvaluationResult? Evaluation { get; set; }

        /// <summary>Gets or sets the criteria of the cycle's templates.</summary>
        public List<CriterionResult> Criteria { get; set; } = [];

        /// <summary>Gets or sets the narratives per dimension (the self-evaluation's once submitted).</summary>
        public List<DimensionResult> Dimensions { get; set; } = [];

        /// <summary>Gets or sets the answers and ratings (the self-evaluation's once submitted).</summary>
        public List<AnswerResult> Answers { get; set; } = [];

        /// <summary>Gets or sets the faculty votes.</summary>
        public List<VoteResult> Votes { get; set; } = [];

        /// <summary>Gets or sets the versions of the same cycle and seminarian.</summary>
        public List<EvaluationVersionResult> Versions { get; set; } = [];

        /// <summary>Gets or sets the history (the audit rows of the evaluation).</summary>
        public List<SeminarianHistoryResult> History { get; set; } = [];

        /// <summary>Gets or sets the completed courses (Intellectual).</summary>
        public List<CompletedCourseResult> Courses { get; set; } = [];

        /// <summary>Gets or sets the attached supervisor evaluations (Pastoral).</summary>
        public List<PastoralResult> Pastoral { get; set; } = [];
    }

    /// <summary>
    /// A cycle in the lists.
    /// </summary>
    public class CycleOptionResult: AdmissionOptionResult
    {
        /// <summary>Gets or sets the type: 1 Annual, 2 Mid-Year.</summary>
        public byte CycleType { get; set; }

        /// <summary>Gets or sets the academic year.</summary>
        public int AcademicYearId { get; set; }

        /// <summary>Gets or sets the status: 1 Open, 2 Closed.</summary>
        public byte Status { get; set; }

        /// <summary>Gets or sets the due date of the drafts, or null.</summary>
        public DateTime? DraftDue { get; set; }
    }

    /// <summary>
    /// A template in the lists.
    /// </summary>
    public class TemplateOptionResult: AdmissionOptionResult
    {
        /// <summary>Gets or sets the kind: 1 Formator Evaluation, 2 Self-Evaluation.</summary>
        public byte TemplateKind { get; set; }
    }

    /// <summary>
    /// An academic year in the lists.
    /// </summary>
    public class AcademicYearOptionResult: AdmissionOptionResult
    {
        /// <summary>Gets or sets a value indicating whether it is the current academic year.</summary>
        public bool IsCurrent { get; set; }
    }

    /// <summary>
    /// An Active seminarian a new cycle can pick.
    /// </summary>
    public class SeminarianOptionResult: AdmissionOptionResult
    {
        /// <summary>Gets or sets his current stage, or null.</summary>
        public byte? StageId { get; set; }

        /// <summary>Gets or sets his current year level, or null.</summary>
        public int? YearLevelId { get; set; }
    }

    /// <summary>
    /// The lists of the Evaluations pages and what the caller may do.
    /// </summary>
    public class EvaluationLookupsResult
    {
        /// <summary>Gets or sets what the caller may do.</summary>
        public FormationCallerResult Caller { get; set; } = new();

        /// <summary>Gets or sets the cycles.</summary>
        public List<CycleOptionResult> Cycles { get; set; } = [];

        /// <summary>Gets or sets the active templates.</summary>
        public List<TemplateOptionResult> Templates { get; set; } = [];

        /// <summary>Gets or sets the rating scale.</summary>
        public List<AdmissionOptionResult> RatingScale { get; set; } = [];

        /// <summary>Gets or sets the academic years.</summary>
        public List<AcademicYearOptionResult> AcademicYears { get; set; } = [];

        /// <summary>Gets or sets the stages.</summary>
        public List<AdmissionOptionResult> Stages { get; set; } = [];

        /// <summary>Gets or sets the active year levels.</summary>
        public List<YearLevelOptionResult> YearLevels { get; set; } = [];

        /// <summary>Gets or sets the Active seminarians (Admin with Formation Decisions only).</summary>
        public List<SeminarianOptionResult> Seminarians { get; set; } = [];

        /// <summary>Gets or sets the Active seminarians with no evaluation in the newest open cycle (Admin with Formation Decisions only).</summary>
        public List<AdmissionOptionResult> Missing { get; set; } = [];
    }
}
