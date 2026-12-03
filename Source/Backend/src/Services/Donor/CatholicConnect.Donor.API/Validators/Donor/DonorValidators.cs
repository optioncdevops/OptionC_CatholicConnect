namespace CatholicConnect.Donor.API.Validators.Donor
{
    /// <summary>
    /// FluentValidation validator for DonorCreateDTO (Add Donor): the profile rules of ProfileDTOValidator, the e-mail (required, 50, a valid
    /// address), the first password (the strength rule of the Donor app; owner decision 2026-11-16) and the role, 2 Admin or 3 Donor (review 2026-12-01).
    /// </summary>
    public class DonorCreateDTOValidator: AbstractValidator<DonorCreateDTO>
    {
        /// <summary>
        /// Declares the rules of Add Donor.
        /// </summary>
        public DonorCreateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new ProfileDTOValidator());
            RuleFor(input => input.Email).NotEmpty().WithMessage(DonorMessages.EmailRequired).MaximumLength(AuthenticationLimits.EmailMaxLength).WithMessage(DonorMessages.EmailTooLong).Matches(AuthenticationLimits.EmailPattern).WithMessage(DonorMessages.EmailInvalid);
            RuleFor(input => input.Password).NotEmpty().WithMessage(DonorMessages.PasswordRequired).MinimumLength(AuthenticationLimits.PasswordMinLength).WithMessage(DonorMessages.NewPasswordTooShort).MaximumLength(AuthenticationLimits.PasswordMaxLength).WithMessage(DonorMessages.PasswordTooLong).Matches(AuthenticationLimits.PasswordPattern).WithMessage(DonorMessages.NewPasswordWeak);
            RuleFor(input => input.RoleId).Must(role => role is (int)DonorRole.Admin or (int)DonorRole.Donor).WithMessage(DonorMessages.RoleInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for DonorUpdateDTO (the Admin's donor edit): a donor id greater than zero and the profile rules.
    /// </summary>
    public class DonorUpdateDTOValidator: AbstractValidator<DonorUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the donor edit.
        /// </summary>
        public DonorUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.DonorId).GreaterThan(0).WithMessage(DonorMessages.DonorRequired);
            Include(new ProfileDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for DonorPasswordDTO (Set Password): a donor id greater than zero and the new-password rule of
    /// NewPasswordDTOValidator.
    /// </summary>
    public class DonorPasswordDTOValidator: AbstractValidator<DonorPasswordDTO>
    {
        /// <summary>
        /// Declares the rules of Set Password.
        /// </summary>
        public DonorPasswordDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.DonorId).GreaterThan(0).WithMessage(DonorMessages.DonorRequired);
            Include(new NewPasswordDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for DonorRoleDTO (promote / demote): a donor id greater than zero and the role 2 (Admin) or 3 (Donor).
    /// </summary>
    public class DonorRoleDTOValidator: AbstractValidator<DonorRoleDTO>
    {
        /// <summary>
        /// Declares the rules of promote / demote.
        /// </summary>
        public DonorRoleDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.DonorId).GreaterThan(0).WithMessage(DonorMessages.DonorRequired);
            RuleFor(input => input.RoleId).Must(role => role is (int)DonorRole.Admin or (int)DonorRole.Donor).WithMessage(DonorMessages.RoleInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for DonorStatusDTO (Activate / Deactivate): a donor id greater than zero.
    /// </summary>
    public class DonorStatusDTOValidator: AbstractValidator<DonorStatusDTO>
    {
        /// <summary>
        /// Declares the rules of Activate / Deactivate.
        /// </summary>
        public DonorStatusDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.DonorId).GreaterThan(0).WithMessage(DonorMessages.DonorRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for DonorQueryDTO (groups and rights lists): the shared paging, search and sort rules.
    /// </summary>
    public class DonorQueryDTOValidator: AbstractValidator<DonorQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the groups and rights list queries.
        /// </summary>
        public DonorQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for DonorListQueryDTO (the donor list): the shared paging, search and sort rules, and a join-date filter that
    /// does not end before it starts (the legacy text).
    /// </summary>
    public class DonorListQueryDTOValidator: AbstractValidator<DonorListQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the donor list query.
        /// </summary>
        public DonorListQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.DateTo).GreaterThanOrEqualTo(input => input.DateFrom).WithMessage(DonorMessages.DateRangeInvalid).When(input => input.DateFrom.HasValue && input.DateTo.HasValue);
        }
    }

    /// <summary>
    /// FluentValidation validator for DonorPhotoDTO: a donor id greater than zero and the image rules of ImageUploadDTOValidator.
    /// </summary>
    public class DonorPhotoDTOValidator: AbstractValidator<DonorPhotoDTO>
    {
        /// <summary>
        /// Declares the rules of the Admin's photo upload.
        /// </summary>
        public DonorPhotoDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.DonorId).GreaterThan(0).WithMessage(DonorMessages.DonorRequired);
            Include(new ImageUploadDTOValidator());
        }
    }
}
