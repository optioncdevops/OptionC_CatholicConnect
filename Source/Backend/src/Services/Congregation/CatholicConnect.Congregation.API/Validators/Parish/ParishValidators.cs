namespace CatholicConnect.Congregation.API.Validators.Parish
{
    /// <summary>
    /// FluentValidation validator for ParishQueryDTO (Parish/GetParishes): the paging rules, a positive presence when given, a link kind 1 or 2, a status 1 or 2 and an
    /// approval 1 to 3.
    /// </summary>
    public class ParishQueryDTOValidator: AbstractValidator<ParishQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the parish link list query.
        /// </summary>
        public ParishQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.PresenceId).GreaterThan(0).WithMessage(CongregationMessages.PresenceInvalid).When(input => input.PresenceId.HasValue);
            RuleFor(input => input.LinkKind).Must(kind => kind is (byte)CongregationLinkKind.ServesIn or (byte)CongregationLinkKind.Entrusted).WithMessage(CongregationMessages.LinkKindInvalid).When(input => input.LinkKind.HasValue);
            RuleFor(input => input.Status).Must(status => status is (byte)CongregationParishStatus.Current or (byte)CongregationParishStatus.Ended).WithMessage(DPCommonMessages.StatusFilterInvalid).When(input => input.Status.HasValue);
            RuleFor(input => input.ApprovalStatus).Must(status => status is >= (byte)CongregationApprovalStatus.Pending and <= (byte)CongregationApprovalStatus.Declined).WithMessage(CongregationMessages.ApprovalStatusInvalid).When(input => input.ApprovalStatus.HasValue);
        }
    }

    /// <summary>
    /// FluentValidation validator for ParishProposeDTO (Parish/ProposeParish): a presence, a parish, a link kind 1 or 2, a start date not in the future and a note of at
    /// most 1000 characters. Entrusted on a women's congregation and an existing link are refused by the procedure (422 / 409).
    /// </summary>
    public class ParishProposeDTOValidator: AbstractValidator<ParishProposeDTO>
    {
        /// <summary>
        /// Declares the rules of the Propose Parish dialog.
        /// </summary>
        public ParishProposeDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.PresenceId).GreaterThan(0).WithMessage(CongregationMessages.TransferDioceseRequired);
            RuleFor(input => input.ParishId).GreaterThan(0).WithMessage(CongregationMessages.ParishRequired);
            RuleFor(input => input.LinkKind).Must(kind => kind is (byte)CongregationLinkKind.ServesIn or (byte)CongregationLinkKind.Entrusted).WithMessage(CongregationMessages.LinkKindInvalid);
            RuleFor(input => input.StartedOn).NotNull().WithMessage(CongregationMessages.StartedOnRequired);
            RuleFor(input => input.Notes).MaximumLength(CongregationLimits.NotesMaxLength).WithMessage(DPCommonMessages.RequestNotesTooLong);
        }
    }
}
