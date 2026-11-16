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
    /// FluentValidation validator for OrganizationProfileDTO: the required fields, the legacy lengths, the phone characters and the e-mail format. Whether the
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
            RuleFor(input => input.AddressLine1).MaximumLength(OrganizationProfileLimits.AddressMaxLength).WithMessage(EventMessages.OrganizationAddressTooLong);
            RuleFor(input => input.AddressLine2).MaximumLength(OrganizationProfileLimits.AddressMaxLength).WithMessage(EventMessages.OrganizationAddressTooLong);
            RuleFor(input => input.City).MaximumLength(OrganizationProfileLimits.CityMaxLength).WithMessage(EventMessages.OrganizationCityTooLong);
            RuleFor(input => input.StateId).GreaterThan(0).WithMessage(EventMessages.OrganizationStateInvalid).When(input => input.StateId is not null);
            RuleFor(input => input.ZipCode).MaximumLength(OrganizationProfileLimits.ZipMaxLength).WithMessage(EventMessages.OrganizationZipTooLong);
            RuleFor(input => input.CountryId).GreaterThan(0).WithMessage(EventMessages.OrganizationCountryRequired);
            RuleFor(input => input.Phone).NotEmpty().WithMessage(EventMessages.OrganizationPhoneRequired).MaximumLength(OrganizationProfileLimits.PhoneMaxLength).WithMessage(EventMessages.OrganizationPhoneInvalid).Matches(OrganizationProfileLimits.PhonePattern).WithMessage(EventMessages.OrganizationPhoneInvalid);
            RuleFor(input => input.Email).NotEmpty().WithMessage(EventMessages.EmailRequired).MaximumLength(OrganizationProfileLimits.LinkMaxLength).WithMessage(EventMessages.EmailTooLong).EmailAddress().WithMessage(EventMessages.EmailInvalid);
            RuleFor(input => input.WebAddress).MaximumLength(OrganizationProfileLimits.LinkMaxLength).WithMessage(EventMessages.OrganizationLinkTooLong);
            RuleFor(input => input.Twitter).MaximumLength(OrganizationProfileLimits.LinkMaxLength).WithMessage(EventMessages.OrganizationLinkTooLong);
            RuleFor(input => input.Facebook).MaximumLength(OrganizationProfileLimits.LinkMaxLength).WithMessage(EventMessages.OrganizationLinkTooLong);
        }
    }
}
