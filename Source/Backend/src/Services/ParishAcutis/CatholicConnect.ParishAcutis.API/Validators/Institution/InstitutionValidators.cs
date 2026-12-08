namespace CatholicConnect.ParishAcutis.API.Validators.Institution
{
    /// <summary>
    /// FluentValidation validator for InstitutionQueryDTO: the shared paging, search and sort rules plus valid diocese, owner kind and type filters.
    /// The sort column is whitelisted by the procedure (any other value sorts by name).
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
            RuleFor(input => input.DioceseId).GreaterThan(0).WithMessage(ParishAcutisMessages.InstitutionDioceseIdInvalid).When(input => input.DioceseId.HasValue);
            RuleFor(input => input.SponsorKind).Must(kind => kind is >= (byte)InstitutionOwnerKind.Diocese and <= (byte)InstitutionOwnerKind.IndependentCatholic).WithMessage(ParishAcutisMessages.InstitutionOwnerKindInvalid).When(input => input.SponsorKind.HasValue);
            RuleFor(input => input.InstitutionTypeId).GreaterThan(0).WithMessage(ParishAcutisMessages.InstitutionTypeIdInvalid).When(input => input.InstitutionTypeId.HasValue);
        }
    }
}
