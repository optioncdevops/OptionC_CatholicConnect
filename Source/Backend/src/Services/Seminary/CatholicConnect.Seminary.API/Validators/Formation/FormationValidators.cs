namespace CatholicConnect.Seminary.API.Validators.Formation
{
    /// <summary>
    /// FluentValidation validator for FormationQueryDTO (the formation grid): the paging, search and sort of PagedQueryDTO (Name, Stage, YearLevel, Formator, TimeInStage), a stage of 1 to 5
    /// and positive Formator and year level filters.
    /// </summary>
    public class FormationQueryDTOValidator: AbstractValidator<FormationQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the grid query.
        /// </summary>
        public FormationQueryDTOValidator()
        {
            Include(new PagedQueryDTOValidator());
            RuleFor(query => query.StageId).InclusiveBetween((byte)SetupLimits.StageFirstPpf, (byte)SetupLimits.StageMinorPathway).WithMessage(SeminaryMessages.StageInvalid).When(query => query.StageId.HasValue);
            RuleFor(query => query.FormatorStaffId).GreaterThan(0).WithMessage(SeminaryMessages.RecordRequired).When(query => query.FormatorStaffId.HasValue);
            RuleFor(query => query.YearLevelId).GreaterThan(0).WithMessage(SeminaryMessages.RecordRequired).When(query => query.YearLevelId.HasValue);
        }
    }

    /// <summary>
    /// FluentValidation validator for ProposalQueryDTO (the pending proposals): the paging, search and sort of PagedQueryDTO (ProposedAt, Name, EffectiveDate).
    /// </summary>
    public class ProposalQueryDTOValidator: AbstractValidator<ProposalQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the proposals query.
        /// </summary>
        public ProposalQueryDTOValidator()
        {
            Include(new PagedQueryDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for ProposalChecksQueryDTO: a seminarian and a PPF stage (1 to 4).
    /// </summary>
    public class ProposalChecksQueryDTOValidator: AbstractValidator<ProposalChecksQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the checks query.
        /// </summary>
        public ProposalChecksQueryDTOValidator()
        {
            RuleFor(query => query.SeminarianId).GreaterThan(0).WithMessage(SeminaryMessages.RecordRequired);
            RuleFor(query => query.StageId).InclusiveBetween((byte)SetupLimits.StageFirstPpf, (byte)SetupLimits.StageLastPpf).WithMessage(SeminaryMessages.StageInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for StageMoveDTO: the seminarian and stage of ProposalChecksQueryDTOValidator, a positive year level when given and an effective date. Whether the move is
    /// possible is decided by the procedure.
    /// </summary>
    public class StageMoveDTOValidator: AbstractValidator<StageMoveDTO>
    {
        /// <summary>
        /// Declares the rules of a move.
        /// </summary>
        public StageMoveDTOValidator()
        {
            Include(new ProposalChecksQueryDTOValidator());
            RuleFor(input => input.YearLevelId).GreaterThan(0).WithMessage(SeminaryMessages.YearLevelRequired).When(input => input.YearLevelId.HasValue);
            RuleFor(input => input.EffectiveDate).NotEqual(default(DateTime)).WithMessage(SeminaryMessages.EffectiveDateRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for ProposeStageDTO (Propose Next Stage): the rules of a move and a note of at most 1000 characters.
    /// </summary>
    public class ProposeStageDTOValidator: AbstractValidator<ProposeStageDTO>
    {
        /// <summary>
        /// Declares the rules of the form.
        /// </summary>
        public ProposeStageDTOValidator()
        {
            Include(new StageMoveDTOValidator());
            RuleFor(input => input.Note).MaximumLength(FormationLimits.NoteMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for SkipStageDTO (Change Stage Out Of Order): the rules of a move, a reason, who gave the sponsor's approval and its day (not in the future).
    /// </summary>
    public class SkipStageDTOValidator: AbstractValidator<SkipStageDTO>
    {
        /// <summary>
        /// Declares the rules of the form.
        /// </summary>
        public SkipStageDTOValidator()
        {
            Include(new StageMoveDTOValidator());
            RuleFor(input => input.Reason).Must(reason => !string.IsNullOrWhiteSpace(reason)).WithMessage(SeminaryMessages.ReasonRequired).MaximumLength(FormationLimits.ReasonMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
            RuleFor(input => input.SponsorApprovedBy).Must(name => !string.IsNullOrWhiteSpace(name)).WithMessage(SeminaryMessages.SponsorApprovedByRequired).MaximumLength(FormationLimits.NameMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
            RuleFor(input => input.SponsorApprovedOn).Must(day => day != default && day.Date <= DateTime.UtcNow.Date).WithMessage(SeminaryMessages.SponsorApprovedOnInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for ProposalDecisionDTO (Approve): a proposal.
    /// </summary>
    public class ProposalDecisionDTOValidator: AbstractValidator<ProposalDecisionDTO>
    {
        /// <summary>
        /// Declares the rules of the decision.
        /// </summary>
        public ProposalDecisionDTOValidator()
        {
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(SeminaryMessages.RecordRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for RejectProposalDTO (Reject): a proposal and a reason of at most 500 characters.
    /// </summary>
    public class RejectProposalDTOValidator: AbstractValidator<RejectProposalDTO>
    {
        /// <summary>
        /// Declares the rules of the decision.
        /// </summary>
        public RejectProposalDTOValidator()
        {
            Include(new ProposalDecisionDTOValidator());
            RuleFor(input => input.Reason).Must(reason => !string.IsNullOrWhiteSpace(reason)).WithMessage(SeminaryMessages.ReasonRequired).MaximumLength(FormationLimits.ReasonMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for AssignFormatorDTO (Assign Formator): 1 to 100 seminarians with positive ids, a Formator and a first day.
    /// </summary>
    public class AssignFormatorDTOValidator: AbstractValidator<AssignFormatorDTO>
    {
        /// <summary>
        /// Declares the rules of the form.
        /// </summary>
        public AssignFormatorDTOValidator()
        {
            RuleFor(input => input.SeminarianIds).NotEmpty().WithMessage(SeminaryMessages.SeminariansRequired)
                .Must(ids => ids.Count <= FormationLimits.BatchMaxCount).WithMessage(SeminaryMessages.TooManySeminarians)
                .Must(ids => ids.TrueForAll(id => id > 0)).WithMessage(SeminaryMessages.RecordRequired);
            RuleFor(input => input.StaffId).GreaterThan(0).WithMessage(SeminaryMessages.FormatorStaffRequired);
            RuleFor(input => input.FromDate).NotEqual(default(DateTime)).WithMessage(SeminaryMessages.StartDateRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for SpiritualDirectorDTO (Record Spiritual Director): a seminarian, a staff member or a name of at most 150 characters, a first day and a last day not before it.
    /// </summary>
    public class SpiritualDirectorDTOValidator: AbstractValidator<SpiritualDirectorDTO>
    {
        /// <summary>
        /// Declares the rules of the form.
        /// </summary>
        public SpiritualDirectorDTOValidator()
        {
            RuleFor(input => input.SeminarianId).GreaterThan(0).WithMessage(SeminaryMessages.RecordRequired);
            RuleFor(input => input).Must(input => input.StaffId > 0 || !string.IsNullOrWhiteSpace(input.DirectorName)).WithName(nameof(SpiritualDirectorDTO.DirectorName)).WithMessage(SeminaryMessages.DirectorRequired);
            RuleFor(input => input.DirectorName).MaximumLength(FormationLimits.NameMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
            RuleFor(input => input.FromDate).NotEqual(default(DateTime)).WithMessage(SeminaryMessages.StartDateRequired);
            RuleFor(input => input.ToDate).GreaterThanOrEqualTo(input => input.FromDate).WithMessage(SeminaryMessages.EndBeforeStart).When(input => input.ToDate.HasValue);
        }
    }

    /// <summary>
    /// FluentValidation validator for YearLevelChangeDTO (one row of Set Year Levels): a seminarian and a year level.
    /// </summary>
    public class YearLevelChangeDTOValidator: AbstractValidator<YearLevelChangeDTO>
    {
        /// <summary>
        /// Declares the rules of one change.
        /// </summary>
        public YearLevelChangeDTOValidator()
        {
            RuleFor(row => row.SeminarianId).GreaterThan(0).WithMessage(SeminaryMessages.RecordRequired);
            RuleFor(row => row.YearLevelId).GreaterThan(0).WithMessage(SeminaryMessages.YearLevelRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for YearLevelChangesDTO (Set Year Levels): 1 to 100 changes, each checked by YearLevelChangeDTOValidator. Whether a year level is of his stage is decided by
    /// the procedure.
    /// </summary>
    public class YearLevelChangesDTOValidator: AbstractValidator<YearLevelChangesDTO>
    {
        /// <summary>
        /// Declares the rules of the form.
        /// </summary>
        public YearLevelChangesDTOValidator()
        {
            RuleFor(input => input.Changes).NotEmpty().WithMessage(SeminaryMessages.YearLevelChangesRequired)
                .Must(changes => changes.Count <= FormationLimits.BatchMaxCount).WithMessage(SeminaryMessages.TooManySeminarians);
            RuleForEach(input => input.Changes).SetValidator(new YearLevelChangeDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for LeaveDecisionDTO (the sponsor's decision on a leave): a seminarian, who decided for the sponsor and the day (not in the future).
    /// </summary>
    public class LeaveDecisionDTOValidator: AbstractValidator<LeaveDecisionDTO>
    {
        /// <summary>
        /// Declares the rules of the form.
        /// </summary>
        public LeaveDecisionDTOValidator()
        {
            RuleFor(input => input.SeminarianId).GreaterThan(0).WithMessage(SeminaryMessages.RecordRequired);
            RuleFor(input => input.SponsorApprovedBy).Must(name => !string.IsNullOrWhiteSpace(name)).WithMessage(SeminaryMessages.SponsorApprovedByRequired).MaximumLength(FormationLimits.NameMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
            RuleFor(input => input.SponsorApprovedOn).Must(day => day != default && day.Date <= DateTime.UtcNow.Date).WithMessage(SeminaryMessages.SponsorApprovedOnInvalid);
        }
    }
}
