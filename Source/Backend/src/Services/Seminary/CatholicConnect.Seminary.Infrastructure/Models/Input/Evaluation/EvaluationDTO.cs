namespace CatholicConnect.Seminary.Infrastructure.Models.Input.Evaluation
{
    /// <summary>
    /// The list of evaluations: paging, search, sort (DueDate, Seminarian, Status) and the cycle and status filters.
    /// </summary>
    public class EvaluationQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the cycle filter, or null for all.</summary>
        public int? CycleId { get; set; }

        /// <summary>Gets or sets the status filter (1 Draft to 7 Acknowledged), or null for all.</summary>
        public byte? Status { get; set; }
    }

    /// <summary>
    /// Open Evaluation Cycle (Formation Decisions group): the cycle, its templates and due dates, and who it covers.
    /// </summary>
    public class OpenCycleDTO
    {
        /// <summary>Gets or sets the cycle name (an open cycle of that name is extended).</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the academic year.</summary>
        public int AcademicYearId { get; set; }

        /// <summary>Gets or sets the type: 1 Annual, 2 Mid-Year.</summary>
        public byte CycleType { get; set; }

        /// <summary>Gets or sets the Formator evaluation template.</summary>
        public int TemplateId { get; set; }

        /// <summary>Gets or sets the self-evaluation template, or null (no self-evaluation in the cycle).</summary>
        public int? SelfTemplateId { get; set; }

        /// <summary>Gets or sets the due date of the self-evaluation, or null.</summary>
        public DateTime? SelfEvaluationDue { get; set; }

        /// <summary>Gets or sets the due date of the Formator's draft, or null.</summary>
        public DateTime? DraftDue { get; set; }

        /// <summary>Gets or sets the day the faculty review closes, or null.</summary>
        public DateTime? FacultyReviewDue { get; set; }

        /// <summary>Gets or sets the due date of the release, or null.</summary>
        public DateTime? ReleaseDue { get; set; }

        /// <summary>Gets or sets who the cycle covers: 1 all Active, 2 a stage, 3 a year level, 4 the picked seminarians.</summary>
        public byte Scope { get; set; }

        /// <summary>Gets or sets the stage (scope 2), or null.</summary>
        public byte? StageId { get; set; }

        /// <summary>Gets or sets the year level (scope 3), or null.</summary>
        public int? YearLevelId { get; set; }

        /// <summary>Gets or sets the picked seminarians (scope 4).</summary>
        public List<int> SeminarianIds { get; set; } = [];
    }

    /// <summary>
    /// One evaluation: the identifier every evaluation action carries (close review, release, correction take only this).
    /// </summary>
    public class EvaluationRefDTO
    {
        /// <summary>Gets or sets the evaluation.</summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// The Formator's narrative for one dimension.
    /// </summary>
    public class DimensionEntryDTO
    {
        /// <summary>Gets or sets the dimension: 1 Human, 2 Spiritual, 3 Intellectual, 4 Pastoral.</summary>
        public byte Dimension { get; set; }

        /// <summary>Gets or sets the strengths, or null.</summary>
        public string? Strengths { get; set; }

        /// <summary>Gets or sets the areas for growth, or null.</summary>
        public string? GrowthAreas { get; set; }
    }

    /// <summary>
    /// The Formator's answer or rating for one template criterion.
    /// </summary>
    public class AnswerEntryDTO
    {
        /// <summary>Gets or sets the criterion (Seminary.TemplateCriterion of the cycle's template).</summary>
        public int CriterionId { get; set; }

        /// <summary>Gets or sets the rating (rating scale, list 5), or null.</summary>
        public int? RatingId { get; set; }

        /// <summary>Gets or sets the written answer, or null.</summary>
        public string? AnswerText { get; set; }
    }

    /// <summary>
    /// Save Draft and Submit: the narratives, the answers and the development goals of an evaluation.
    /// </summary>
    public class EvaluationDraftDTO: EvaluationRefDTO
    {
        /// <summary>Gets or sets the narratives per dimension.</summary>
        public List<DimensionEntryDTO> Dimensions { get; set; } = [];

        /// <summary>Gets or sets the answers and ratings per criterion.</summary>
        public List<AnswerEntryDTO> Answers { get; set; } = [];

        /// <summary>Gets or sets the development goals, or null.</summary>
        public string? Goals { get; set; }
    }

    /// <summary>
    /// Waive Self-Evaluation (Formation Decisions group): the reason.
    /// </summary>
    public class WaiveSelfEvaluationDTO: EvaluationRefDTO
    {
        /// <summary>Gets or sets the reason.</summary>
        public string Reason { get; set; } = string.Empty;
    }

    /// <summary>
    /// Send Back (Formation Decisions group): the note to the Formator.
    /// </summary>
    public class SendBackDTO: EvaluationRefDTO
    {
        /// <summary>Gets or sets the note.</summary>
        public string Note { get; set; } = string.Empty;
    }

    /// <summary>
    /// A faculty vote and its comment (Formators and Faculty, during an open review).
    /// </summary>
    public class VoteDTO: EvaluationRefDTO
    {
        /// <summary>Gets or sets the vote: 1 Advance, 2 Advance With Conditions, 3 Do Not Advance, 4 Abstain.</summary>
        public byte Vote { get; set; }

        /// <summary>Gets or sets the comment, or null.</summary>
        public string? Comment { get; set; }
    }

    /// <summary>
    /// Sign (Formation Decisions group): the Admin's recommendation and, for Advance With Conditions, the conditions.
    /// </summary>
    public class SignEvaluationDTO: EvaluationRefDTO
    {
        /// <summary>Gets or sets the recommendation: 1 Advance, 2 Advance With Conditions, 3 Repeat Or Extend, 4 Recommend For A Milestone, 5 Leave Of Absence, 6 Withdrawal.</summary>
        public byte Recommendation { get; set; }

        /// <summary>Gets or sets the conditions (recommendation 2 only), or null.</summary>
        public string? Conditions { get; set; }
    }
}
