namespace CatholicConnect.Parish.API.Validators.FamilyHead
{
    /// <summary>
    /// FluentValidation validator for FamilyHeadChangeDTO (the Change Head Of Family dialog): the family, the new head, the effective date and the reason.
    /// Whether the member belongs to the family and is eligible is a business rule of the procedure.
    /// </summary>
    public class FamilyHeadChangeDTOValidator: AbstractValidator<FamilyHeadChangeDTO>
    {
        /// <summary>
        /// Declares the rules of the dialog.
        /// </summary>
        public FamilyHeadChangeDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.FamilyId).GreaterThan(0).WithMessage(ParishMessages.FamilyInvalid);
            RuleFor(input => input.MemberId).GreaterThan(0).WithMessage(ParishMessages.NewHeadRequired);
            RuleFor(input => input.EffectiveOn).NotNull().WithMessage(ParishMessages.HeadEffectiveOnRequired).LessThanOrEqualTo(_ => DateTime.UtcNow.AddHours(ParishPlaceLimits.LatestUtcOffsetHours).Date).WithMessage(ParishMessages.HeadEffectiveOnInFuture);
            RuleFor(input => input.Reason).NotEmpty().WithMessage(ParishMessages.HeadChangeReasonRequired).MaximumLength(FamilyLimits.HeadChangeReasonMaxLength).WithMessage(ParishMessages.HeadChangeReasonTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for FamilyHeadIssueQueryDTO (the Head Of Family Report): the shared paging, search and sort rules and a known issue filter.
    /// </summary>
    public class FamilyHeadIssueQueryDTOValidator: AbstractValidator<FamilyHeadIssueQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the report query.
        /// </summary>
        public FamilyHeadIssueQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.IssueType).Must(issue => Enum.IsDefined((FamilyHeadIssueType)issue!.Value)).WithMessage(ParishMessages.HeadIssueTypeInvalid).When(input => input.IssueType is not null);
        }
    }
}
