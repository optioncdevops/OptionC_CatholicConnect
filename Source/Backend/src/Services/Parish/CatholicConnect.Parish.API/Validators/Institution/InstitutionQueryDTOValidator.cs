namespace CatholicConnect.Parish.API.Validators.Institution
{
    /// <summary>
    /// FluentValidation validator for InstitutionQueryDTO (the Institutions list of the Parish portal): the shared paging, search and sort rules, the sort whitelist of the
    /// procedure (name, type, owner, parish, establishedOn, status), a tab (ParishRelation) of 1 to 3, an owner kind of 1 to 4, a valid type and a positive owning presence. The form validators of the
    /// institution pages live in DPCommon.Application.
    /// </summary>
    public class InstitutionQueryDTOValidator: AbstractValidator<InstitutionQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public InstitutionQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.SortBy).Must(sortBy => sortBy is InstitutionRegisterLimits.SortByName or InstitutionRegisterLimits.SortByType or InstitutionRegisterLimits.SortByOwner or InstitutionRegisterLimits.SortByParish or InstitutionRegisterLimits.SortByEstablishedOn or InstitutionRegisterLimits.SortByStatus).WithMessage(ValidationMessages.SortByInvalid).When(input => !string.IsNullOrEmpty(input.SortBy));
            RuleFor(input => input.ParishRelation).Must(relation => relation is >= (byte)InstitutionParishRelation.Owned and <= (byte)InstitutionParishRelation.Supported).WithMessage(DPCommonMessages.SelectionInvalid).When(input => input.ParishRelation.HasValue);
            RuleFor(input => input.SponsorKind).Must(kind => kind is >= (byte)InstitutionSponsorKind.Diocese and <= (byte)InstitutionSponsorKind.IndependentCatholic).WithMessage(DPCommonMessages.SelectionInvalid).When(input => input.SponsorKind.HasValue);
            RuleFor(input => input.InstitutionTypeId).GreaterThan(0).WithMessage(DPCommonMessages.SelectionInvalid).When(input => input.InstitutionTypeId.HasValue);
            RuleFor(input => input.SponsorPresenceId).GreaterThan(0).WithMessage(DPCommonMessages.SelectionInvalid).When(input => input.SponsorPresenceId.HasValue);
        }
    }
}
