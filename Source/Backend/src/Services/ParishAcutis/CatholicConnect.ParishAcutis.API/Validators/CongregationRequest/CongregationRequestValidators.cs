namespace CatholicConnect.ParishAcutis.API.Validators.CongregationRequest
{
    /// <summary>
    /// FluentValidation validator for CongregationRequestQueryDTO: the shared paging, search and sort rules plus valid status, type and diocese filters.
    /// </summary>
    public class CongregationRequestQueryDTOValidator: AbstractValidator<CongregationRequestQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public CongregationRequestQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.Status).Must(status => status is >= (byte)CongregationRequestStatus.Pending and <= (byte)CongregationRequestStatus.Withdrawn).WithMessage(ParishAcutisMessages.RequestStatusInvalid).When(input => input.Status.HasValue);
            RuleFor(input => input.CongregationType).Must(type => type is (byte)CongregationType.Men or (byte)CongregationType.Women).WithMessage(ParishAcutisMessages.CongregationTypeInvalid).When(input => input.CongregationType.HasValue);
            RuleFor(input => input.DioceseId).GreaterThan(0).WithMessage(ParishAcutisMessages.DioceseIdRequired).When(input => input.DioceseId.HasValue);
        }
    }

    /// <summary>
    /// FluentValidation validator for CongregationRequestApproveDTO: the request is given and a linked congregation, when one is chosen, is a valid identifier.
    /// Whether the request is pending and the congregation is of the same type are business rules of the procedure.
    /// </summary>
    public class CongregationRequestApproveDTOValidator: AbstractValidator<CongregationRequestApproveDTO>
    {
        /// <summary>
        /// Declares the rules of the approval.
        /// </summary>
        public CongregationRequestApproveDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishAcutisMessages.RequestIdRequired);
            RuleFor(input => input.CongregationId).GreaterThan(0).WithMessage(ParishAcutisMessages.CongregationIdRequired).When(input => input.CongregationId.HasValue);
        }
    }

    /// <summary>
    /// FluentValidation validator for CongregationRequestRejectDTO: the request is given and the note is required, at most 500 characters.
    /// </summary>
    public class CongregationRequestRejectDTOValidator: AbstractValidator<CongregationRequestRejectDTO>
    {
        /// <summary>
        /// Declares the rules of the rejection.
        /// </summary>
        public CongregationRequestRejectDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishAcutisMessages.RequestIdRequired);
            RuleFor(input => input.ReviewNote).NotEmpty().WithMessage(ParishAcutisMessages.ReviewNoteRequired).MaximumLength(CongregationLimits.ReviewNoteMaxLength).WithMessage(ParishAcutisMessages.ReviewNoteTooLong);
        }
    }
}
