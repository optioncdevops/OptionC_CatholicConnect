namespace CatholicConnect.ParishAcutis.API.Validators.User
{
    /// <summary>
    /// FluentValidation rules shared by the add and update of an Acutis user (the legacy user form with its defects fixed): required names,
    /// gender, mobile and work phone, address, country and zip, optional middle name and home phone, the e-mail, the role, and the photo
    /// (PNG or JPEG by its signature and extension, at most 1 MB). Lengths equal the ParishAcutis.UserDetails columns.
    /// Whether the role is an Acutis role, the state fits the country and the e-mail is free are business rules of the procedure.
    /// </summary>
    public class UserBaseDTOValidator: AbstractValidator<UserBaseDTO>
    {
        /// <summary>
        /// Declares the shared rules of the user form.
        /// </summary>
        public UserBaseDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.FirstName).NotEmpty().WithMessage(ParishAcutisMessages.FirstNameRequired).MaximumLength(UserLimits.FirstNameMaxLength).WithMessage(ParishAcutisMessages.FirstNameTooLong);
            RuleFor(input => input.MiddleName).MaximumLength(UserLimits.MiddleNameMaxLength).WithMessage(ParishAcutisMessages.MiddleNameTooLong);
            RuleFor(input => input.LastName).NotEmpty().WithMessage(ParishAcutisMessages.LastNameRequired).MaximumLength(UserLimits.LastNameMaxLength).WithMessage(ParishAcutisMessages.LastNameTooLong);
            RuleFor(input => input.Gender).NotNull().WithMessage(ParishAcutisMessages.GenderRequired).Must(gender => gender is UserLimits.GenderMale or UserLimits.GenderFemale).WithMessage(ParishAcutisMessages.GenderRequired);
            RuleFor(input => input.HomePhone).MaximumLength(UserLimits.PhoneMaxLength).WithMessage(ParishAcutisMessages.HomePhoneInvalid).Matches(UserLimits.PhonePattern).WithMessage(ParishAcutisMessages.HomePhoneInvalid).Must(phone => phone is not null && phone.Count(char.IsDigit) >= UserLimits.PhoneMinDigits).WithMessage(ParishAcutisMessages.HomePhoneInvalid).When(input => !string.IsNullOrWhiteSpace(input.HomePhone));
            RuleFor(input => input.CellPhone).NotEmpty().WithMessage(ParishAcutisMessages.MobileRequired).MaximumLength(UserLimits.PhoneMaxLength).WithMessage(ParishAcutisMessages.MobileInvalid).Matches(UserLimits.PhonePattern).WithMessage(ParishAcutisMessages.MobileInvalid).Must(phone => phone.Count(char.IsDigit) >= UserLimits.PhoneMinDigits).WithMessage(ParishAcutisMessages.MobileInvalid);
            RuleFor(input => input.OfficePhone).NotEmpty().WithMessage(ParishAcutisMessages.WorkPhoneRequired).MaximumLength(UserLimits.PhoneMaxLength).WithMessage(ParishAcutisMessages.WorkPhoneInvalid).Matches(UserLimits.PhonePattern).WithMessage(ParishAcutisMessages.WorkPhoneInvalid).Must(phone => phone.Count(char.IsDigit) >= UserLimits.PhoneMinDigits).WithMessage(ParishAcutisMessages.WorkPhoneInvalid);
            RuleFor(input => input.Address1).NotEmpty().WithMessage(ParishAcutisMessages.Address1Required).MaximumLength(UserLimits.AddressMaxLength).WithMessage(ParishAcutisMessages.Address1TooLong);
            RuleFor(input => input.Address2).MaximumLength(UserLimits.AddressMaxLength).WithMessage(ParishAcutisMessages.Address2TooLong);
            RuleFor(input => input.City).NotEmpty().WithMessage(ParishAcutisMessages.CityRequired).MaximumLength(UserLimits.CityMaxLength).WithMessage(ParishAcutisMessages.CityTooLong);
            RuleFor(input => input.StateId).GreaterThan(0).WithMessage(ParishAcutisMessages.StateInvalidValue).When(input => input.StateId is not null);
            RuleFor(input => input.CountryId).GreaterThan(0).WithMessage(ParishAcutisMessages.CountryRequired);
            RuleFor(input => input.ZipCode).NotEmpty().WithMessage(ParishAcutisMessages.ZipRequired).MaximumLength(UserLimits.ZipMaxLength).WithMessage(ParishAcutisMessages.ZipTooLong);
            RuleFor(input => input.ZipCode).Matches(UserLimits.UnitedStatesZipPattern).WithMessage(ParishAcutisMessages.ZipInvalidUnitedStates).When(input => input.CountryId == UserLimits.UnitedStatesCountryId && !string.IsNullOrEmpty(input.ZipCode));
            RuleFor(input => input.Email).NotEmpty().WithMessage(ParishAcutisMessages.EmailRequired).MaximumLength(AuthenticationLimits.EmailMaxLength).WithMessage(ParishAcutisMessages.EmailTooLong).EmailAddress().WithMessage(ParishAcutisMessages.EmailInvalid);
            RuleFor(input => input.RoleId).GreaterThan(0).WithMessage(ParishAcutisMessages.RoleRequired);
            RuleFor(input => input.Photo).Must(photo => photo is not null && photo.Length <= UserLimits.PhotoMaxBytes).WithMessage(ParishAcutisMessages.PhotoTooLarge).Must(photo =>
            {
                if (photo is null)
                {
                    return false;
                }

                string extension = Path.GetExtension(photo.FileName);
                Span<byte> header = stackalloc byte[UserLimits.PhotoSignatureLength];
                using var stream = photo.OpenReadStream();
                int read = stream.ReadAtLeast(header, header.Length, throwOnEndOfStream: false);
                ReadOnlySpan<byte> bytes = header[..read];
                bool isPng = bytes.StartsWith(UserLimits.PngSignature) && string.Equals(extension, UserLimits.PngExtension, StringComparison.OrdinalIgnoreCase);
                bool isJpeg = bytes.StartsWith(UserLimits.JpegSignature) && (string.Equals(extension, UserLimits.JpgExtension, StringComparison.OrdinalIgnoreCase) || string.Equals(extension, UserLimits.JpegExtension, StringComparison.OrdinalIgnoreCase));
                return isPng || isJpeg;
            }).WithMessage(ParishAcutisMessages.PhotoInvalidType).When(input => input.Photo is not null);
        }
    }

    /// <summary>
    /// FluentValidation validator for UserDTO (add): the shared rules plus the password of the new user (8 to 40 characters with an upper-case
    /// letter, a lower-case letter, a digit and a special character, the legacy create rule) typed twice.
    /// </summary>
    public class UserDTOValidator: AbstractValidator<UserDTO>
    {
        /// <summary>
        /// Declares the rules of the add form.
        /// </summary>
        public UserDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new UserBaseDTOValidator());
            RuleFor(input => input.Password).NotEmpty().WithMessage(ParishAcutisMessages.PasswordRequired).MinimumLength(AuthenticationLimits.PasswordMinLength).WithMessage(ParishAcutisMessages.UserPasswordTooShort).MaximumLength(AuthenticationLimits.PasswordMaxLength).WithMessage(ParishAcutisMessages.PasswordTooLong).Matches(AuthenticationLimits.PasswordPattern).WithMessage(ParishAcutisMessages.UserPasswordWeak);
            RuleFor(input => input.ConfirmPassword).NotEmpty().WithMessage(ParishAcutisMessages.ConfirmPasswordRequired).Equal(input => input.Password).WithMessage(ParishAcutisMessages.UserPasswordsDoNotMatch);
        }
    }

    /// <summary>
    /// FluentValidation validator for UserUpdateDTO (update): the shared rules plus the identifier.
    /// </summary>
    public class UserUpdateDTOValidator: AbstractValidator<UserUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the edit form.
        /// </summary>
        public UserUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new UserBaseDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishAcutisMessages.UserIdRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for UserStatusDTO (activate or deactivate): the identifier is required.
    /// </summary>
    public class UserStatusDTOValidator: AbstractValidator<UserStatusDTO>
    {
        /// <summary>
        /// Declares the rules of the status change.
        /// </summary>
        public UserStatusDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishAcutisMessages.UserIdRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for UserPasswordDTO (Change Password popup): the identifier and the new password (8 to 40 characters with an upper-case
    /// letter, a lower-case letter, a digit and a special character, the create rule) typed twice.
    /// </summary>
    public class UserPasswordDTOValidator: AbstractValidator<UserPasswordDTO>
    {
        /// <summary>
        /// Declares the rules of the Change Password popup.
        /// </summary>
        public UserPasswordDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishAcutisMessages.UserIdRequired);
            RuleFor(input => input.NewPassword).NotEmpty().WithMessage(ParishAcutisMessages.NewPasswordRequired).MinimumLength(AuthenticationLimits.PasswordMinLength).WithMessage(ParishAcutisMessages.UserPasswordTooShort).MaximumLength(AuthenticationLimits.PasswordMaxLength).WithMessage(ParishAcutisMessages.PasswordTooLong).Matches(AuthenticationLimits.PasswordPattern).WithMessage(ParishAcutisMessages.UserPasswordWeak);
            RuleFor(input => input.ConfirmPassword).NotEmpty().WithMessage(ParishAcutisMessages.ConfirmPasswordRequired).Equal(input => input.NewPassword).WithMessage(ParishAcutisMessages.UserPasswordsDoNotMatch);
        }
    }

    /// <summary>
    /// FluentValidation validator for UserQueryDTO: the shared paging, search and sort rules (PagedQueryDTOValidator).
    /// </summary>
    public class UserQueryDTOValidator: AbstractValidator<UserQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public UserQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
        }
    }
}
