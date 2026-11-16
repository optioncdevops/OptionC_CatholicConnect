namespace CatholicConnect.Parish.API.Validators.Staff
{
    /// <summary>
    /// FluentValidation validator for StaffBaseDTO: the rules a staff add and update share (the contact details of My Profile through ContactDTOValidator, the
    /// names, the date of birth, the gender, the blood group, the roles, the e-mails, the password policy when one is typed and the photo by signature and size).
    /// Which roles the caller may give, the address against the country, the mission parish, the code and whether the sign-in e-mail is free are business rules of
    /// the procedure.
    /// </summary>
    public class StaffBaseDTOValidator: AbstractValidator<StaffBaseDTO>
    {
        /// <summary>
        /// Declares the shared staff rules.
        /// </summary>
        public StaffBaseDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new ContactDTOValidator());
            RuleFor(input => input.PrefixId).GreaterThan(0).WithMessage(ParishMessages.ParishSelectionInvalid).When(input => input.PrefixId is not null);
            RuleFor(input => input.FirstName).NotEmpty().WithMessage(ParishMessages.FirstNameRequired).MaximumLength(StaffLimits.NameMaxLength).WithMessage(ParishMessages.PersonNameTooLong);
            RuleFor(input => input.MiddleName).MaximumLength(StaffLimits.NameMaxLength).WithMessage(ParishMessages.PersonNameTooLong);
            RuleFor(input => input.LastName).NotEmpty().WithMessage(ParishMessages.LastNameRequired).MaximumLength(StaffLimits.NameMaxLength).WithMessage(ParishMessages.PersonNameTooLong);
            RuleFor(input => input.Gender).NotNull().WithMessage(ParishMessages.GenderRequired).InclusiveBetween((byte)0, (byte)1).WithMessage(ParishMessages.GenderRequired);
            RuleFor(input => input.DateOfBirth).NotNull().WithMessage(ParishMessages.DateOfBirthRequired).LessThanOrEqualTo(_ => DateTime.UtcNow.AddHours(ParishPlaceLimits.LatestUtcOffsetHours).Date).WithMessage(ParishMessages.DateOfBirthInFuture);
            RuleFor(input => input.BloodGroupId).GreaterThan(0).WithMessage(ParishMessages.BloodGroupRequired);
            RuleFor(input => input.MissionParishId).GreaterThan(0).WithMessage(ParishMessages.ParishSelectionInvalid).When(input => input.MissionParishId is not null);
            RuleFor(input => input.PrimaryRoleId).GreaterThan(0).WithMessage(ParishMessages.PrimaryRoleRequired);
            RuleFor(input => input.RoleIds).Must(roles => roles.Count <= StaffLimits.MaxRoles).WithMessage(ParishMessages.StaffTooManyRoles).Must(roles => roles.TrueForAll(roleId => roleId > 0)).WithMessage(ParishMessages.ParishSelectionInvalid);
            RuleFor(input => input.Email).MaximumLength(StaffLimits.EmailMaxLength).WithMessage(ParishMessages.ParishEmailInvalid).EmailAddress().WithMessage(ParishMessages.ParishEmailInvalid).When(input => !string.IsNullOrEmpty(input.Email));
            RuleFor(input => input.LoginEmail).NotEmpty().WithMessage(ParishMessages.SignInDataRequired).MaximumLength(StaffLimits.EmailMaxLength).WithMessage(ParishMessages.LoginEmailInvalid).EmailAddress().WithMessage(ParishMessages.LoginEmailInvalid);
            RuleFor(input => input.Password).MinimumLength(StaffLimits.PasswordMinLength).WithMessage(ParishMessages.PasswordInvalid).MaximumLength(StaffLimits.PasswordMaxLength).WithMessage(ParishMessages.PasswordInvalid).Matches(MemberLimits.PasswordPattern).WithMessage(ParishMessages.PasswordInvalid).When(input => !string.IsNullOrEmpty(input.Password));
            RuleFor(input => input.ConfirmPassword).Equal(input => input.Password).WithMessage(ParishMessages.ConfirmPasswordMismatch).When(input => !string.IsNullOrEmpty(input.Password));
            RuleFor(input => input.Photo).Must(photo => photo is not null && photo.Length <= StaffLimits.PhotoMaxBytes).WithMessage(ParishMessages.PhotoTooLarge).Must(photo =>
            {
                if (photo is null)
                {
                    return false;
                }

                string extension = Path.GetExtension(photo.FileName);
                Span<byte> header = stackalloc byte[ParishSettingLimits.ImageSignatureLength];
                using var stream = photo.OpenReadStream();
                int read = stream.ReadAtLeast(header, header.Length, throwOnEndOfStream: false);
                ReadOnlySpan<byte> bytes = header[..read];
                bool isPng = bytes.StartsWith(ParishSettingLimits.PngSignature) && string.Equals(extension, ParishSettingLimits.PngExtension, StringComparison.OrdinalIgnoreCase);
                bool isJpeg = bytes.StartsWith(ParishSettingLimits.JpegSignature) && (string.Equals(extension, ParishSettingLimits.JpgExtension, StringComparison.OrdinalIgnoreCase) || string.Equals(extension, ParishSettingLimits.JpegExtension, StringComparison.OrdinalIgnoreCase));
                return isPng || isJpeg;
            }).WithMessage(ParishMessages.PhotoInvalidType).When(input => input.Photo is not null);
        }
    }

    /// <summary>
    /// FluentValidation validator for StaffDTO (add): the shared staff rules, the code length and a required password (a new staff member signs in).
    /// </summary>
    public class StaffDTOValidator: AbstractValidator<StaffDTO>
    {
        /// <summary>
        /// Declares the rules of the add form.
        /// </summary>
        public StaffDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new StaffBaseDTOValidator());
            RuleFor(input => input.Code).MaximumLength(StaffLimits.CodeMaxLength).WithMessage(ParishMessages.StaffCodeTooLong);
            RuleFor(input => input.Password).NotEmpty().WithMessage(ParishMessages.PasswordRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for StaffUpdateDTO (update): the shared staff rules and the identifier; an empty password keeps the current one.
    /// </summary>
    public class StaffUpdateDTOValidator: AbstractValidator<StaffUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the edit form.
        /// </summary>
        public StaffUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new StaffBaseDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishMessages.StaffInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for StaffQueryDTO: the shared paging, search and sort rules.
    /// </summary>
    public class StaffQueryDTOValidator: AbstractValidator<StaffQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public StaffQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
        }
    }
}
