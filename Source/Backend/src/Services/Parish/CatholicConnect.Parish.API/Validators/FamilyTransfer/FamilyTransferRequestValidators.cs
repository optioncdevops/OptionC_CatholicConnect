namespace CatholicConnect.Parish.API.Validators.FamilyTransfer
{
    /// <summary>
    /// FluentValidation validator for FamilyTransferRequestBaseDTO (through the request forms and the correction): a destination, a reason, an optional proposed
    /// date not in the past and the length of the remarks. Whether the destination is a live main parish other than the family's and whether the family has an
    /// active request are business rules of the procedure.
    /// </summary>
    public class FamilyTransferRequestBaseDTOValidator: AbstractValidator<FamilyTransferRequestBaseDTO>
    {
        /// <summary>
        /// Declares the shared rules.
        /// </summary>
        public FamilyTransferRequestBaseDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.ToParishId).GreaterThan(0).WithMessage(ParishMessages.FamilyTransferDestinationRequired);
            RuleFor(input => input.Reason).NotEmpty().WithMessage(ParishMessages.FamilyTransferReasonRequired)
                .Must(reason => reason.Trim().Length > 0).WithMessage(ParishMessages.FamilyTransferReasonRequired)
                .MaximumLength(FamilyTransferLimits.ReasonMaxLength).WithMessage(ParishMessages.FamilyTransferReasonTooLong);
            RuleFor(input => input.ProposedOn).GreaterThanOrEqualTo(_ => DateTime.UtcNow.AddHours(-ParishPlaceLimits.EarliestUtcOffsetHours).Date)
                .WithMessage(ParishMessages.FamilyTransferProposedDatePast).When(input => input.ProposedOn is not null);
            RuleFor(input => input.Remarks).MaximumLength(FamilyTransferLimits.RemarksMaxLength).WithMessage(ParishMessages.FamilyTransferRemarksTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for FamilyTransferRequestDTO (the staff request form): the shared rules and a family.
    /// </summary>
    public class FamilyTransferRequestDTOValidator: AbstractValidator<FamilyTransferRequestDTO>
    {
        /// <summary>
        /// Declares the rules of the staff request form.
        /// </summary>
        public FamilyTransferRequestDTOValidator()
        {
            Include(new FamilyTransferRequestBaseDTOValidator());
            RuleFor(input => input.FamilyId).GreaterThan(0).WithMessage(ParishMessages.FamilyTransferFamilyRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for MyFamilyTransferRequestDTO (the member's request form): the shared rules (the family comes from the token).
    /// </summary>
    public class MyFamilyTransferRequestDTOValidator: AbstractValidator<MyFamilyTransferRequestDTO>
    {
        /// <summary>
        /// Declares the rules of the member's request form.
        /// </summary>
        public MyFamilyTransferRequestDTOValidator()
        {
            Include(new FamilyTransferRequestBaseDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for FamilyTransferUpdateDTO (the correction of a returned request): the shared rules and a request.
    /// </summary>
    public class FamilyTransferUpdateDTOValidator: AbstractValidator<FamilyTransferUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the correction.
        /// </summary>
        public FamilyTransferUpdateDTOValidator()
        {
            Include(new FamilyTransferRequestBaseDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishMessages.FamilyTransferInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for FamilyTransferQueryDTO (the staff list): the shared paging, search and sort rules, a known box and a known status.
    /// </summary>
    public class FamilyTransferQueryDTOValidator: AbstractValidator<FamilyTransferQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public FamilyTransferQueryDTOValidator()
        {
            Include(new PagedQueryDTOValidator());
            RuleFor(query => query.Box).IsInEnum().WithMessage(ParishMessages.FamilyTransferBoxInvalid);
            RuleFor(query => query.Status).IsInEnum().WithMessage(ParishMessages.FamilyTransferStatusInvalid).When(query => query.Status is not null);
        }
    }

    /// <summary>
    /// FluentValidation validator for FamilyTransferDestinationQueryDTO (the destination picker): the shared paging, search and sort rules.
    /// </summary>
    public class FamilyTransferDestinationQueryDTOValidator: AbstractValidator<FamilyTransferDestinationQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the picker query.
        /// </summary>
        public FamilyTransferDestinationQueryDTOValidator()
        {
            Include(new PagedQueryDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for FamilyTransferItemDTO (cancel): a positive request.
    /// </summary>
    public class FamilyTransferItemDTOValidator: AbstractValidator<FamilyTransferItemDTO>
    {
        /// <summary>
        /// Declares the rule of the request.
        /// </summary>
        public FamilyTransferItemDTOValidator()
        {
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishMessages.FamilyTransferInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for FamilyTransferDecisionDTO (approve, accept): a positive request and an optional note of at most
    /// FamilyTransferLimits.NoteMaxLength.
    /// </summary>
    public class FamilyTransferDecisionDTOValidator: AbstractValidator<FamilyTransferDecisionDTO>
    {
        /// <summary>
        /// Declares the rules of an approval or an acceptance.
        /// </summary>
        public FamilyTransferDecisionDTOValidator()
        {
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishMessages.FamilyTransferInvalid);
            RuleFor(input => input.Note).MaximumLength(FamilyTransferLimits.NoteMaxLength).WithMessage(ParishMessages.FamilyTransferNoteTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for FamilyTransferReasonDTO (return, reject): a positive request and a required reason of at most
    /// FamilyTransferLimits.NoteMaxLength.
    /// </summary>
    public class FamilyTransferReasonDTOValidator: AbstractValidator<FamilyTransferReasonDTO>
    {
        /// <summary>
        /// Declares the rules of a return or a rejection.
        /// </summary>
        public FamilyTransferReasonDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishMessages.FamilyTransferInvalid);
            RuleFor(input => input.Note).NotEmpty().WithMessage(ParishMessages.FamilyTransferNoteRequired)
                .Must(note => !string.IsNullOrWhiteSpace(note)).WithMessage(ParishMessages.FamilyTransferNoteRequired)
                .MaximumLength(FamilyTransferLimits.NoteMaxLength).WithMessage(ParishMessages.FamilyTransferNoteTooLong);
        }
    }
}
