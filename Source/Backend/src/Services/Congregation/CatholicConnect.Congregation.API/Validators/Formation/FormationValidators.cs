namespace CatholicConnect.Congregation.API.Validators.Formation
{
    /// <summary>
    /// FluentValidation validator for FormationQueryDTO (Formation/GetFormation): the paging rules, positive presence and stage when given.
    /// </summary>
    public class FormationQueryDTOValidator: AbstractValidator<FormationQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the formation list query.
        /// </summary>
        public FormationQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.PresenceId).GreaterThan(0).WithMessage(CongregationMessages.PresenceInvalid).When(input => input.PresenceId.HasValue);
            RuleFor(input => input.FormationStageId).GreaterThan(0).WithMessage(DPCommonMessages.SelectionInvalid).When(input => input.FormationStageId.HasValue);
        }
    }

    /// <summary>
    /// FluentValidation validator for FormationRowDTO (Formation/SaveMemberFormation): a member, a positive row id when given, a stage, institution and head (required,
    /// limited), both dates not in the future and in order, a place of at most 150 characters.
    /// </summary>
    public class FormationRowDTOValidator: AbstractValidator<FormationRowDTO>
    {
        /// <summary>
        /// Declares the rules of the formation dialog.
        /// </summary>
        public FormationRowDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.MemberId).GreaterThan(0).WithMessage(DPCommonMessages.MemberRequired);
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(DPCommonMessages.SelectionInvalid).When(input => input.Id.HasValue);
            RuleFor(input => input.FormationStageId).GreaterThan(0).WithMessage(DPCommonMessages.FormationStageRequired);
            RuleFor(input => input.Institution).Must(text => !string.IsNullOrWhiteSpace(text)).WithMessage(CongregationMessages.InstitutionRequired).MaximumLength(CongregationPortalLimits.InstitutionMaxLength).WithMessage(CongregationMessages.InstitutionTooLong);
            RuleFor(input => input.HeadOfInstitution).Must(text => !string.IsNullOrWhiteSpace(text)).WithMessage(CongregationMessages.HeadOfInstitutionRequired).MaximumLength(CongregationPortalLimits.HeadOfInstitutionMaxLength).WithMessage(CongregationMessages.HeadOfInstitutionTooLong);
            RuleFor(input => input.DateFrom).NotNull().WithMessage(DPCommonMessages.FormationDatesRequired).LessThanOrEqualTo(_ => DateTime.UtcNow.AddHours(CongregationLimits.LatestUtcOffsetHours).Date).WithMessage(DPCommonMessages.FormationDateInFuture);
            RuleFor(input => input.DateTo).NotNull().WithMessage(DPCommonMessages.FormationDatesRequired).LessThanOrEqualTo(_ => DateTime.UtcNow.AddHours(CongregationLimits.LatestUtcOffsetHours).Date).WithMessage(DPCommonMessages.FormationDateInFuture);
            RuleFor(input => input.DateTo).GreaterThanOrEqualTo(input => input.DateFrom).WithMessage(DPCommonMessages.FormationDateOrder).When(input => input.DateFrom.HasValue && input.DateTo.HasValue);
            RuleFor(input => input.Place).MaximumLength(CongregationPortalLimits.PlaceMaxLength).WithMessage(CongregationMessages.PlaceTooLong);
        }
    }
}
