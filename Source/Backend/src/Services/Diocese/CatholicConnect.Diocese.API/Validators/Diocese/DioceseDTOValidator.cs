namespace CatholicConnect.Diocese.API.Validators.Diocese
{
    /// <summary>
    /// FluentValidation validator for DioceseDTO: the rules of the legacy diocese details form (required fields, the bishop, bishop's secretary,
    /// vicar general and administrator included, lengths equal to the
    /// dbo.Diocese columns, zip code, phone and fax formats (the landline by its country calling code: the US rule for +1, four to fourteen digits for another code, the legacy rule when there is no code), dates not in the future and the establishment date not before the start date).
    /// Whether the chosen people belong to the diocese, and the state to the country, is checked by the procedure.
    /// </summary>
    public partial class DioceseDTOValidator: AbstractValidator<DioceseDTO>
    {
        /// <summary>
        /// Declares the rules of the diocese details form.
        /// </summary>
        public DioceseDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Name).NotEmpty().WithMessage(DioceseMessages.DioceseNameRequired).MaximumLength(DioceseLimits.NameMaxLength).WithMessage(DioceseMessages.DioceseNameTooLong).MustBeNameText(DioceseMessages.NameTextInvalid);
            RuleFor(input => input.Motto).MaximumLength(DioceseLimits.MottoMaxLength).WithMessage(DioceseMessages.MottoTooLong).MustNotContainHtml(DioceseMessages.HtmlTagNotAllowed);
            RuleFor(input => input.BishopId).NotNull().WithMessage(DioceseMessages.BishopRequired).GreaterThan(0).WithMessage(DioceseMessages.PersonInvalid);
            RuleFor(input => input.BishopSecretaryId).NotNull().WithMessage(DioceseMessages.BishopSecretaryRequired).GreaterThan(0).WithMessage(DioceseMessages.PersonInvalid);
            RuleFor(input => input.VicarGeneralId).NotNull().WithMessage(DioceseMessages.VicarRequired).GreaterThan(0).WithMessage(DioceseMessages.PersonInvalid);
            RuleFor(input => input.AdministratorId).NotNull().WithMessage(DioceseMessages.AdministratorRequired).GreaterThan(0).WithMessage(DioceseMessages.PersonInvalid);
            RuleFor(input => input.StartedOn).NotNull().WithMessage(DioceseMessages.StartDateRequired).Must(date => date <= DateTime.UtcNow.AddHours(DateLimits.LatestUtcOffsetHours).Date).WithMessage(DioceseMessages.StartDateInFuture);
            RuleFor(input => input.EstablishedOn).NotNull().WithMessage(DioceseMessages.EstablishmentDateRequired).Must(date => date <= DateTime.UtcNow.AddHours(DateLimits.LatestUtcOffsetHours).Date).WithMessage(DioceseMessages.EstablishmentDateInFuture);
            RuleFor(input => input.EstablishedOn).GreaterThanOrEqualTo(input => input.StartedOn).WithMessage(DioceseMessages.EstablishmentDateBeforeStart).When(input => input.StartedOn.HasValue && input.EstablishedOn.HasValue);
            RuleFor(input => input.AddressLine1).NotEmpty().WithMessage(DioceseMessages.AddressLine1Required).MaximumLength(DioceseLimits.AddressMaxLength).WithMessage(DioceseMessages.AddressTooLong).MustNotContainHtml(DioceseMessages.HtmlTagNotAllowed);
            RuleFor(input => input.AddressLine2).MaximumLength(DioceseLimits.AddressMaxLength).WithMessage(DioceseMessages.AddressTooLong).MustNotContainHtml(DioceseMessages.HtmlTagNotAllowed);
            RuleFor(input => input.City).NotEmpty().WithMessage(DioceseMessages.CityRequired).MaximumLength(DioceseLimits.CityMaxLength).WithMessage(DioceseMessages.CityTooLong).MustBeCityName(DioceseMessages.CityNameInvalid);
            RuleFor(input => input.StateId).GreaterThan(0).WithMessage(DioceseMessages.StateRequired);
            RuleFor(input => input.CountryId).GreaterThan(0).WithMessage(DioceseMessages.CountryRequired);
            RuleFor(input => input.ZipCode).NotEmpty().WithMessage(DioceseMessages.ZipCodeRequired).MaximumLength(DioceseLimits.ZipCodeMaxLength).WithMessage(DioceseMessages.ZipCodeInvalid).Matches(DioceseLimits.ZipCodePattern).WithMessage(DioceseMessages.ZipCodeInvalid).MustBePossibleZipCode(DioceseMessages.ZipCodeImpossible);
            RuleFor(input => input.Email).NotEmpty().WithMessage(DioceseMessages.EmailRequired).MaximumLength(DioceseLimits.EmailMaxLength).WithMessage(DioceseMessages.EmailTooLong).EmailAddress().WithMessage(DioceseMessages.EmailInvalid);
            RuleFor(input => input.Mobile).NotEmpty().WithMessage(DioceseMessages.MobileRequired).MaximumLength(DioceseLimits.PhoneMaxLength).WithMessage(DioceseMessages.MobileInvalid).MustBeUsPhoneNumber(DioceseMessages.PhoneNumberImpossible);
            RuleFor(input => input.LandlineCountryCode).MaximumLength(DioceseLimits.LandlineCountryCodeMaxLength).WithMessage(DioceseMessages.LandlineCountryCodeInvalid).Matches(DioceseLimits.LandlineCountryCodePattern).WithMessage(DioceseMessages.LandlineCountryCodeInvalid).When(input => !string.IsNullOrEmpty(input.LandlineCountryCode));
            RuleFor(input => input.Phone).MaximumLength(DioceseLimits.PhoneMaxLength).WithMessage(DioceseMessages.PhoneInvalid).MustBeUsPhoneNumber(DioceseMessages.PhoneNumberImpossible).When(input => !string.IsNullOrEmpty(input.Phone) && string.IsNullOrEmpty(input.LandlineCountryCode));
            RuleFor(input => input.Phone).Must(phone => phone!.Length <= DioceseLimits.PhoneMaxLength && UsLandlineDigits().IsMatch(ConversionHelper.ToNationalPhoneDigits(phone, DioceseLimits.UsCountryCode) ?? string.Empty) && PhoneCharacters().IsMatch(phone!)).WithMessage(DioceseMessages.PhoneUsInvalid).MustBeUsPhoneNumber(DioceseMessages.PhoneNumberImpossible).When(input => !string.IsNullOrEmpty(input.Phone) && input.LandlineCountryCode == DioceseLimits.UsCountryCode);
            RuleFor(input => input.Phone).Must(phone => phone!.Length <= DioceseLimits.PhoneMaxLength && InternationalLandlineDigits().IsMatch(ConversionHelper.ToNationalPhoneDigits(phone, null) ?? string.Empty) && PhoneCharacters().IsMatch(phone!)).WithMessage(DioceseMessages.PhoneInternationalInvalid).When(input => !string.IsNullOrEmpty(input.Phone) && !string.IsNullOrEmpty(input.LandlineCountryCode) && input.LandlineCountryCode != DioceseLimits.UsCountryCode);
            RuleFor(input => input.Fax).MaximumLength(DioceseLimits.FaxMaxLength).WithMessage(DioceseMessages.FaxInvalid).MustBeUsPhoneNumber(DioceseMessages.PhoneNumberImpossible).When(input => !string.IsNullOrEmpty(input.Fax));
            RuleFor(input => input.Website).MaximumLength(DioceseLimits.WebsiteMaxLength).WithMessage(DioceseMessages.WebsiteInvalid).MustBeWebsiteAddress(DioceseMessages.WebsiteAddressInvalid).When(input => !string.IsNullOrEmpty(input.Website));
            RuleFor(input => input.History).Must(history => ConversionHelper.RichTextToText(history).Length <= DioceseLimits.RichTextMaxLength).WithMessage(DioceseMessages.HistoryTooLong);
            RuleFor(input => input.Notes).Must(notes => ConversionHelper.RichTextToText(notes).Length <= DioceseLimits.RichTextMaxLength).WithMessage(DioceseMessages.NotesTooLong);
            RuleFor(input => input.BishopJoinedOn).Must(date => date is null || date.Value.Date <= DateTime.UtcNow.AddHours(DateLimits.LatestUtcOffsetHours).Date).WithMessage(DioceseMessages.LeadershipJoinedOnInFuture).Must(date => date is null || date.Value.Year >= DateLimits.EarliestYear).WithMessage(DioceseMessages.LeadershipJoinedOnTooEarly);
            RuleFor(input => input.BishopSecretaryJoinedOn).Must(date => date is null || date.Value.Date <= DateTime.UtcNow.AddHours(DateLimits.LatestUtcOffsetHours).Date).WithMessage(DioceseMessages.LeadershipJoinedOnInFuture).Must(date => date is null || date.Value.Year >= DateLimits.EarliestYear).WithMessage(DioceseMessages.LeadershipJoinedOnTooEarly);
            RuleFor(input => input.VicarGeneralJoinedOn).Must(date => date is null || date.Value.Date <= DateTime.UtcNow.AddHours(DateLimits.LatestUtcOffsetHours).Date).WithMessage(DioceseMessages.LeadershipJoinedOnInFuture).Must(date => date is null || date.Value.Year >= DateLimits.EarliestYear).WithMessage(DioceseMessages.LeadershipJoinedOnTooEarly);
            RuleFor(input => input.AdministratorJoinedOn).Must(date => date is null || date.Value.Date <= DateTime.UtcNow.AddHours(DateLimits.LatestUtcOffsetHours).Date).WithMessage(DioceseMessages.LeadershipJoinedOnInFuture).Must(date => date is null || date.Value.Year >= DateLimits.EarliestYear).WithMessage(DioceseMessages.LeadershipJoinedOnTooEarly);
        }

        /// <summary>The characters a typed landline number may hold.</summary>
        [GeneratedRegex(DioceseLimits.PhoneCharactersPattern)]
        private static partial Regex PhoneCharacters();

        /// <summary>A normalised US landline: area code and exchange code starting with 2 to 9, four digits.</summary>
        [GeneratedRegex(DioceseLimits.UsLandlineDigitsPattern)]
        private static partial Regex UsLandlineDigits();

        /// <summary>A normalised landline of another country: four to fourteen digits.</summary>
        [GeneratedRegex(DioceseLimits.InternationalLandlineDigitsPattern)]
        private static partial Regex InternationalLandlineDigits();
    }
}
