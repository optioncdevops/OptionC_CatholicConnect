namespace CatholicConnect.ParishAcutis.API.Validators.Parish
{
    /// <summary>
    /// FluentValidation rules shared by the add and update of a parish (the legacy Acutis parish form with its defects fixed): required code, name, patron,
    /// dates (not in the future, the establishment date not before the start date), address, state (only a positive identifier when given: whether the country has states is checked by the procedure), country, zip, mobile number and parish e-mail (decision
    /// DEC-7: required), optional landline (now really checked, legacy defect F-9) and website, no "letters only" restriction on the names, and the logo (PNG
    /// or JPEG by its signature and extension, at most 1 MB). Lengths equal the dbo.Parish columns. Whether the code, e-mails are free and the state fits the
    /// country are business rules of the procedure. The administrator account is checked by the add validator only.
    /// </summary>
    public class ParishBaseDTOValidator: AbstractValidator<ParishBaseDTO>
    {
        /// <summary>
        /// Declares the shared rules of the parish form.
        /// </summary>
        public ParishBaseDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Code).NotEmpty().WithMessage(ParishAcutisMessages.ParishCodeRequired).MaximumLength(ParishLimits.CodeMaxLength).WithMessage(ParishAcutisMessages.ParishCodeTooLong);
            RuleFor(input => input.Name).NotEmpty().WithMessage(ParishAcutisMessages.ParishNameRequired).MaximumLength(ParishLimits.NameMaxLength).WithMessage(ParishAcutisMessages.ParishNameTooLong);
            RuleFor(input => input.Patron).NotEmpty().WithMessage(ParishAcutisMessages.PatronRequired).MaximumLength(ParishLimits.NameMaxLength).WithMessage(ParishAcutisMessages.PatronTooLong);
            RuleFor(input => input.StartedOn).Must(date => date <= DateTime.UtcNow.AddHours(ParishLimits.LatestUtcOffsetHours).Date).WithMessage(ParishAcutisMessages.StartDateInFuture).When(input => input.StartedOn.HasValue);
            RuleFor(input => input.EstablishedOn).Must(date => date <= DateTime.UtcNow.AddHours(ParishLimits.LatestUtcOffsetHours).Date).WithMessage(ParishAcutisMessages.EstablishmentDateInFuture).When(input => input.EstablishedOn.HasValue);
            RuleFor(input => input.EstablishedOn).GreaterThanOrEqualTo(input => input.StartedOn).WithMessage(ParishAcutisMessages.EstablishmentDateBeforeStart).When(input => input.StartedOn.HasValue && input.EstablishedOn.HasValue);
            RuleFor(input => input.ParishPriest).MaximumLength(ParishLimits.ParishPriestMaxLength).WithMessage(ParishAcutisMessages.ParishPriestTooLong);
            RuleFor(input => input.CustomersType).IsInEnum().WithMessage(ParishAcutisMessages.CustomersTypeInvalid);
            RuleFor(input => input.AddressLine1).NotEmpty().WithMessage(ParishAcutisMessages.Address1Required).MaximumLength(ParishLimits.TextMaxLength).WithMessage(ParishAcutisMessages.Address1TooLong);
            RuleFor(input => input.AddressLine2).MaximumLength(ParishLimits.TextMaxLength).WithMessage(ParishAcutisMessages.Address2TooLong);
            RuleFor(input => input.City).NotEmpty().WithMessage(ParishAcutisMessages.CityRequired).MaximumLength(ParishLimits.CityMaxLength).WithMessage(ParishAcutisMessages.CityTooLong);
            RuleFor(input => input.StateId).GreaterThan(0).WithMessage(ParishAcutisMessages.StateInvalidValue).When(input => input.StateId is not null);
            RuleFor(input => input.CountryId).GreaterThan(0).WithMessage(ParishAcutisMessages.CountryRequired);
            RuleFor(input => input.ZipCode).NotEmpty().WithMessage(ParishAcutisMessages.ZipRequired).MaximumLength(ParishLimits.ZipMaxLength).WithMessage(ParishAcutisMessages.ZipTooLong);
            RuleFor(input => input.ZipCode).Matches(UserLimits.UnitedStatesZipPattern).WithMessage(ParishAcutisMessages.ZipInvalidUnitedStates).When(input => input.CountryId == UserLimits.UnitedStatesCountryId && !string.IsNullOrEmpty(input.ZipCode));
            RuleFor(input => input.Mobile).NotEmpty().WithMessage(ParishAcutisMessages.MobileRequired).MaximumLength(ParishLimits.PhoneMaxLength).WithMessage(ParishAcutisMessages.MobileInvalid).Matches(UserLimits.PhonePattern).WithMessage(ParishAcutisMessages.MobileInvalid).Must(phone => phone.Count(char.IsDigit) >= UserLimits.PhoneMinDigits).WithMessage(ParishAcutisMessages.MobileInvalid);
            RuleFor(input => input.Landline).MaximumLength(ParishLimits.PhoneMaxLength).WithMessage(ParishAcutisMessages.PhoneInvalid).Matches(UserLimits.PhonePattern).WithMessage(ParishAcutisMessages.PhoneInvalid).Must(phone => phone is not null && phone.Count(char.IsDigit) >= UserLimits.PhoneMinDigits).WithMessage(ParishAcutisMessages.PhoneInvalid).When(input => !string.IsNullOrWhiteSpace(input.Landline));
            RuleFor(input => input.Email).NotEmpty().WithMessage(ParishAcutisMessages.ParishEmailRequired).MaximumLength(ParishLimits.TextMaxLength).WithMessage(ParishAcutisMessages.ParishEmailTooLong).EmailAddress().WithMessage(ParishAcutisMessages.ParishEmailInvalid);
            RuleFor(input => input.Website).MaximumLength(ParishLimits.TextMaxLength).WithMessage(ParishAcutisMessages.WebsiteInvalid).Must(website => Uri.TryCreate(website, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)).WithMessage(ParishAcutisMessages.WebsiteInvalid).When(input => !string.IsNullOrEmpty(input.Website));
            RuleFor(input => input.Logo).Must(logo => logo is not null && logo.Length <= ParishLimits.LogoMaxBytes).WithMessage(ParishAcutisMessages.LogoTooLarge).Must(logo =>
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
    /// FluentValidation validator for ParishDTO (add): the shared rules, the diocese, the parish priest, pastors and clergy selections (valid identifiers, at
    /// most 100 per list, nobody chosen twice, the parish priest not also one of the pastors) and the administrator account: name, gender and e-mail (lengths of dbo.UserDetails) and the password (8 to 40 characters with
    /// an upper-case letter, a lower-case letter, a digit and a special character, the legacy create rule with every special character allowed) typed twice.
    /// </summary>
    public class ParishDTOValidator: AbstractValidator<ParishDTO>
    {
        /// <summary>
        /// Declares the rules of the add form.
        /// </summary>
        public ParishDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new ParishBaseDTOValidator());
            RuleFor(input => input.DioceseId).GreaterThan(0).WithMessage(ParishAcutisMessages.ParishDioceseRequired);
            RuleFor(input => input.PastorId).GreaterThan(0).WithMessage(ParishAcutisMessages.ParishPersonInvalidValue).When(input => input.PastorId.HasValue);
            RuleFor(input => input.AssociatePastorIds).Must(ids => ids is not null && ids.Count <= ParishLimits.ClergyMaxCount && ids.All(id => id > 0)).WithMessage(ParishAcutisMessages.ParishPersonInvalidValue);
            RuleFor(input => input.AssistantPastorIds).Must(ids => ids is not null && ids.Count <= ParishLimits.ClergyMaxCount && ids.All(id => id > 0)).WithMessage(ParishAcutisMessages.ParishPersonInvalidValue);
            RuleFor(input => input.PastorIds).Must(ids => ids is not null && ids.Count <= ParishLimits.ClergyMaxCount && ids.All(id => id > 0)).WithMessage(ParishAcutisMessages.ParishPersonInvalidValue);
            RuleFor(input => input.PastorIds).Must((input, ids) => !input.PastorId.HasValue || ids is null || !ids.Contains(input.PastorId.Value)).WithMessage(ParishAcutisMessages.ParishPriestAlsoPastor);
            RuleFor(input => input).Must(input => input.AssociatePastorIds.Concat(input.AssistantPastorIds).Concat(input.PastorIds).Concat(input.PastorId.HasValue ? [input.PastorId.Value] : []).GroupBy(id => id).All(group => group.Count() == 1)).WithName(nameof(ParishDTO.AssociatePastorIds)).WithMessage(ParishAcutisMessages.ParishClergyDuplicate).When(input => input.AssociatePastorIds is not null && input.AssistantPastorIds is not null && input.PastorIds is not null && !(input.PastorId.HasValue && input.PastorIds.Contains(input.PastorId.Value)));
            RuleFor(input => input.AdminFirstName).NotEmpty().WithMessage(ParishAcutisMessages.FirstNameRequired).MaximumLength(ParishLimits.AdminNameMaxLength).WithMessage(ParishAcutisMessages.FirstNameTooLong);
            RuleFor(input => input.AdminLastName).NotEmpty().WithMessage(ParishAcutisMessages.LastNameRequired).MaximumLength(ParishLimits.AdminNameMaxLength).WithMessage(ParishAcutisMessages.LastNameTooLong);
            RuleFor(input => input.AdminGender).NotNull().WithMessage(ParishAcutisMessages.GenderRequired).Must(gender => gender is UserLimits.GenderMale or UserLimits.GenderFemale).WithMessage(ParishAcutisMessages.GenderRequired);
            RuleFor(input => input.AdminEmail).NotEmpty().WithMessage(ParishAcutisMessages.EmailRequired).MaximumLength(AuthenticationLimits.EmailMaxLength).WithMessage(ParishAcutisMessages.EmailTooLong).EmailAddress().WithMessage(ParishAcutisMessages.EmailInvalid);
            RuleFor(input => input.Password).NotEmpty().WithMessage(ParishAcutisMessages.PasswordRequired).MinimumLength(AuthenticationLimits.PasswordMinLength).WithMessage(ParishAcutisMessages.UserPasswordTooShort).MaximumLength(AuthenticationLimits.PasswordMaxLength).WithMessage(ParishAcutisMessages.PasswordTooLong).Matches(AuthenticationLimits.PasswordPattern).WithMessage(ParishAcutisMessages.UserPasswordWeak);
            RuleFor(input => input.ConfirmPassword).NotEmpty().WithMessage(ParishAcutisMessages.ConfirmPasswordRequired).Equal(input => input.Password).WithMessage(ParishAcutisMessages.UserPasswordsDoNotMatch);
        }
    }

    /// <summary>
    /// FluentValidation validator for ParishUpdateDTO (update): the shared rules and the identifier. An update carries no administrator account (owner request
    /// 2026-11-26: it is asked for only when a parish is added), so nothing of the account is checked here.
    /// </summary>
    public class ParishUpdateDTOValidator: AbstractValidator<ParishUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the edit form.
        /// </summary>
        public ParishUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new ParishBaseDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishAcutisMessages.ParishIdRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for ParishQueryDTO: the shared paging, search and sort rules (PagedQueryDTOValidator) and a valid diocese filter.
    /// </summary>
    public class ParishQueryDTOValidator: AbstractValidator<ParishQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public ParishQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.DioceseId).GreaterThan(0).WithMessage(ParishAcutisMessages.ParishDioceseRequired).When(input => input.DioceseId.HasValue);
            RuleFor(input => input.CustomersType).IsInEnum().WithMessage(ParishAcutisMessages.CustomersTypeInvalid).When(input => input.CustomersType.HasValue);
        }
    }

    /// <summary>
    /// FluentValidation validator for ParishUserQueryDTO: the shared paging, search and sort rules plus the parish identifier.
    /// </summary>
    public class ParishUserQueryDTOValidator: AbstractValidator<ParishUserQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the users query.
        /// </summary>
        public ParishUserQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishAcutisMessages.ParishIdRequired);
        }
    }
}
