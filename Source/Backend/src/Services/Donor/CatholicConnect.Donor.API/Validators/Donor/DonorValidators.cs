namespace CatholicConnect.Donor.API.Validators.Donor
{
    /// <summary>
    /// FluentValidation validator for DonorCreateDTO (Add Donor): the profile rules of ProfileDTOValidator, the e-mail (required, 50, a valid
    /// address) and the first password (the strength rule of the Donor app; owner decision 2026-11-16).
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
    /// FluentValidation validator for DonorAccessDTO (Save of Donor Rights): 1 to 100 rows, each with a user id greater than zero, no user twice.
    /// </summary>
    public class DonorAccessDTOValidator: AbstractValidator<DonorAccessDTO>
    {
        /// <summary>
        /// Declares the rules of a donor access-rights save.
        /// </summary>
        public DonorAccessDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Items).NotNull().WithMessage(DonorMessages.AccessItemsRequired).Must(items => items.Count >= DirectoryLimits.AccessItemsMin).WithMessage(DonorMessages.AccessItemsRequired).Must(items => items.Count <= DirectoryLimits.AccessItemsMax).WithMessage(DonorMessages.AccessItemsTooMany).Must(items => items.Select(item => item.UserId).Distinct().Count() == items.Count).WithMessage(DonorMessages.AccessItemsDuplicate);
            RuleForEach(input => input.Items).ChildRules(item => item.RuleFor(row => row.UserId).GreaterThan(0).WithMessage(DonorMessages.DonorRequired));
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
