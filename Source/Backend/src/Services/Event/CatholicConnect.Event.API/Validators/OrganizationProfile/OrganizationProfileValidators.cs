namespace CatholicConnect.Event.API.Validators.OrganizationProfile
{
    /// <summary>
    /// FluentValidation validator for OrganizationProfileOptionsQueryDTO: the country is not negative (0 lists no states).
    /// </summary>
    public class OrganizationProfileOptionsQueryDTOValidator: AbstractValidator<OrganizationProfileOptionsQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the options query.
        /// </summary>
        public OrganizationProfileOptionsQueryDTOValidator()
        {
            RuleFor(input => input.CountryId).GreaterThanOrEqualTo(0).WithMessage(EventMessages.CountryIdInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for OrganizationProfileDTO: the required fields, the legacy lengths (an address line 1 or a city that is given has a minimum length and letters, so a single character is refused), the phone (the rule of the contact directory: 10 to 15 digits, the same characters, at most 20 as typed), the e-mail format and the web address (an http or https address). Whether the
    /// state belongs to the country and is required are business rules of the procedure.
    /// </summary>
    public class OrganizationProfileDTOValidator: AbstractValidator<OrganizationProfileDTO>
    {
        /// <summary>
        /// Declares the rules of the form.
        /// </summary>
        public OrganizationProfileDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.OrganizationName).NotEmpty().WithMessage(EventMessages.OrganizationNameRequired).MaximumLength(OrganizationProfileLimits.NameMaxLength).WithMessage(EventMessages.OrganizationNameTooLong);
            RuleFor(input => input.AddressLine1).MaximumLength(OrganizationProfileLimits.AddressMaxLength).WithMessage(EventMessages.OrganizationAddressTooLong).MinimumLength(OrganizationProfileLimits.AddressMinLength).WithMessage(EventMessages.OrganizationAddressInvalid).Matches(OrganizationProfileLimits.AddressPattern).WithMessage(EventMessages.OrganizationAddressInvalid).When(input => !string.IsNullOrWhiteSpace(input.AddressLine1));
            RuleFor(input => input.AddressLine2).MaximumLength(OrganizationProfileLimits.AddressMaxLength).WithMessage(EventMessages.OrganizationAddressTooLong);
            RuleFor(input => input.City).MaximumLength(OrganizationProfileLimits.CityMaxLength).WithMessage(EventMessages.OrganizationCityTooLong).MinimumLength(OrganizationProfileLimits.CityMinLength).WithMessage(EventMessages.OrganizationCityInvalid).Matches(OrganizationProfileLimits.CityPattern).WithMessage(EventMessages.OrganizationCityInvalid).When(input => !string.IsNullOrWhiteSpace(input.City));
            RuleFor(input => input.StateId).GreaterThan(0).WithMessage(EventMessages.OrganizationStateInvalid).When(input => input.StateId is not null);
            RuleFor(input => input.ZipCode).MaximumLength(OrganizationProfileLimits.ZipMaxLength).WithMessage(EventMessages.OrganizationZipTooLong);
            RuleFor(input => input.CountryId).GreaterThan(0).WithMessage(EventMessages.OrganizationCountryRequired);
            RuleFor(input => input.Phone).NotEmpty().WithMessage(EventMessages.OrganizationPhoneRequired).Must(phone => phone.Trim().Length <= ContactLimits.PhoneMaxLength).WithMessage(EventMessages.OrganizationPhoneInvalid).Matches(ContactLimits.PhonePattern).WithMessage(EventMessages.OrganizationPhoneInvalid).Must(phone => phone.Count(char.IsAsciiDigit) is >= ContactLimits.PhoneDigitsMin and <= ContactLimits.PhoneDigitsMax).WithMessage(EventMessages.OrganizationPhoneInvalid);
            RuleFor(input => input.Email).NotEmpty().WithMessage(EventMessages.EmailRequired).MaximumLength(OrganizationProfileLimits.LinkMaxLength).WithMessage(EventMessages.EmailTooLong).EmailAddress().WithMessage(EventMessages.EmailInvalid);
            RuleFor(input => input.WebAddress).MaximumLength(OrganizationProfileLimits.LinkMaxLength).WithMessage(EventMessages.OrganizationLinkTooLong).Must(address => Uri.TryCreate(address.Trim(), UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps) && !string.IsNullOrEmpty(uri.Host)).WithMessage(EventMessages.OrganizationWebAddressInvalid).When(input => !string.IsNullOrWhiteSpace(input.WebAddress));
            RuleFor(input => input.Twitter).MaximumLength(OrganizationProfileLimits.LinkMaxLength).WithMessage(EventMessages.OrganizationLinkTooLong);
            RuleFor(input => input.Facebook).MaximumLength(OrganizationProfileLimits.LinkMaxLength).WithMessage(EventMessages.OrganizationLinkTooLong);
            RuleFor(input => input.IndustryId).GreaterThan(0).WithMessage(EventMessages.OrganizationIndustryInvalid).When(input => input.IndustryId is not null);
            RuleFor(input => input.CurrencyCode).Matches("^[A-Za-z]{3}$").WithMessage(EventMessages.CurrencyInvalid).When(input => !string.IsNullOrWhiteSpace(input.CurrencyCode));
            RuleFor(input => input.BusinessTypeId).GreaterThan(0).WithMessage(EventMessages.OrganizationBusinessTypeInvalid).When(input => input.BusinessTypeId is not null);
        }
    }
}
