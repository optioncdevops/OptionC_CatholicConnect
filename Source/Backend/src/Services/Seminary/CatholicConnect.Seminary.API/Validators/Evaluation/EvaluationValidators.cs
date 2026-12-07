namespace CatholicConnect.Seminary.API.Validators.Evaluation
{
    /// <summary>
    /// FluentValidation validator for EvaluationQueryDTO (the Evaluations list): the paging, search and sort of PagedQueryDTO (DueDate, Seminarian, Status), a positive cycle and a status of
    /// 1 to 7.
    /// </summary>
    public class EvaluationQueryDTOValidator: AbstractValidator<EvaluationQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public EvaluationQueryDTOValidator()
        {
            Include(new PagedQueryDTOValidator());
            RuleFor(query => query.CycleId).GreaterThan(0).WithMessage(SeminaryMessages.RecordRequired).When(query => query.CycleId.HasValue);
            RuleFor(query => query.Status).InclusiveBetween((byte)EvaluationLimits.StatusFirst, (byte)EvaluationLimits.StatusLast).WithMessage(SeminaryMessages.StatusInvalid).When(query => query.Status.HasValue);
        }
    }

    /// <summary>
    /// FluentValidation validator for OpenCycleDTO (Open Evaluation Cycle): a name of at most 150 characters, an academic year, a type of 1 or 2, a Formator template, the due dates in the
    /// order of the cycle (self-evaluation, draft, faculty review, release), a scope of 1 to 4 with its stage, year level or 1 to 500 picked seminarians.
    /// </summary>
    public class OpenCycleDTOValidator: AbstractValidator<OpenCycleDTO>
    {
        /// <summary>
        /// Declares the rules of the form.
        /// </summary>
        public OpenCycleDTOValidator()
        {
            RuleFor(input => input.Name).Must(name => !string.IsNullOrWhiteSpace(name)).WithMessage(SeminaryMessages.CycleNameRequired).MaximumLength(EvaluationLimits.CycleNameMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
            RuleFor(input => input.AcademicYearId).GreaterThan(0).WithMessage(SeminaryMessages.AcademicYearRequired);
            RuleFor(input => input.CycleType).InclusiveBetween((byte)EvaluationLimits.CycleAnnual, (byte)EvaluationLimits.CycleMidYear).WithMessage(SeminaryMessages.CycleTypeInvalid);
            RuleFor(input => input.TemplateId).GreaterThan(0).WithMessage(SeminaryMessages.TemplateInvalid);
            RuleFor(input => input.SelfTemplateId).GreaterThan(0).WithMessage(SeminaryMessages.TemplateInvalid).When(input => input.SelfTemplateId.HasValue);
            RuleFor(input => input).Must(input => (input.SelfEvaluationDue is null || input.DraftDue is null || input.SelfEvaluationDue <= input.DraftDue)
                                               && (input.DraftDue is null || input.FacultyReviewDue is null || input.DraftDue <= input.FacultyReviewDue)
                                               && (input.FacultyReviewDue is null || input.ReleaseDue is null || input.FacultyReviewDue <= input.ReleaseDue))
                .WithName(nameof(OpenCycleDTO.DraftDue)).WithMessage(SeminaryMessages.DueDatesOrder);
            RuleFor(input => input.Scope).InclusiveBetween((byte)EvaluationLimits.ScopeAll, (byte)EvaluationLimits.ScopePick).WithMessage(SeminaryMessages.ScopeInvalid);
            RuleFor(input => input.StageId).NotNull().WithMessage(SeminaryMessages.StageInvalid)
                .InclusiveBetween((byte)SetupLimits.StageFirstPpf, (byte)SetupLimits.StageMinorPathway).WithMessage(SeminaryMessages.StageInvalid)
                .When(input => input.Scope == EvaluationLimits.ScopeStage);
            RuleFor(input => input.YearLevelId).NotNull().WithMessage(SeminaryMessages.YearLevelRequired).GreaterThan(0).WithMessage(SeminaryMessages.YearLevelRequired)
                .When(input => input.Scope == EvaluationLimits.ScopeYearLevel);
            RuleFor(input => input.SeminarianIds).NotEmpty().WithMessage(SeminaryMessages.SeminariansRequired)
                .Must(ids => ids.Count <= EvaluationLimits.PickMaxCount).WithMessage(SeminaryMessages.TooManyPicked)
                .Must(ids => ids.TrueForAll(id => id > 0)).WithMessage(SeminaryMessages.RecordRequired)
                .When(input => input.Scope == EvaluationLimits.ScopePick);
        }
    }

    /// <summary>
    /// FluentValidation validator for EvaluationRefDTO (close review, release, correction): an evaluation.
    /// </summary>
    public class EvaluationRefDTOValidator: AbstractValidator<EvaluationRefDTO>
    {
        /// <summary>
        /// Declares the rules of the reference.
        /// </summary>
        public EvaluationRefDTOValidator()
        {
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(SeminaryMessages.RecordRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for DimensionEntryDTO (one narrative): a dimension of 1 to 4 and texts of at most 8000 characters.
    /// </summary>
    public class DimensionEntryDTOValidator: AbstractValidator<DimensionEntryDTO>
    {
        /// <summary>
        /// Declares the rules of one narrative.
        /// </summary>
        public DimensionEntryDTOValidator()
        {
            RuleFor(entry => entry.Dimension).InclusiveBetween((byte)EvaluationLimits.DimensionFirst, (byte)EvaluationLimits.DimensionLast).WithMessage(SeminaryMessages.DimensionInvalid);
            RuleFor(entry => entry.Strengths).MaximumLength(EvaluationLimits.NarrativeMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
            RuleFor(entry => entry.GrowthAreas).MaximumLength(EvaluationLimits.NarrativeMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for AnswerEntryDTO (one answer): a criterion, a positive rating when given and an answer of at most 8000 characters. Whether the criterion is of the cycle's
    /// template and the rating of the seminary's scale is decided by the procedure.
    /// </summary>
    public class AnswerEntryDTOValidator: AbstractValidator<AnswerEntryDTO>
    {
        /// <summary>
        /// Declares the rules of one answer.
        /// </summary>
        public AnswerEntryDTOValidator()
        {
            RuleFor(entry => entry.CriterionId).GreaterThan(0).WithMessage(SeminaryMessages.RecordRequired);
            RuleFor(entry => entry.RatingId).GreaterThan(0).WithMessage(SeminaryMessages.RecordRequired).When(entry => entry.RatingId.HasValue);
            RuleFor(entry => entry.AnswerText).MaximumLength(EvaluationLimits.NarrativeMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for EvaluationDraftDTO (Save Draft, Submit): an evaluation, each dimension at most once, at most 200 answers, every row by its own validator and goals of at most
    /// 8000 characters.
    /// </summary>
    public class EvaluationDraftDTOValidator: AbstractValidator<EvaluationDraftDTO>
    {
        /// <summary>
        /// Declares the rules of the draft.
        /// </summary>
        public EvaluationDraftDTOValidator()
        {
            Include(new EvaluationRefDTOValidator());
            RuleFor(input => input.Dimensions).Must(rows => rows.Select(row => row.Dimension).Distinct().Count() == rows.Count).WithMessage(SeminaryMessages.DimensionInvalid);
            RuleForEach(input => input.Dimensions).SetValidator(new DimensionEntryDTOValidator());
            RuleFor(input => input.Answers).Must(rows => rows.Count <= EvaluationLimits.AnswersMaxCount).WithMessage(SeminaryMessages.TooManyAnswers);
            RuleForEach(input => input.Answers).SetValidator(new AnswerEntryDTOValidator());
            RuleFor(input => input.Goals).MaximumLength(EvaluationLimits.NarrativeMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for WaiveSelfEvaluationDTO (Waive Self-Evaluation): an evaluation and a reason of at most 500 characters.
    /// </summary>
    public class WaiveSelfEvaluationDTOValidator: AbstractValidator<WaiveSelfEvaluationDTO>
    {
        /// <summary>
        /// Declares the rules of the form.
        /// </summary>
        public WaiveSelfEvaluationDTOValidator()
        {
            Include(new EvaluationRefDTOValidator());
            RuleFor(input => input.Reason).Must(reason => !string.IsNullOrWhiteSpace(reason)).WithMessage(SeminaryMessages.ReasonRequired).MaximumLength(EvaluationLimits.WaiveReasonMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for SendBackDTO (Send Back): an evaluation and a note of at most 1000 characters.
    /// </summary>
    public class SendBackDTOValidator: AbstractValidator<SendBackDTO>
    {
        /// <summary>
        /// Declares the rules of the form.
        /// </summary>
        public SendBackDTOValidator()
        {
            Include(new EvaluationRefDTOValidator());
            RuleFor(input => input.Note).Must(note => !string.IsNullOrWhiteSpace(note)).WithMessage(SeminaryMessages.NoteRequired).MaximumLength(EvaluationLimits.NoteMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for VoteDTO (Vote): an evaluation, a vote of 1 to 4 and a comment of at most 2000 characters.
    /// </summary>
    public class VoteDTOValidator: AbstractValidator<VoteDTO>
    {
        /// <summary>
        /// Declares the rules of the form.
        /// </summary>
        public VoteDTOValidator()
        {
            Include(new EvaluationRefDTOValidator());
            RuleFor(input => input.Vote).InclusiveBetween((byte)EvaluationLimits.VoteFirst, (byte)EvaluationLimits.VoteLast).WithMessage(SeminaryMessages.VoteInvalid);
            RuleFor(input => input.Comment).MaximumLength(EvaluationLimits.CommentMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for SignEvaluationDTO (Sign): an evaluation, a recommendation of 1 to 6 and, for Advance With Conditions, conditions of at most 1000 characters.
    /// </summary>
    public class SignEvaluationDTOValidator: AbstractValidator<SignEvaluationDTO>
    {
        /// <summary>
        /// Declares the rules of the form.
        /// </summary>
        public SignEvaluationDTOValidator()
        {
            Include(new EvaluationRefDTOValidator());
            RuleFor(input => input.Recommendation).InclusiveBetween((byte)EvaluationLimits.RecommendationFirst, (byte)EvaluationLimits.RecommendationLast).WithMessage(SeminaryMessages.RecommendationInvalid);
            RuleFor(input => input.Conditions).Must(conditions => !string.IsNullOrWhiteSpace(conditions)).WithMessage(SeminaryMessages.ConditionsRequired)
                .When(input => input.Recommendation == EvaluationLimits.RecommendationWithConditions);
            RuleFor(input => input.Conditions).MaximumLength(EvaluationLimits.NoteMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
        }
    }
}
