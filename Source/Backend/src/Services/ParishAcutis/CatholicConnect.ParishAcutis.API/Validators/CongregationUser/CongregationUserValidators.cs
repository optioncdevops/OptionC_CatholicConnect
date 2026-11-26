namespace CatholicConnect.ParishAcutis.API.Validators.CongregationUser
{
    /// <summary>
    /// FluentValidation validator for CongregationUserQueryDTO (the Users tab list): a congregation, the shared paging, search and sort rules, and a valid role filter.
    /// </summary>
    public class CongregationUserQueryDTOValidator: AbstractValidator<CongregationUserQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public CongregationUserQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.CongregationId).GreaterThan(0).WithMessage(CongregationUserMessages.CongregationRequired);
            RuleFor(input => input.Role).Must(role => role is (byte)CongregationPortalRole.Provincial or (byte)CongregationPortalRole.LocalSuperior).WithMessage(CongregationUserMessages.RoleInvalid).When(input => input.Role.HasValue);
        }
    }

    /// <summary>
    /// FluentValidation validator for CongregationUserKeyDTO (DeactivateUser, and the base of ResetUserPassword): a positive account and congregation.
    /// </summary>
    public class CongregationUserKeyDTOValidator: AbstractValidator<CongregationUserKeyDTO>
    {
        /// <summary>
        /// Declares the rules of the key.
        /// </summary>
        public CongregationUserKeyDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(CongregationUserMessages.UserIdRequired);
            RuleFor(input => input.CongregationId).GreaterThan(0).WithMessage(CongregationUserMessages.CongregationRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for CongregationUserPasswordDTO (ResetUserPassword): the key rules and the password rules of the portal (8 to 40 characters with a lower-case
    /// letter, an upper-case letter, a digit and a special character), typed twice.
    /// </summary>
    public class CongregationUserPasswordDTOValidator: AbstractValidator<CongregationUserPasswordDTO>
    {
        /// <summary>
        /// Declares the rules of the reset.
        /// </summary>
        public CongregationUserPasswordDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new CongregationUserKeyDTOValidator());
            RuleFor(input => input.NewPassword).NotEmpty().WithMessage(ParishAcutisMessages.PasswordRequired).MinimumLength(AuthenticationLimits.PasswordMinLength).WithMessage(ParishAcutisMessages.NewPasswordTooShort).MaximumLength(AuthenticationLimits.PasswordMaxLength).WithMessage(ParishAcutisMessages.PasswordTooLong).Matches(AuthenticationLimits.PasswordPattern).WithMessage(ParishAcutisMessages.NewPasswordWeak);
            RuleFor(input => input.ConfirmPassword).Equal(input => input.NewPassword).WithMessage(ParishAcutisMessages.PasswordsDoNotMatch);
        }
    }

    /// <summary>
    /// FluentValidation validator for CongregationUserBaseDTO (the shared fields of the add and edit forms): a congregation, first and last name (at most 100 characters), a valid
    /// e-mail of at most 255 characters without leading or trailing spaces (the sign-in trims the typed e-mail, so a stored space would lock the account out), and a positive
    /// province when one is given. Whether the province is required and of the congregation is checked by the procedure (422).
    /// </summary>
    public class CongregationUserBaseDTOValidator: AbstractValidator<CongregationUserBaseDTO>
    {
        /// <summary>
        /// Declares the shared rules.
        /// </summary>
        public CongregationUserBaseDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.CongregationId).GreaterThan(0).WithMessage(CongregationUserMessages.CongregationRequired);
            RuleFor(input => input.FirstName).NotEmpty().WithMessage(ParishAcutisMessages.FirstNameRequired).MaximumLength(CongregationUserLimits.NameMaxLength).WithMessage(ParishAcutisMessages.FirstNameTooLong);
            RuleFor(input => input.LastName).NotEmpty().WithMessage(ParishAcutisMessages.LastNameRequired).MaximumLength(CongregationUserLimits.NameMaxLength).WithMessage(ParishAcutisMessages.LastNameTooLong);
            RuleFor(input => input.Email).NotEmpty().WithMessage(ParishAcutisMessages.EmailRequired).MaximumLength(AuthenticationLimits.EmailMaxLength).WithMessage(ParishAcutisMessages.EmailTooLong).EmailAddress().WithMessage(ParishAcutisMessages.EmailInvalid).Must(email => email == email.Trim()).WithMessage(ParishAcutisMessages.EmailInvalid);
            RuleFor(input => input.ProvinceId).GreaterThan(0).WithMessage(CongregationUserMessages.ProvinceIdInvalid).When(input => input.ProvinceId.HasValue);
        }
    }

    /// <summary>
    /// FluentValidation validator for CongregationUserDTO (SaveUser, a new Provincial): the shared rules and the starting password (the password rules), typed twice.
    /// </summary>
    public class CongregationUserDTOValidator: AbstractValidator<CongregationUserDTO>
    {
        /// <summary>
        /// Declares the rules of the add form.
        /// </summary>
        public CongregationUserDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new CongregationUserBaseDTOValidator());
            RuleFor(input => input.Password).NotEmpty().WithMessage(ParishAcutisMessages.PasswordRequired).MinimumLength(AuthenticationLimits.PasswordMinLength).WithMessage(CongregationUserMessages.PasswordTooShort).MaximumLength(AuthenticationLimits.PasswordMaxLength).WithMessage(ParishAcutisMessages.PasswordTooLong).Matches(AuthenticationLimits.PasswordPattern).WithMessage(CongregationUserMessages.PasswordWeak);
            RuleFor(input => input.ConfirmPassword).Equal(input => input.Password).WithMessage(CongregationUserMessages.PasswordsDoNotMatch);
        }
    }

    /// <summary>
    /// FluentValidation validator for CongregationUserUpdateDTO (UpdateUser): the shared rules and a positive account.
    /// </summary>
    public class CongregationUserUpdateDTOValidator: AbstractValidator<CongregationUserUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the edit form.
        /// </summary>
        public CongregationUserUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new CongregationUserBaseDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(CongregationUserMessages.UserIdRequired);
        }
    }
}
