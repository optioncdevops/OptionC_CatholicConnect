namespace CatholicConnect.Diocese.API.Validators.Diocese
{
    /// <summary>
    /// FluentValidation validator for DioceseDTO: the rules of the legacy diocese details form (required fields, the bishop, bishop's secretary,
    /// vicar general and administrator included, lengths equal to the
    /// dbo.Diocese columns, zip code, phone and fax formats, dates not in the future and the establishment date not before the start date).
    /// Whether the chosen people belong to the diocese, and the state to the country, is checked by the procedure.
    /// </summary>
    public class DioceseDTOValidator: AbstractValidator<DioceseDTO>
    {
        /// <summary>
        /// Declares the rules of the diocese details form.
        /// </summary>
        public DioceseDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Name).NotEmpty().WithMessage(DioceseMessages.DioceseNameRequired).MaximumLength(DioceseLimits.NameMaxLength).WithMessage(DioceseMessages.DioceseNameTooLong);
            RuleFor(input => input.Motto).MaximumLength(DioceseLimits.MottoMaxLength).WithMessage(DioceseMessages.MottoTooLong);
            RuleFor(input => input.BishopId).NotNull().WithMessage(DioceseMessages.BishopRequired).GreaterThan(0).WithMessage(DioceseMessages.PersonInvalid);
            RuleFor(input => input.BishopSecretaryId).NotNull().WithMessage(DioceseMessages.BishopSecretaryRequired).GreaterThan(0).WithMessage(DioceseMessages.PersonInvalid);
            RuleFor(input => input.VicarGeneralId).NotNull().WithMessage(DioceseMessages.VicarRequired).GreaterThan(0).WithMessage(DioceseMessages.PersonInvalid);
            RuleFor(input => input.AdministratorId).NotNull().WithMessage(DioceseMessages.AdministratorRequired).GreaterThan(0).WithMessage(DioceseMessages.PersonInvalid);
            RuleFor(input => input.StartedOn).NotNull().WithMessage(DioceseMessages.StartDateRequired).Must(date => date <= DateTime.UtcNow.AddHours(DateLimits.LatestUtcOffsetHours).Date).WithMessage(DioceseMessages.StartDateInFuture);
            RuleFor(input => input.EstablishedOn).NotNull().WithMessage(DioceseMessages.EstablishmentDateRequired).Must(date => date <= DateTime.UtcNow.AddHours(DateLimits.LatestUtcOffsetHours).Date).WithMessage(DioceseMessages.EstablishmentDateInFuture);
            RuleFor(input => input.EstablishedOn).GreaterThanOrEqualTo(input => input.StartedOn).WithMessage(DioceseMessages.EstablishmentDateBeforeStart).When(input => input.StartedOn.HasValue && input.EstablishedOn.HasValue);
            RuleFor(input => input.AddressLine1).NotEmpty().WithMessage(DioceseMessages.AddressLine1Required).MaximumLength(DioceseLimits.AddressMaxLength).WithMessage(DioceseMessages.AddressTooLong);
            RuleFor(input => input.AddressLine2).MaximumLength(DioceseLimits.AddressMaxLength).WithMessage(DioceseMessages.AddressTooLong);
            RuleFor(input => input.City).NotEmpty().WithMessage(DioceseMessages.CityRequired).MaximumLength(DioceseLimits.CityMaxLength).WithMessage(DioceseMessages.CityTooLong);
            RuleFor(input => input.StateId).GreaterThan(0).WithMessage(DioceseMessages.StateRequired);
            RuleFor(input => input.CountryId).GreaterThan(0).WithMessage(DioceseMessages.CountryRequired);
            RuleFor(input => input.ZipCode).NotEmpty().WithMessage(DioceseMessages.ZipCodeRequired).MaximumLength(DioceseLimits.ZipCodeMaxLength).WithMessage(DioceseMessages.ZipCodeInvalid).Matches(DioceseLimits.ZipCodePattern).WithMessage(DioceseMessages.ZipCodeInvalid);
            RuleFor(input => input.Email).NotEmpty().WithMessage(DioceseMessages.EmailRequired).MaximumLength(DioceseLimits.EmailMaxLength).WithMessage(DioceseMessages.EmailTooLong).EmailAddress().WithMessage(DioceseMessages.EmailInvalid);
            RuleFor(input => input.Mobile).NotEmpty().WithMessage(DioceseMessages.MobileRequired).MaximumLength(DioceseLimits.PhoneMaxLength).WithMessage(DioceseMessages.MobileInvalid).Matches(DioceseLimits.PhonePattern).WithMessage(DioceseMessages.MobileInvalid);
            RuleFor(input => input.Phone).MaximumLength(DioceseLimits.PhoneMaxLength).WithMessage(DioceseMessages.PhoneInvalid).Matches(DioceseLimits.PhonePattern).WithMessage(DioceseMessages.PhoneInvalid).When(input => !string.IsNullOrEmpty(input.Phone));
            RuleFor(input => input.Fax).MaximumLength(DioceseLimits.FaxMaxLength).WithMessage(DioceseMessages.FaxInvalid).Matches(DioceseLimits.FaxPattern).WithMessage(DioceseMessages.FaxInvalid).When(input => !string.IsNullOrEmpty(input.Fax));
            RuleFor(input => input.Website).MaximumLength(DioceseLimits.WebsiteMaxLength).WithMessage(DioceseMessages.WebsiteInvalid).Must(website => Uri.TryCreate(website, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)).WithMessage(DioceseMessages.WebsiteInvalid).When(input => !string.IsNullOrEmpty(input.Website));
        }
    }
}
