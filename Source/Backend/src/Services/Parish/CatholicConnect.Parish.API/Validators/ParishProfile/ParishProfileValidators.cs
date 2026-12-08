namespace CatholicConnect.Parish.API.Validators.ParishProfile
{
    /// <summary>
    /// FluentValidation validator for ParishPlaceBaseDTO: the place rules a parish and a mission parish share (name, patron, the dates, the address, the
    /// phones with at least 10 digits, the e-mail, the website; the United States zip format for country 1). Whether a state belongs to the country and is
    /// required, and whether the e-mail is free, are business rules of the procedures.
    /// </summary>
    public class ParishPlaceBaseDTOValidator: AbstractValidator<ParishPlaceBaseDTO>
    {
        /// <summary>
        /// Declares the shared place rules.
        /// </summary>
        public ParishPlaceBaseDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Name).NotEmpty().WithMessage(ParishMessages.ParishNameRequired).MaximumLength(ParishPlaceLimits.NameMaxLength).WithMessage(ParishMessages.ParishNameTooLong);
            RuleFor(input => input.Patron).NotEmpty().WithMessage(ParishMessages.PatronRequired).MaximumLength(ParishPlaceLimits.NameMaxLength).WithMessage(ParishMessages.PatronTooLong);
            RuleFor(input => input.StartedOn).NotNull().WithMessage(ParishMessages.StartDateRequired).LessThanOrEqualTo(_ => DateTime.UtcNow.AddHours(ParishPlaceLimits.LatestUtcOffsetHours).Date).WithMessage(ParishMessages.StartDateInFuture);
            RuleFor(input => input.EstablishedOn).NotNull().WithMessage(ParishMessages.EstablishmentDateRequired).LessThanOrEqualTo(_ => DateTime.UtcNow.AddHours(ParishPlaceLimits.LatestUtcOffsetHours).Date).WithMessage(ParishMessages.EstablishmentDateInFuture).GreaterThanOrEqualTo(input => input.StartedOn).WithMessage(ParishMessages.EstablishmentBeforeStart).When(input => input.StartedOn is not null, ApplyConditionTo.CurrentValidator);
            RuleFor(input => input.AddressLine1).NotEmpty().WithMessage(ParishMessages.Address1Required).MaximumLength(ParishPlaceLimits.AddressMaxLength).WithMessage(ParishMessages.ParishAddressTooLong);
            RuleFor(input => input.AddressLine2).MaximumLength(ParishPlaceLimits.AddressMaxLength).WithMessage(ParishMessages.ParishAddressTooLong);
            RuleFor(input => input.City).NotEmpty().WithMessage(ParishMessages.CityRequired).MaximumLength(ParishPlaceLimits.CityMaxLength).WithMessage(ParishMessages.ParishCityTooLong);
            RuleFor(input => input.StateId).GreaterThan(0).WithMessage(ParishMessages.StateInvalidValue).When(input => input.StateId is not null);
            RuleFor(input => input.CountryId).GreaterThan(0).WithMessage(ParishMessages.CountryRequired);
            RuleFor(input => input.ZipCode).NotEmpty().WithMessage(ParishMessages.ZipRequired).MaximumLength(ParishPlaceLimits.ZipMaxLength).WithMessage(ParishMessages.ParishZipTooLong);
            RuleFor(input => input.ZipCode).Matches(ProfileLimits.UnitedStatesZipPattern).WithMessage(ParishMessages.ZipInvalidUnitedStates).When(input => input.CountryId == ProfileLimits.UnitedStatesCountryId && !string.IsNullOrEmpty(input.ZipCode));
            RuleFor(input => input.Mobile).NotEmpty().WithMessage(ParishMessages.MobileRequired).MaximumLength(ParishPlaceLimits.PhoneMaxLength).WithMessage(ParishMessages.MobileInvalid).Matches(ProfileLimits.PhonePattern).WithMessage(ParishMessages.MobileInvalid).Must(phone => phone.Count(char.IsDigit) >= ProfileLimits.PhoneMinDigits).WithMessage(ParishMessages.MobileInvalid);
            RuleFor(input => input.Landline).MaximumLength(ParishPlaceLimits.PhoneMaxLength).WithMessage(ParishMessages.LandlineInvalid).Matches(ProfileLimits.PhonePattern).WithMessage(ParishMessages.LandlineInvalid).Must(phone => phone is not null && phone.Count(char.IsDigit) >= ProfileLimits.PhoneMinDigits).WithMessage(ParishMessages.LandlineInvalid).When(input => !string.IsNullOrWhiteSpace(input.Landline));
            RuleFor(input => input.Email).NotEmpty().WithMessage(ParishMessages.ParishEmailRequired).MaximumLength(ParishPlaceLimits.EmailMaxLength).WithMessage(ParishMessages.ParishEmailInvalid).EmailAddress().WithMessage(ParishMessages.ParishEmailInvalid);
            RuleFor(input => input.Website).MaximumLength(ParishPlaceLimits.EmailMaxLength).WithMessage(ParishMessages.WebsiteInvalid).Must(website => Uri.TryCreate(website, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)).WithMessage(ParishMessages.WebsiteInvalid).When(input => !string.IsNullOrEmpty(input.Website));
            RuleFor(input => input.History).MaximumLength(ParishPlaceLimits.HistoryMaxLength).WithMessage(ParishMessages.ParishHistoryTooLong);
            RuleFor(input => input.Notes).MaximumLength(ParishPlaceLimits.NotesMaxLength).WithMessage(ParishMessages.ParishNotesTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for ParishProfileUpdateDTO (the parish profile edit form): the place rules, positive vicariate and parish priest identifiers,
    /// the parish priest in none of the Pastors, Associate Pastors and Assistant Pastors lists, a priest chosen once in those lists, the landmark length and the
    /// logo (PNG or JPEG by its signature and extension, at most 1 MB).
    /// </summary>
    public class ParishProfileUpdateDTOValidator: AbstractValidator<ParishProfileUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the edit form.
        /// </summary>
        public ParishProfileUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new ParishPlaceBaseDTOValidator());
            RuleFor(input => input.VicariateId).GreaterThan(0).WithMessage(ParishMessages.ParishSelectionInvalid).When(input => input.VicariateId is not null);
            RuleFor(input => input.PastorId).GreaterThan(0).WithMessage(ParishMessages.ParishSelectionInvalid).When(input => input.PastorId is not null);
            RuleFor(input => input.Landmark).MaximumLength(ParishPlaceLimits.AddressMaxLength).WithMessage(ParishMessages.LandmarkTooLong);
            RuleFor(input => input).Must(input => input.PastorId is null || !input.PastorIds.Concat(input.AssociatePastorIds).Concat(input.AssistantPastorIds).Contains(input.PastorId.Value)).WithMessage(ParishMessages.ParishPriestInClergy).OverridePropertyName(nameof(ParishProfileUpdateDTO.PastorIds));
            RuleFor(input => input).Must(input => input.PastorIds.Concat(input.AssociatePastorIds).Concat(input.AssistantPastorIds).GroupBy(id => id).All(group => group.Count() == 1)).WithMessage(ParishMessages.ClergyDuplicate).OverridePropertyName(nameof(ParishProfileUpdateDTO.AssistantPastorIds));
            RuleFor(input => input.Logo).Must(logo => logo is not null && logo.Length <= ParishPlaceLimits.LogoMaxBytes).WithMessage(ParishMessages.LogoTooLarge).Must(logo =>
            {
                if (logo is null)
                {
                    return false;
                }

                string extension = Path.GetExtension(logo.FileName);
                Span<byte> header = stackalloc byte[ParishSettingLimits.ImageSignatureLength];
                using var stream = logo.OpenReadStream();
                int read = stream.ReadAtLeast(header, header.Length, throwOnEndOfStream: false);
                ReadOnlySpan<byte> bytes = header[..read];
                bool isPng = bytes.StartsWith(ParishSettingLimits.PngSignature) && string.Equals(extension, ParishSettingLimits.PngExtension, StringComparison.OrdinalIgnoreCase);
                bool isJpeg = bytes.StartsWith(ParishSettingLimits.JpegSignature) && (string.Equals(extension, ParishSettingLimits.JpgExtension, StringComparison.OrdinalIgnoreCase) || string.Equals(extension, ParishSettingLimits.JpegExtension, StringComparison.OrdinalIgnoreCase));
                return isPng || isJpeg;
            }).WithMessage(ParishMessages.LogoInvalidType).When(input => input.Logo is not null);
        }
    }

    /// <summary>
    /// FluentValidation validator for PastorHistoryQueryDTO (the Pastor History grid of the Parish page): the shared paging, search and sort rules.
    /// </summary>
    public class PastorHistoryQueryDTOValidator: AbstractValidator<PastorHistoryQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public PastorHistoryQueryDTOValidator()
        {
            Include(new PagedQueryDTOValidator());
        }
    }
}
