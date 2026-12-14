namespace CatholicConnect.Parish.API.Validators.SacramentApplication
{
    /// <summary>
    /// FluentValidation validator for SacramentApplicationDTO: a member, a sacrament (Baptism, First Holy Communion or Confirmation), a preferred date that is not
    /// in the past (the earliest time zone's today) and within five years, and the notes within their column. Who may apply for whom, what was received and the
    /// order are checked by the procedure (script 877).
    /// </summary>
    public class SacramentApplicationDTOValidator: AbstractValidator<SacramentApplicationDTO>
    {
        /// <summary>
        /// Declares the rules of an application.
        /// </summary>
        public SacramentApplicationDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.MemberId).GreaterThan(0).WithMessage(ParishMessages.SacramentApplicationMemberRequired);
            RuleFor(input => input.Kind).InclusiveBetween((byte)SacramentApplicationKind.Baptism, SacramentApplicationLimits.KindMax).WithMessage(ParishMessages.SacramentApplicationKindInvalid);
            RuleFor(input => input.PreferredDate).GreaterThanOrEqualTo(_ => DateTime.UtcNow.AddHours(-ParishPlaceLimits.EarliestUtcOffsetHours).Date).WithMessage(ParishMessages.SacramentApplicationDatePast)
                .LessThanOrEqualTo(_ => DateTime.UtcNow.Date.AddYears(SacramentApplicationLimits.PreferredDateMaxYears)).WithMessage(ParishMessages.SacramentApplicationDateTooFar).When(input => input.PreferredDate is not null);
            RuleFor(input => input.Notes).MaximumLength(SacramentApplicationLimits.TextMaxLength).WithMessage(ParishMessages.SacramentApplicationNotesTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for SacramentApplicationDecisionDTO: the application and the length of the optional note.
    /// </summary>
    public class SacramentApplicationDecisionDTOValidator: AbstractValidator<SacramentApplicationDecisionDTO>
    {
        /// <summary>
        /// Declares the rules of an approval.
        /// </summary>
        public SacramentApplicationDecisionDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishMessages.SacramentApplicationInvalid);
            RuleFor(input => input.Note).MaximumLength(SacramentApplicationLimits.TextMaxLength).WithMessage(ParishMessages.DecisionNoteTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for SacramentApplicationRejectDTO: the rules of an approval, and the reason of the rejection is required.
    /// </summary>
    public class SacramentApplicationRejectDTOValidator: AbstractValidator<SacramentApplicationRejectDTO>
    {
        /// <summary>
        /// Declares the rules of a rejection.
        /// </summary>
        public SacramentApplicationRejectDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new SacramentApplicationDecisionDTOValidator());
            RuleFor(input => input.Note).NotEmpty().WithMessage(ParishMessages.RejectionReasonRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for SacramentApplicationQueryDTO: the shared paging, search and sort rules, and the sacrament and status within their ranges.
    /// </summary>
    public class SacramentApplicationQueryDTOValidator: AbstractValidator<SacramentApplicationQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the application list query.
        /// </summary>
        public SacramentApplicationQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.Kind).InclusiveBetween((byte)SacramentApplicationKind.Baptism, SacramentApplicationLimits.KindMax).WithMessage(ParishMessages.SacramentApplicationKindInvalid).When(input => input.Kind is not null);
            RuleFor(input => input.Status).InclusiveBetween((byte)SacramentApplicationState.Pending, SacramentApplicationLimits.StatusMax).WithMessage(ParishMessages.RequestStatusInvalid).When(input => input.Status is not null);
        }
    }
}
