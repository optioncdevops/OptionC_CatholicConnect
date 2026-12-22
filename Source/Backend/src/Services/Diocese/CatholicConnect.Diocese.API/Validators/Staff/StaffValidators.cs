namespace CatholicConnect.Diocese.API.Validators.Staff
{
    /// <summary>
    /// Validates the columns a staff add and a staff update share (StaffBaseDTO): names, gender, profile, both addresses, the login and the roles. The database rules (duplicate e-mails, roles the
    /// diocese may give, parish and state consistency) are checked by Diocese.usp_Staff_Manage and are authoritative.
    /// </summary>
    public class StaffBaseDTOValidator: AbstractValidator<StaffBaseDTO>
    {
        /// <summary>
        /// Initializes the rules: required values, column sizes, formats, the dates, the role list and the primary role.
        /// </summary>
        public StaffBaseDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.FirstName).NotEmpty().WithMessage(DioceseMessages.StaffFirstNameRequired).MaximumLength(StaffLimits.NameMaxLength).WithMessage(DioceseMessages.StaffFirstNameTooLong).MustBeNameText(DioceseMessages.NameTextInvalid);
            RuleFor(input => input.LastName).NotEmpty().WithMessage(DioceseMessages.StaffLastNameRequired).MaximumLength(StaffLimits.NameMaxLength).WithMessage(DioceseMessages.StaffLastNameTooLong).MustBeNameText(DioceseMessages.NameTextInvalid);
            RuleFor(input => input.Gender).NotNull().WithMessage(DioceseMessages.StaffGenderRequired).IsInEnum().WithMessage(DioceseMessages.StaffGenderRequired);
            RuleFor(input => input.MiddleName).MaximumLength(StaffLimits.MiddleNameMaxLength).WithMessage(DioceseMessages.StaffMiddleNameTooLong).MustBeNameText(DioceseMessages.NameTextInvalid);
            RuleFor(input => input.BirthDate).Must(date => date is null || date.Value.Date <= DateTime.UtcNow.AddHours(DateLimits.LatestUtcOffsetHours).Date).WithMessage(DioceseMessages.StaffBirthDateInFuture);
            RuleFor(input => input.BloodGroupId).Must(id => id is > 0).WithMessage(DioceseMessages.StaffBloodGroupRequired);
            RuleFor(input => input.ParishId).Must(id => id is > 0).WithMessage(DioceseMessages.StaffParishInvalid).When(input => input.ParishId.HasValue);
            RuleFor(input => input.MissionParishId).Must(id => id is > 0).WithMessage(DioceseMessages.StaffParishInvalid).When(input => input.MissionParishId.HasValue);
            RuleFor(input => input.ContactEmail).MaximumLength(StaffLimits.EmailMaxLength).WithMessage(DioceseMessages.EmailTooLong).EmailAddress().WithMessage(DioceseMessages.EmailInvalid).When(input => !string.IsNullOrWhiteSpace(input.ContactEmail));
            RuleFor(input => input.Mobile).NotEmpty().WithMessage(DioceseMessages.MobileRequired).Matches(VicariateLimits.MobilePattern).WithMessage(DioceseMessages.MobileInvalid).MustBeUsPhoneNumber(DioceseMessages.PhoneNumberImpossible);
            RuleFor(input => input.AddressLine1).NotEmpty().WithMessage(DioceseMessages.AddressLine1Required).MaximumLength(StaffLimits.AddressMaxLength).WithMessage(DioceseMessages.StaffAddressLine1TooLong).MustNotContainHtml(DioceseMessages.HtmlTagNotAllowed);
            RuleFor(input => input.AddressLine2).MaximumLength(StaffLimits.AddressMaxLength).WithMessage(DioceseMessages.StaffAddressLine2TooLong).MustNotContainHtml(DioceseMessages.HtmlTagNotAllowed);
            RuleFor(input => input.City).NotEmpty().WithMessage(DioceseMessages.CityRequired).MaximumLength(StaffLimits.CityMaxLength).WithMessage(DioceseMessages.StaffCityTooLong).MustBeCityName(DioceseMessages.CityNameInvalid);
            RuleFor(input => input.StateId).Must(id => id is > 0).WithMessage(DioceseMessages.StateRequired);
            RuleFor(input => input.CountryId).Must(id => id is > 0).WithMessage(DioceseMessages.CountryRequired);
            RuleFor(input => input.ZipCode).NotEmpty().WithMessage(DioceseMessages.ZipCodeRequired).MaximumLength(StaffLimits.ZipCodeMaxLength).WithMessage(DioceseMessages.ZipCodeInvalid).Matches(DioceseLimits.ZipCodePattern).WithMessage(DioceseMessages.ZipCodeInvalid).MustBePossibleZipCode(DioceseMessages.ZipCodeImpossible);
            When(input => !input.MailingSameAsAddress, () =>
            {
                RuleFor(input => input.MailingAddressLine1).NotEmpty().WithMessage(DioceseMessages.StaffMailingAddressLine1Required).MaximumLength(StaffLimits.AddressMaxLength).WithMessage(DioceseMessages.StaffAddressLine1TooLong).MustNotContainHtml(DioceseMessages.HtmlTagNotAllowed);
                RuleFor(input => input.MailingAddressLine2).MaximumLength(StaffLimits.AddressMaxLength).WithMessage(DioceseMessages.StaffAddressLine2TooLong).MustNotContainHtml(DioceseMessages.HtmlTagNotAllowed);
                RuleFor(input => input.MailingCity).NotEmpty().WithMessage(DioceseMessages.StaffMailingCityRequired).MaximumLength(StaffLimits.CityMaxLength).WithMessage(DioceseMessages.StaffCityTooLong).MustBeCityName(DioceseMessages.CityNameInvalid);
                RuleFor(input => input.MailingStateId).Must(id => id is > 0).WithMessage(DioceseMessages.StaffMailingStateRequired);
                RuleFor(input => input.MailingCountryId).Must(id => id is > 0).WithMessage(DioceseMessages.StaffMailingCountryRequired);
                RuleFor(input => input.MailingZipCode).NotEmpty().WithMessage(DioceseMessages.StaffMailingZipCodeRequired).MaximumLength(StaffLimits.ZipCodeMaxLength).WithMessage(DioceseMessages.ZipCodeInvalid).Matches(DioceseLimits.ZipCodePattern).WithMessage(DioceseMessages.ZipCodeInvalid).MustBePossibleZipCode(DioceseMessages.ZipCodeImpossible);
            });
            RuleFor(input => input.LoginEmail).NotEmpty().WithMessage(DioceseMessages.StaffLoginEmailRequired).MaximumLength(StaffLimits.EmailMaxLength).WithMessage(DioceseMessages.EmailTooLong).EmailAddress().WithMessage(DioceseMessages.EmailInvalid);
            RuleFor(input => input.RoleIds).NotEmpty().WithMessage(DioceseMessages.StaffRolesRequired).Must(roles => roles.Count <= StaffLimits.MaxRoles).WithMessage(DioceseMessages.StaffTooManyRoles)
                .Must(roles => roles.All(role => role is > 0 and not StaffLimits.AdminRoleId)).WithMessage(DioceseMessages.StaffRoleIdInvalid)
                .Must(roles => roles.Distinct().Count() == roles.Count).WithMessage(DioceseMessages.StaffRoleDuplicate);
            RuleFor(input => input.PrimaryRoleId).GreaterThan(0).WithMessage(DioceseMessages.StaffPrimaryRoleRequired);
            RuleFor(input => input).Must(input => input.RoleIds.Contains(input.PrimaryRoleId)).WithMessage(DioceseMessages.StaffPrimaryRoleNotSelected).When(input => input.PrimaryRoleId > 0 && input.RoleIds.Count > 0);
        }
    }

    /// <summary>
    /// Validates the body of AddStaff: the shared columns, the optional typed code, and the password with its confirmation (always required for a new account).
    /// </summary>
    public class StaffDTOValidator: AbstractValidator<StaffDTO>
    {
        /// <summary>
        /// Initializes the rules: the base rules, the code length and the password rules.
        /// </summary>
        public StaffDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new StaffBaseDTOValidator());
            RuleFor(input => input.Code).MaximumLength(StaffLimits.CodeMaxLength).WithMessage(DioceseMessages.StaffCodeTooLong).MustBeCodeText(DioceseMessages.CodeTextInvalid).When(input => !string.IsNullOrWhiteSpace(input.Code));
            RuleFor(input => input.Password).NotEmpty().WithMessage(DioceseMessages.PasswordRequired).MinimumLength(AuthenticationLimits.PasswordMinLength).WithMessage(DioceseMessages.NewPasswordTooShort).MaximumLength(AuthenticationLimits.PasswordMaxLength).WithMessage(DioceseMessages.PasswordTooLong).Matches(AuthenticationLimits.PasswordPattern).WithMessage(DioceseMessages.NewPasswordWeak);
            RuleFor(input => input.ConfirmPassword).Equal(input => input.Password).WithMessage(DioceseMessages.PasswordsDoNotMatch);
        }
    }

    /// <summary>
    /// Validates the body of UpdateStaff: the shared columns, the identifier, and the password rules only when a new password was typed (an empty password keeps the current one).
    /// </summary>
    public class StaffUpdateDTOValidator: AbstractValidator<StaffUpdateDTO>
    {
        /// <summary>
        /// Initializes the rules: the base rules, the identifier and the optional password rules.
        /// </summary>
        public StaffUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new StaffBaseDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(DioceseMessages.StaffIdRequired);
            When(input => !string.IsNullOrEmpty(input.Password), () =>
            {
                RuleFor(input => input.Password).MinimumLength(AuthenticationLimits.PasswordMinLength).WithMessage(DioceseMessages.NewPasswordTooShort).MaximumLength(AuthenticationLimits.PasswordMaxLength).WithMessage(DioceseMessages.PasswordTooLong).Matches(AuthenticationLimits.PasswordPattern).WithMessage(DioceseMessages.NewPasswordWeak);
                RuleFor(input => input.ConfirmPassword).Equal(input => input.Password).WithMessage(DioceseMessages.PasswordsDoNotMatch);
            });
        }
    }

    /// <summary>
    /// Validates the query string of GetStaffMembers: the shared paging rules.
    /// </summary>
    public class StaffQueryDTOValidator: AbstractValidator<StaffQueryDTO>
    {
        /// <summary>
        /// Initializes the rules by including the shared paging validator.
        /// </summary>
        public StaffQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
        }
    }

    /// <summary>
    /// Validates the form of SaveStaffPhoto: the staff member, and an image that is PNG or JPEG (the shared image rules) and at most 1 MB.
    /// </summary>
    public class StaffPhotoDTOValidator: AbstractValidator<StaffPhotoDTO>
    {
        /// <summary>
        /// Initializes the rules: the shared image rules, the identifier and the size.
        /// </summary>
        public StaffPhotoDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new DioceseImageDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(DioceseMessages.StaffIdRequired);
            RuleFor(input => input.Image).Must(image => image is null || image.Length <= StaffLimits.ImageMaxBytes).WithMessage(DioceseMessages.StaffImageTooLarge);
        }
    }
}
