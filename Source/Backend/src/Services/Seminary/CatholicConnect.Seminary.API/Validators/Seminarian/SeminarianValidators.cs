namespace CatholicConnect.Seminary.API.Validators.Seminarian
{
    /// <summary>
    /// FluentValidation validator for SeminarianQueryDTO (the Seminarians list): the paging, search and sort of PagedQueryDTO (Name, Stage, Status, EntryDate), a status of 1 to 7 and a stage of
    /// 1 to 5.
    /// </summary>
    public class SeminarianQueryDTOValidator: AbstractValidator<SeminarianQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public SeminarianQueryDTOValidator()
        {
            Include(new PagedQueryDTOValidator());
            RuleFor(query => query.Status).InclusiveBetween((byte)SeminarianLimits.StatusFirst, (byte)SeminarianLimits.StatusLast).WithMessage(SeminaryMessages.StatusInvalid).When(query => query.Status.HasValue);
            RuleFor(query => query.StageId).InclusiveBetween((byte)SetupLimits.StageFirstPpf, (byte)SetupLimits.StageMinorPathway).WithMessage(SeminaryMessages.StageInvalid).When(query => query.StageId.HasValue);
        }
    }

    /// <summary>
    /// FluentValidation validator for ChangeStatusDTO (Change Status): a seminarian, a change of 1 to 6, an effective date and a summary; a reason for a leave, withdrawal or dismissal; an expected
    /// return on or after the effective date for a leave; and, for a Minor Seminary transition, either the receiving seminary and the new path or the reason he does not continue. Whether the
    /// change is possible now is decided by the procedure.
    /// </summary>
    public class ChangeStatusDTOValidator: AbstractValidator<ChangeStatusDTO>
    {
        /// <summary>
        /// Declares the rules of the form.
        /// </summary>
        public ChangeStatusDTOValidator()
        {
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(SeminaryMessages.RecordRequired);
            RuleFor(input => input.ChangeType).InclusiveBetween((byte)SeminarianLimits.ChangeLeave, (byte)SeminarianLimits.ChangeTransition).WithMessage(SeminaryMessages.ChangeTypeInvalid);
            RuleFor(input => input.EffectiveDate).NotEqual(default(DateTime)).WithMessage(SeminaryMessages.EffectiveDateRequired);
            RuleFor(input => input.Summary).Must(summary => !string.IsNullOrWhiteSpace(summary)).WithMessage(SeminaryMessages.SummaryRequired).MaximumLength(SeminarianLimits.SummaryMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
            RuleFor(input => input.ReasonId).NotNull().WithMessage(SeminaryMessages.StatusReasonRequired).GreaterThan(0).WithMessage(SeminaryMessages.StatusReasonRequired)
                .When(input => input.ChangeType is SeminarianLimits.ChangeLeave or SeminarianLimits.ChangeWithdrawal or SeminarianLimits.ChangeDismissal);
            RuleFor(input => input.ExpectedReturnDate).NotNull().WithMessage(SeminaryMessages.ExpectedReturnRequired).GreaterThanOrEqualTo(input => input.EffectiveDate).WithMessage(SeminaryMessages.StatusDateInvalid)
                .When(input => input.ChangeType == SeminarianLimits.ChangeLeave);
            RuleFor(input => input).Must(input => (input.ToSeminaryId > 0 || !string.IsNullOrWhiteSpace(input.ToSeminaryName)) && input.NewPath is SeminarianLimits.PathCollege or SeminarianLimits.PathPreTheology)
                .WithName(nameof(ChangeStatusDTO.ToSeminaryId)).WithMessage(SeminaryMessages.TransitionDestinationRequired)
                .When(input => input.ChangeType == SeminarianLimits.ChangeTransition && !input.NotContinuing);
            RuleFor(input => input.NotContinuedReason).Must(reason => !string.IsNullOrWhiteSpace(reason)).WithMessage(SeminaryMessages.NotContinuedReasonRequired)
                .When(input => input.ChangeType == SeminarianLimits.ChangeTransition && input.NotContinuing);
            RuleFor(input => input.ToSeminaryName).MaximumLength(SeminarianLimits.SeminaryNameMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
            RuleFor(input => input.Recommendation).MaximumLength(SeminarianLimits.SummaryMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
            RuleFor(input => input.NotContinuedReason).MaximumLength(SeminarianLimits.NotContinuedReasonMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
        }
    }
}
