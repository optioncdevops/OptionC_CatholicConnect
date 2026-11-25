namespace CatholicConnect.ParishAcutis.API.Validators.CongregationProvince
{
    /// <summary>
    /// FluentValidation rules shared by the add and update of a province: the name is required; the address, contact and website are optional with the lengths of the
    /// dbo.CongregationProvince columns; a state needs its country; the e-mail, phone and website must be well formed. Whether the name is free in the congregation
    /// and the state belongs to the country are business rules of the procedure.
    /// </summary>
    public class CongregationProvinceBaseDTOValidator: AbstractValidator<CongregationProvinceBaseDTO>
    {
        /// <summary>
        /// Declares the shared rules of the province form.
        /// </summary>
        public CongregationProvinceBaseDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Name).NotEmpty().WithMessage(ParishAcutisMessages.ProvinceNameRequired).MaximumLength(CongregationLimits.ProvinceNameMaxLength).WithMessage(ParishAcutisMessages.ProvinceNameTooLong);
            RuleFor(input => input.AddressLine1).MaximumLength(CongregationLimits.AddressMaxLength).WithMessage(ParishAcutisMessages.Address1TooLong);
            RuleFor(input => input.AddressLine2).MaximumLength(CongregationLimits.AddressMaxLength).WithMessage(ParishAcutisMessages.Address2TooLong);
            RuleFor(input => input.City).MaximumLength(CongregationLimits.CityMaxLength).WithMessage(ParishAcutisMessages.CityTooLong);
            RuleFor(input => input.ZipCode).MaximumLength(CongregationLimits.ZipMaxLength).WithMessage(ParishAcutisMessages.ZipTooLong);
            RuleFor(input => input.CountryId).GreaterThan(0).WithMessage(ParishAcutisMessages.CountryInvalidValue).When(input => input.CountryId is not null);
            RuleFor(input => input.StateId).GreaterThan(0).WithMessage(ParishAcutisMessages.StateInvalidValue).When(input => input.StateId is not null);
            RuleFor(input => input.CountryId).NotNull().WithMessage(ParishAcutisMessages.StateCountryRequired).When(input => input.StateId is not null);
            RuleFor(input => input.ProvincialSuperior).MaximumLength(CongregationLimits.ProvincialSuperiorMaxLength).WithMessage(ParishAcutisMessages.ProvincialSuperiorTooLong);
            RuleFor(input => input.Email).MaximumLength(CongregationLimits.EmailMaxLength).WithMessage(ParishAcutisMessages.EmailTooLong).EmailAddress().WithMessage(ParishAcutisMessages.EmailInvalid).When(input => !string.IsNullOrEmpty(input.Email));
            RuleFor(input => input.Phone).MaximumLength(CongregationLimits.PhoneMaxLength).WithMessage(ParishAcutisMessages.PhoneInvalid).Matches(UserLimits.PhonePattern).WithMessage(ParishAcutisMessages.PhoneInvalid).Must(phone => phone is not null && phone.Count(char.IsDigit) >= UserLimits.PhoneMinDigits).WithMessage(ParishAcutisMessages.PhoneInvalid).When(input => !string.IsNullOrWhiteSpace(input.Phone));
            RuleFor(input => input.Website).MaximumLength(CongregationLimits.WebsiteMaxLength).WithMessage(ParishAcutisMessages.WebsiteInvalid).Must(website => Uri.TryCreate(website, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)).WithMessage(ParishAcutisMessages.WebsiteInvalid).When(input => !string.IsNullOrEmpty(input.Website));
        }
    }

    /// <summary>
    /// FluentValidation validator for CongregationProvinceDTO (add): the shared rules and the congregation.
    /// </summary>
    public class CongregationProvinceDTOValidator: AbstractValidator<CongregationProvinceDTO>
    {
        /// <summary>
        /// Declares the rules of the add form.
        /// </summary>
        public CongregationProvinceDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new CongregationProvinceBaseDTOValidator());
            RuleFor(input => input.CongregationId).GreaterThan(0).WithMessage(ParishAcutisMessages.CongregationIdRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for CongregationProvinceUpdateDTO (update): the shared rules and the identifier.
    /// </summary>
    public class CongregationProvinceUpdateDTOValidator: AbstractValidator<CongregationProvinceUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the edit form.
        /// </summary>
        public CongregationProvinceUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new CongregationProvinceBaseDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishAcutisMessages.ProvinceIdRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for CongregationProvinceQueryDTO: the shared paging, search and sort rules plus the congregation.
    /// </summary>
    public class CongregationProvinceQueryDTOValidator: AbstractValidator<CongregationProvinceQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public CongregationProvinceQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.CongregationId).GreaterThan(0).WithMessage(ParishAcutisMessages.CongregationIdRequired);
        }
    }
}
