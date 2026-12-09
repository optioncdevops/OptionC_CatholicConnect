namespace CatholicConnect.Parish.API.Validators.SacramentRequest
{
    /// <summary>
    /// FluentValidation validator for SacramentRequestDTO: the entry, what is asked (a correction only: certificates are asked through Certificate Requests
    /// since phase 16 step C, decision F8) and the reason (required, column size).
    /// </summary>
    public class SacramentRequestDTOValidator: AbstractValidator<SacramentRequestDTO>
    {
        /// <summary>
        /// Declares the rules of a request about a register entry.
        /// </summary>
        public SacramentRequestDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.EntryId).GreaterThan(0).WithMessage(ParishMessages.SacramentRequestEntryInvalid);
            RuleFor(input => input.RequestFor).Must(value => Enum.IsDefined((SacramentRequestFor)value)).WithMessage(ParishMessages.RequestForInvalid)
                .NotEqual((byte)SacramentRequestFor.Certificate).WithMessage(ParishMessages.SacramentRequestCertificateRetired);
            RuleFor(input => input.Reason).NotEmpty().WithMessage(ParishMessages.RequestReasonRequired).MaximumLength(SacramentRequestLimits.TextMaxLength).WithMessage(ParishMessages.RequestReasonTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for SacramentRequestDecisionDTO: the request and the length of the optional note.
    /// </summary>
    public class SacramentRequestDecisionDTOValidator: AbstractValidator<SacramentRequestDecisionDTO>
    {
        /// <summary>
        /// Declares the rules of an approval.
        /// </summary>
        public SacramentRequestDecisionDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishMessages.SacramentRequestInvalid);
            RuleFor(input => input.Note).MaximumLength(SacramentRequestLimits.TextMaxLength).WithMessage(ParishMessages.DecisionNoteTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for SacramentRequestRejectDTO: the rules of an approval, and the reason of the rejection is required.
    /// </summary>
    public class SacramentRequestRejectDTOValidator: AbstractValidator<SacramentRequestRejectDTO>
    {
        /// <summary>
        /// Declares the rules of a rejection.
        /// </summary>
        public SacramentRequestRejectDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new SacramentRequestDecisionDTOValidator());
            RuleFor(input => input.Note).NotEmpty().WithMessage(ParishMessages.RejectionReasonRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for SacramentRequestQueryDTO: the shared paging, search and sort rules, and the register and status within their ranges.
    /// </summary>
    public class SacramentRequestQueryDTOValidator: AbstractValidator<SacramentRequestQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the request list query.
        /// </summary>
        public SacramentRequestQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.Kind).InclusiveBetween((byte)SacramentRequestKind.Baptism, SacramentRequestLimits.KindMax).WithMessage(ParishMessages.RequestKindInvalid).When(input => input.Kind is not null);
            RuleFor(input => input.Status).InclusiveBetween((byte)SacramentRequestState.Requested, SacramentRequestLimits.StatusMax).WithMessage(ParishMessages.RequestStatusInvalid).When(input => input.Status is not null);
        }
    }
}
