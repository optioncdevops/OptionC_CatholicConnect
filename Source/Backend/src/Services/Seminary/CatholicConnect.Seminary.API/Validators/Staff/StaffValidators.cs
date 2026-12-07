namespace CatholicConnect.Seminary.API.Validators.Staff
{
    /// <summary>
    /// FluentValidation rules shared by the Add and Edit Staff validators: the names, the sign-in e-mail, the country and state (and the mailing ones while the mailing address is separate), at least one role (each a role number of the procedure, none twice), the permission groups only for an Admin, the dates in order and the mobile.
    /// </summary>
    public class StaffBaseDTOValidator: AbstractValidator<StaffBaseDTO>
    {
        /// <summary>
        /// Declares the rules of the staff fields.
        /// </summary>
        public StaffBaseDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.FirstName).Must(name => !string.IsNullOrWhiteSpace(name)).WithMessage(SeminaryMessages.FirstNameRequired).MaximumLength(SetupLimits.PersonNameMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
            RuleFor(input => input.LastName).Must(name => !string.IsNullOrWhiteSpace(name)).WithMessage(SeminaryMessages.LastNameRequired).MaximumLength(SetupLimits.PersonNameMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
            RuleFor(input => input.Mobile).MaximumLength(SetupLimits.PhoneMaxLength).WithMessage(SeminaryMessages.FieldTooLong).Matches(SetupLimits.PhonePattern).WithMessage(SeminaryMessages.PhoneInvalid).When(input => !string.IsNullOrEmpty(input.Mobile));
            RuleFor(input => input.Email).NotEmpty().WithMessage(SeminaryMessages.EmailRequired).EmailAddress().WithMessage(SeminaryMessages.EmailInvalid).MaximumLength(AuthenticationLimits.EmailMaxLength).WithMessage(SeminaryMessages.EmailTooLong);
            RuleFor(input => input.MiddleName).MaximumLength(SetupLimits.PersonNameMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
            RuleFor(input => input.PrefixId).GreaterThan(0).WithMessage(SeminaryMessages.RecordRequired).When(input => input.PrefixId.HasValue);
            RuleFor(input => input.Gender).LessThanOrEqualTo((byte)SetupLimits.GenderLast).WithMessage(SeminaryMessages.GenderInvalid).When(input => input.Gender.HasValue);
            RuleFor(input => input.DateOfBirth).LessThanOrEqualTo(_ => DateTime.UtcNow.Date).WithMessage(SeminaryMessages.DateOfBirthInFuture).When(input => input.DateOfBirth.HasValue);
            RuleFor(input => input.ContactEmail).MaximumLength(AuthenticationLimits.EmailMaxLength).WithMessage(SeminaryMessages.EmailTooLong).Matches(SetupLimits.EmailPattern).WithMessage(SeminaryMessages.EmailInvalid).When(input => !string.IsNullOrEmpty(input.ContactEmail));
            RuleFor(input => input.AddressLine1).MaximumLength(SetupLimits.AddressMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
            RuleFor(input => input.AddressLine2).MaximumLength(SetupLimits.AddressMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
            RuleFor(input => input.City).MaximumLength(SetupLimits.CityMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
            RuleFor(input => input.StateId).Must(state => state is > 0).WithMessage(SeminaryMessages.StateRequired);
            RuleFor(input => input.CountryId).Must(country => country is > 0).WithMessage(SeminaryMessages.CountryRequired);
            RuleFor(input => input.ZipCode).MaximumLength(SetupLimits.ZipMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
            RuleFor(input => input.ZipCode).Matches(SetupLimits.UnitedStatesZipPattern).WithMessage(SeminaryMessages.ZipInvalidUnitedStates).When(input => input.CountryId == SetupLimits.UnitedStatesCountryId && !string.IsNullOrEmpty(input.ZipCode));
            RuleFor(input => input.MailingAddressLine1).MaximumLength(SetupLimits.AddressMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
            RuleFor(input => input.MailingAddressLine2).MaximumLength(SetupLimits.AddressMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
            RuleFor(input => input.MailingCity).MaximumLength(SetupLimits.CityMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
            RuleFor(input => input.MailingStateId).Must(state => state is > 0).WithMessage(SeminaryMessages.StateRequired).When(input => !input.MailingSameAsAddress);
            RuleFor(input => input.MailingCountryId).Must(country => country is > 0).WithMessage(SeminaryMessages.CountryRequired).When(input => !input.MailingSameAsAddress);
            RuleFor(input => input.MailingZipCode).MaximumLength(SetupLimits.ZipMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
            RuleFor(input => input.MailingZipCode).Matches(SetupLimits.UnitedStatesZipPattern).WithMessage(SeminaryMessages.ZipInvalidUnitedStates).When(input => !input.MailingSameAsAddress && input.MailingCountryId == SetupLimits.UnitedStatesCountryId && !string.IsNullOrEmpty(input.MailingZipCode));
            RuleFor(input => input.Notes).MaximumLength(SetupLimits.StaffNotesMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
            RuleFor(input => input.RoleIds).Must(roles => roles is { Count: > 0 } && roles.TrueForAll(role => role is >= SetupLimits.StaffRoleAdmin and <= SetupLimits.StaffRoleLast) && roles.Distinct().Count() == roles.Count).WithMessage(SeminaryMessages.RoleRequired);
            RuleFor(input => input).Must(input => (input.RoleIds is { } roles && roles.Contains(SetupLimits.StaffRoleAdmin)) || (!input.HasAdministration && !input.HasFormationDecisions)).WithName(nameof(StaffBaseDTO.HasAdministration)).WithMessage(SeminaryMessages.GroupsAdminOnly);
            RuleFor(input => input.EndDate).GreaterThanOrEqualTo(input => input.StartDate).WithMessage(SeminaryMessages.EndBeforeStart).When(input => input.EndDate.HasValue);
        }
    }

    /// <summary>
    /// FluentValidation validator for StaffDTO (Add Staff): the staff fields, the sign-in e-mail and, when given, a password that follows the rule (whether the account needs one is
    /// decided by the procedure).
    /// </summary>
    public class StaffDTOValidator: AbstractValidator<StaffDTO>
    {
        /// <summary>
        /// Declares the rules of the Add Staff form.
        /// </summary>
        public StaffDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new StaffBaseDTOValidator());
            RuleFor(input => input.Password).MinimumLength(SetupLimits.PasswordMinLength).WithMessage(SeminaryMessages.PasswordInvalid).MaximumLength(AuthenticationLimits.PasswordMaxLength).WithMessage(SeminaryMessages.PasswordInvalid).Matches(SetupLimits.PasswordPattern).WithMessage(SeminaryMessages.PasswordInvalid).When(input => !string.IsNullOrEmpty(input.Password));
        }
    }

    /// <summary>
    /// FluentValidation validator for StaffUpdateDTO (Edit Staff): a staff member is named, and the staff fields.
    /// </summary>
    public class StaffUpdateDTOValidator: AbstractValidator<StaffUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the Edit Staff form.
        /// </summary>
        public StaffUpdateDTOValidator()
        {
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(SeminaryMessages.RecordRequired);
            Include(new StaffBaseDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for StaffPhotoDTO (Save Staff Photo): a staff member is named and an image of at most 1 MB is sent (its type is found from its first bytes by the service).
    /// </summary>
    public class StaffPhotoDTOValidator: AbstractValidator<StaffPhotoDTO>
    {
        /// <summary>
        /// Declares the rules of the photo upload.
        /// </summary>
        public StaffPhotoDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(SeminaryMessages.RecordRequired);
            RuleFor(input => input.File).Must(file => file is { Length: > 0 }).WithMessage(SeminaryMessages.PhotoRequired).Must(file => file!.Length <= SetupLimits.StaffPhotoMaxBytes).WithMessage(SeminaryMessages.PhotoTooLarge);
        }
    }

    /// <summary>
    /// FluentValidation validator for StaffIdDTO (End Access): a staff member is named.
    /// </summary>
    public class StaffIdDTOValidator: AbstractValidator<StaffIdDTO>
    {
        /// <summary>
        /// Declares the rule.
        /// </summary>
        public StaffIdDTOValidator()
        {
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(SeminaryMessages.RecordRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for StaffActiveDTO (the Active switch of the staff list): a staff member is named.
    /// </summary>
    public class StaffActiveDTOValidator: AbstractValidator<StaffActiveDTO>
    {
        /// <summary>
        /// Declares the rule.
        /// </summary>
        public StaffActiveDTOValidator()
        {
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(SeminaryMessages.RecordRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for StaffPasswordDTO (Set Password): a staff member and a password that follows the rule.
    /// </summary>
    public class StaffPasswordDTOValidator: AbstractValidator<StaffPasswordDTO>
    {
        /// <summary>
        /// Declares the rules.
        /// </summary>
        public StaffPasswordDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(SeminaryMessages.RecordRequired);
            RuleFor(input => input.Password).MinimumLength(SetupLimits.PasswordMinLength).WithMessage(SeminaryMessages.PasswordInvalid).MaximumLength(AuthenticationLimits.PasswordMaxLength).WithMessage(SeminaryMessages.PasswordInvalid).Matches(SetupLimits.PasswordPattern).WithMessage(SeminaryMessages.PasswordInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for UserRightsDTO (User Rights > Save): every row names a staff member and only staff menus (1 to 9); a read-only menu is also ticked.
    /// </summary>
    public class UserRightsDTOValidator: AbstractValidator<UserRightsDTO>
    {
        /// <summary>
        /// Declares the rules of the matrix.
        /// </summary>
        public UserRightsDTOValidator()
        {
            RuleForEach(input => input.Rows).Must(row => row.StaffId > 0).WithMessage(SeminaryMessages.RecordRequired);
            RuleForEach(input => input.Rows).Must(row => row.FeatureIds.TrueForAll(feature => feature is >= 1 and <= SetupLimits.LastStaffFeature) && row.ReadOnlyFeatureIds.TrueForAll(row.FeatureIds.Contains)).WithMessage(SeminaryMessages.RightsInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for StaffQueryDTO (the staff list): the paging, search and sort of PagedQueryDTO; the sort column is one of Name, StartDate and Status (any other value sorts by name).
    /// </summary>
    public class StaffQueryDTOValidator: AbstractValidator<StaffQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public StaffQueryDTOValidator()
        {
            Include(new PagedQueryDTOValidator());
        }
    }
}
