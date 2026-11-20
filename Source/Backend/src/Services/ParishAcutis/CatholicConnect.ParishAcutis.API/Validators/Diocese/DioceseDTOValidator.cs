namespace CatholicConnect.ParishAcutis.API.Validators.Diocese
{
    /// <summary>
    /// FluentValidation rules shared by the add and update of a diocese (the legacy Acutis diocese form with its defects fixed): required code, name,
    /// dates (not in the future, the establishment date not before the start date), address, country, zip, diocese e-mail and mobile number, optional
    /// motto, landline, fax (digits only) and website, the administrator's name, gender and e-mail, and the logo (PNG or JPEG by its signature and
    /// extension, at most 1 MB). Lengths equal the dbo.Diocese and dbo.UserDetails columns. Whether the code, name and e-mail are free and the state fits
    /// the country are business rules of the procedure. The password is checked by the add and update validators. The legacy school system link (owner
    /// decision O15) is both ids or none, each a positive whole number; whether another diocese already uses the legacy diocese is a rule of the procedure.
    /// </summary>
    public class DioceseBaseDTOValidator: AbstractValidator<DioceseBaseDTO>
    {
        /// <summary>
        /// Declares the shared rules of the diocese form.
        /// </summary>
        public DioceseBaseDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Code).NotEmpty().WithMessage(ParishAcutisMessages.DioceseCodeRequired).MaximumLength(DioceseLimits.CodeMaxLength).WithMessage(ParishAcutisMessages.DioceseCodeTooLong);
            RuleFor(input => input.Name).NotEmpty().WithMessage(ParishAcutisMessages.DioceseNameRequired).MaximumLength(DioceseLimits.NameMaxLength).WithMessage(ParishAcutisMessages.DioceseNameTooLong);
            RuleFor(input => input.Motto).MaximumLength(DioceseLimits.MottoMaxLength).WithMessage(ParishAcutisMessages.MottoTooLong);
            RuleFor(input => input.StartedOn).NotNull().WithMessage(ParishAcutisMessages.StartDateRequired).Must(date => date <= DateTime.UtcNow.AddHours(DioceseLimits.LatestUtcOffsetHours).Date).WithMessage(ParishAcutisMessages.StartDateInFuture);
            RuleFor(input => input.EstablishedOn).NotNull().WithMessage(ParishAcutisMessages.EstablishmentDateRequired).Must(date => date <= DateTime.UtcNow.AddHours(DioceseLimits.LatestUtcOffsetHours).Date).WithMessage(ParishAcutisMessages.EstablishmentDateInFuture);
            RuleFor(input => input.EstablishedOn).GreaterThanOrEqualTo(input => input.StartedOn).WithMessage(ParishAcutisMessages.EstablishmentDateBeforeStart).When(input => input.StartedOn.HasValue && input.EstablishedOn.HasValue);
            RuleFor(input => input.AddressLine1).NotEmpty().WithMessage(ParishAcutisMessages.Address1Required).MaximumLength(DioceseLimits.AddressMaxLength).WithMessage(ParishAcutisMessages.Address1TooLong);
            RuleFor(input => input.AddressLine2).MaximumLength(DioceseLimits.AddressMaxLength).WithMessage(ParishAcutisMessages.Address2TooLong);
            RuleFor(input => input.City).NotEmpty().WithMessage(ParishAcutisMessages.CityRequired).MaximumLength(DioceseLimits.CityMaxLength).WithMessage(ParishAcutisMessages.CityTooLong);
            RuleFor(input => input.StateId).GreaterThan(0).WithMessage(ParishAcutisMessages.StateInvalidValue).When(input => input.StateId is not null);
            RuleFor(input => input.CountryId).GreaterThan(0).WithMessage(ParishAcutisMessages.CountryRequired);
            RuleFor(input => input.ZipCode).NotEmpty().WithMessage(ParishAcutisMessages.ZipRequired).MaximumLength(DioceseLimits.ZipMaxLength).WithMessage(ParishAcutisMessages.ZipTooLong);
            RuleFor(input => input.ZipCode).Matches(UserLimits.UnitedStatesZipPattern).WithMessage(ParishAcutisMessages.ZipInvalidUnitedStates).When(input => input.CountryId == UserLimits.UnitedStatesCountryId && !string.IsNullOrEmpty(input.ZipCode));
            RuleFor(input => input.Email).NotEmpty().WithMessage(ParishAcutisMessages.DioceseEmailRequired).MaximumLength(DioceseLimits.EmailMaxLength).WithMessage(ParishAcutisMessages.DioceseEmailTooLong).EmailAddress().WithMessage(ParishAcutisMessages.DioceseEmailInvalid);
            RuleFor(input => input.Mobile).NotEmpty().WithMessage(ParishAcutisMessages.MobileRequired).MaximumLength(DioceseLimits.PhoneMaxLength).WithMessage(ParishAcutisMessages.MobileInvalid).Matches(UserLimits.PhonePattern).WithMessage(ParishAcutisMessages.MobileInvalid).Must(phone => phone.Count(char.IsDigit) >= UserLimits.PhoneMinDigits).WithMessage(ParishAcutisMessages.MobileInvalid);
            RuleFor(input => input.Phone).MaximumLength(DioceseLimits.PhoneMaxLength).WithMessage(ParishAcutisMessages.PhoneInvalid).Matches(UserLimits.PhonePattern).WithMessage(ParishAcutisMessages.PhoneInvalid).Must(phone => phone is not null && phone.Count(char.IsDigit) >= UserLimits.PhoneMinDigits).WithMessage(ParishAcutisMessages.PhoneInvalid).When(input => !string.IsNullOrWhiteSpace(input.Phone));
            RuleFor(input => input.Fax).MaximumLength(DioceseLimits.FaxMaxLength).WithMessage(ParishAcutisMessages.FaxInvalid).Matches(DioceseLimits.FaxPattern).WithMessage(ParishAcutisMessages.FaxInvalid).When(input => !string.IsNullOrEmpty(input.Fax));
            RuleFor(input => input.Website).MaximumLength(DioceseLimits.WebsiteMaxLength).WithMessage(ParishAcutisMessages.WebsiteInvalid).Must(website => Uri.TryCreate(website, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)).WithMessage(ParishAcutisMessages.WebsiteInvalid).When(input => !string.IsNullOrEmpty(input.Website));
            RuleFor(input => input.LegacyDioceseId).NotNull().WithMessage(ParishAcutisMessages.LegacyIdsTogether).When(input => input.LegacyUserId is not null);
            RuleFor(input => input.LegacyUserId).NotNull().WithMessage(ParishAcutisMessages.LegacyIdsTogether).When(input => input.LegacyDioceseId is not null);
            RuleFor(input => input.LegacyDioceseId).InclusiveBetween(DioceseLimits.LegacyIdMinValue, DioceseLimits.LegacyIdMaxValue).WithMessage(ParishAcutisMessages.LegacyDioceseIdInvalid).When(input => input.LegacyDioceseId is not null);
            RuleFor(input => input.LegacyUserId).InclusiveBetween(DioceseLimits.LegacyIdMinValue, DioceseLimits.LegacyIdMaxValue).WithMessage(ParishAcutisMessages.LegacyUserIdInvalid).When(input => input.LegacyUserId is not null);
            RuleFor(input => input.AdminFirstName).NotEmpty().WithMessage(ParishAcutisMessages.FirstNameRequired).MaximumLength(DioceseLimits.AdminNameMaxLength).WithMessage(ParishAcutisMessages.FirstNameTooLong);
            RuleFor(input => input.AdminLastName).NotEmpty().WithMessage(ParishAcutisMessages.LastNameRequired).MaximumLength(DioceseLimits.AdminNameMaxLength).WithMessage(ParishAcutisMessages.LastNameTooLong);
            RuleFor(input => input.AdminGender).NotNull().WithMessage(ParishAcutisMessages.GenderRequired).Must(gender => gender is UserLimits.GenderMale or UserLimits.GenderFemale).WithMessage(ParishAcutisMessages.GenderRequired);
            RuleFor(input => input.AdminEmail).NotEmpty().WithMessage(ParishAcutisMessages.EmailRequired).MaximumLength(AuthenticationLimits.EmailMaxLength).WithMessage(ParishAcutisMessages.EmailTooLong).EmailAddress().WithMessage(ParishAcutisMessages.EmailInvalid);
            RuleFor(input => input.Logo).Must(logo => logo is not null && logo.Length <= DioceseLimits.LogoMaxBytes).WithMessage(ParishAcutisMessages.LogoTooLarge).Must(logo =>
            {
                if (logo is null)
                {
                    return false;
                }

                string extension = Path.GetExtension(logo.FileName);
                Span<byte> header = stackalloc byte[UserLimits.PhotoSignatureLength];
                using var stream = logo.OpenReadStream();
                int read = stream.ReadAtLeast(header, header.Length, throwOnEndOfStream: false);
                ReadOnlySpan<byte> bytes = header[..read];
                bool isPng = bytes.StartsWith(UserLimits.PngSignature) && string.Equals(extension, UserLimits.PngExtension, StringComparison.OrdinalIgnoreCase);
                bool isJpeg = bytes.StartsWith(UserLimits.JpegSignature) && (string.Equals(extension, UserLimits.JpgExtension, StringComparison.OrdinalIgnoreCase) || string.Equals(extension, UserLimits.JpegExtension, StringComparison.OrdinalIgnoreCase));
                return isPng || isJpeg;
            }).WithMessage(ParishAcutisMessages.LogoInvalidType).When(input => input.Logo is not null);
        }
    }

    /// <summary>
    /// FluentValidation validator for DioceseDTO (add): the shared rules plus the password of the administrator account (8 to 40 characters with an
    /// upper-case letter, a lower-case letter, a digit and a special character, the legacy create rule with every special character allowed) typed twice.
    /// </summary>
    public class DioceseDTOValidator: AbstractValidator<DioceseDTO>
    {
        /// <summary>
        /// Declares the rules of the add form.
        /// </summary>
        public DioceseDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new DioceseBaseDTOValidator());
            RuleFor(input => input.Password).NotEmpty().WithMessage(ParishAcutisMessages.PasswordRequired).MinimumLength(AuthenticationLimits.PasswordMinLength).WithMessage(ParishAcutisMessages.UserPasswordTooShort).MaximumLength(AuthenticationLimits.PasswordMaxLength).WithMessage(ParishAcutisMessages.PasswordTooLong).Matches(AuthenticationLimits.PasswordPattern).WithMessage(ParishAcutisMessages.UserPasswordWeak);
            RuleFor(input => input.ConfirmPassword).NotEmpty().WithMessage(ParishAcutisMessages.ConfirmPasswordRequired).Equal(input => input.Password).WithMessage(ParishAcutisMessages.UserPasswordsDoNotMatch);
        }
    }

    /// <summary>
    /// FluentValidation validator for DioceseUpdateDTO (update): the shared rules, the identifier, and the password of the administrator only when a new
    /// one is typed (the same policy as the add form, typed twice); an empty password leaves the current one unchanged.
    /// </summary>
    public class DioceseUpdateDTOValidator: AbstractValidator<DioceseUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the edit form.
        /// </summary>
        public DioceseUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new DioceseBaseDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishAcutisMessages.DioceseIdRequired);
            RuleFor(input => input.Password).MinimumLength(AuthenticationLimits.PasswordMinLength).WithMessage(ParishAcutisMessages.UserPasswordTooShort).MaximumLength(AuthenticationLimits.PasswordMaxLength).WithMessage(ParishAcutisMessages.PasswordTooLong).Matches(AuthenticationLimits.PasswordPattern).WithMessage(ParishAcutisMessages.UserPasswordWeak).When(input => !string.IsNullOrEmpty(input.Password));
            RuleFor(input => input.ConfirmPassword).NotEmpty().WithMessage(ParishAcutisMessages.ConfirmPasswordRequired).Equal(input => input.Password).WithMessage(ParishAcutisMessages.UserPasswordsDoNotMatch).When(input => !string.IsNullOrEmpty(input.Password));
        }
    }

    /// <summary>
    /// FluentValidation validator for DioceseQueryDTO: the shared paging, search and sort rules (PagedQueryDTOValidator).
    /// </summary>
    public class DioceseQueryDTOValidator: AbstractValidator<DioceseQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public DioceseQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for DioceseUserQueryDTO: the shared paging, search and sort rules plus the diocese identifier.
    /// </summary>
    public class DioceseUserQueryDTOValidator: AbstractValidator<DioceseUserQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the users query.
        /// </summary>
        public DioceseUserQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishAcutisMessages.DioceseIdRequired);
        }
    }
}
