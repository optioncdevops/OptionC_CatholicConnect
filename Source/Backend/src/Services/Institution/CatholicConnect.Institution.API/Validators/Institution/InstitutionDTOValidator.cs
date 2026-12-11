namespace CatholicConnect.Institution.API.Validators.Institution
{
    /// <summary>
    /// FluentValidation validator for InstitutionDTO (the Institution Profile form, IN22): every field is optional; the lengths equal dbo.Institution; a state needs its country;
    /// the United States zip format for country 1; a phone of at least 10 digits; a valid e-mail; an http or https website; the logo is a PNG or JPEG by its extension AND its
    /// first bytes and at most 1 MB. Whether the country is active and the state belongs to it are rules of the procedure (-4, -5, -6).
    /// </summary>
    public class InstitutionDTOValidator: AbstractValidator<InstitutionDTO>
    {
        /// <summary>
        /// Declares the rules of the Institution Profile form.
        /// </summary>
        public InstitutionDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.AddressLine1).MaximumLength(InstitutionProfileLimits.AddressMaxLength).WithMessage(InstitutionProfileMessages.AddressTooLong);
            RuleFor(input => input.AddressLine2).MaximumLength(InstitutionProfileLimits.AddressMaxLength).WithMessage(InstitutionProfileMessages.AddressTooLong);
            RuleFor(input => input.City).MaximumLength(InstitutionProfileLimits.CityMaxLength).WithMessage(InstitutionProfileMessages.CityTooLong);
            RuleFor(input => input.CountryId).GreaterThan(0).WithMessage(InstitutionProfileMessages.SelectionInvalid).When(input => input.CountryId.HasValue);
            RuleFor(input => input.StateId).GreaterThan(0).WithMessage(InstitutionProfileMessages.SelectionInvalid).Must((input, _) => input.CountryId.HasValue).WithMessage(InstitutionProfileMessages.CountryRequiredForState).When(input => input.StateId.HasValue);
            RuleFor(input => input.ZipCode).MaximumLength(InstitutionProfileLimits.ZipMaxLength).WithMessage(InstitutionProfileMessages.ZipTooLong);
            RuleFor(input => input.ZipCode).Matches(InstitutionProfileLimits.UnitedStatesZipPattern).WithMessage(InstitutionProfileMessages.ZipInvalidUnitedStates).When(input => input.CountryId == InstitutionProfileLimits.UnitedStatesCountryId && !string.IsNullOrWhiteSpace(input.ZipCode));
            RuleFor(input => input.Phone).MaximumLength(InstitutionProfileLimits.PhoneMaxLength).WithMessage(InstitutionProfileMessages.PhoneInvalid).Matches(InstitutionProfileLimits.PhonePattern).WithMessage(InstitutionProfileMessages.PhoneInvalid).Must(phone => phone is not null && phone.Count(char.IsDigit) >= InstitutionProfileLimits.PhoneMinDigits).WithMessage(InstitutionProfileMessages.PhoneInvalid).When(input => !string.IsNullOrWhiteSpace(input.Phone));
            RuleFor(input => input.Email).MaximumLength(InstitutionProfileLimits.EmailMaxLength).WithMessage(InstitutionProfileMessages.EmailInvalid).EmailAddress().WithMessage(InstitutionProfileMessages.EmailInvalid).When(input => !string.IsNullOrWhiteSpace(input.Email));
            RuleFor(input => input.Website).MaximumLength(InstitutionProfileLimits.WebsiteMaxLength).WithMessage(InstitutionProfileMessages.WebsiteInvalid).Must(website => Uri.TryCreate(website, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)).WithMessage(InstitutionProfileMessages.WebsiteInvalid).When(input => !string.IsNullOrWhiteSpace(input.Website));
            RuleFor(input => input.Motto).MaximumLength(InstitutionProfileLimits.MottoMaxLength).WithMessage(InstitutionProfileMessages.MottoTooLong);
            RuleFor(input => input.Vision).MaximumLength(InstitutionProfileLimits.StatementMaxLength).WithMessage(InstitutionProfileMessages.VisionTooLong);
            RuleFor(input => input.Mission).MaximumLength(InstitutionProfileLimits.StatementMaxLength).WithMessage(InstitutionProfileMessages.MissionTooLong);
            RuleFor(input => input.Logo).Must(logo => logo is not null && logo.Length <= InstitutionProfileLimits.LogoMaxBytes).WithMessage(InstitutionProfileMessages.LogoTooLarge).Must(logo =>
            {
                if (logo is null || logo.Length == 0)
                {
                    return false;
                }

                byte[] header = new byte[CongregationLimits.SignatureLength];
                using var stream = logo.OpenReadStream();
                int read = stream.ReadAtLeast(header, header.Length, throwOnEndOfStream: false);
                string? contentType = CongregationLimits.DocumentContentType(logo.FileName, header.AsSpan(0, read));
                return contentType is CongregationLimits.PngContentType or CongregationLimits.JpegContentType;
            }).WithMessage(InstitutionProfileMessages.LogoInvalidType).When(input => input.Logo is not null);
        }
    }
}
