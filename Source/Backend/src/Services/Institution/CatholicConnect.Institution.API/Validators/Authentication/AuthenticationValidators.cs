namespace CatholicConnect.Institution.API.Validators.Authentication
{
    /// <summary>
    /// FluentValidation validator for SignInDTO: an e-mail address and a password are required. No strength rule here, so accounts with older passwords can still sign in; the
    /// strength rule applies when a password is set (SetPasswordDTOValidator, ChangePasswordDTOValidator).
    /// </summary>
    public class SignInDTOValidator: AbstractValidator<SignInDTO>
    {
        /// <summary>
        /// Declares the rules of the sign-in form.
        /// </summary>
        public SignInDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Email).NotEmpty().WithMessage(InstitutionMessages.EmailRequired).MaximumLength(AuthenticationLimits.EmailMaxLength).WithMessage(InstitutionMessages.EmailTooLong).EmailAddress().WithMessage(InstitutionMessages.EmailInvalid);
            RuleFor(input => input.Password).NotEmpty().WithMessage(InstitutionMessages.PasswordRequired).MaximumLength(AuthenticationLimits.PasswordMaxLength).WithMessage(InstitutionMessages.PasswordTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for ForgotPasswordDTO: the e-mail is required, at most 255 characters and a valid address. An invalid address is refused with 400 before the
    /// action; a valid one always gets the same neutral answer.
    /// </summary>
    public class ForgotPasswordDTOValidator: AbstractValidator<ForgotPasswordDTO>
    {
        /// <summary>
        /// Declares the rules of the forgot-password body.
        /// </summary>
        public ForgotPasswordDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Email).NotEmpty().WithMessage(InstitutionMessages.EmailRequired).MaximumLength(AuthenticationLimits.EmailMaxLength).WithMessage(InstitutionMessages.EmailTooLong).EmailAddress().WithMessage(InstitutionMessages.EmailInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for SelectInstitutionDTO: the institution is a positive id. Whether the account may open it is checked by the service.
    /// </summary>
    public class SelectInstitutionDTOValidator: AbstractValidator<SelectInstitutionDTO>
    {
        /// <summary>
        /// Declares the rules of the institution choice.
        /// </summary>
        public SelectInstitutionDTOValidator()
        {
            RuleFor(input => input.InstitutionId).GreaterThan(0).WithMessage(InstitutionMessages.InstitutionRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for CfrLaunchDTO: the launch code is required with a maximum length, the optional entity-type hint has a maximum length and the optional
    /// institution of the launch is a positive id.
    /// </summary>
    public class CfrLaunchDTOValidator: AbstractValidator<CfrLaunchDTO>
    {
        /// <summary>
        /// Declares the rules of the CFR launch request.
        /// </summary>
        public CfrLaunchDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Code).NotEmpty().WithMessage(InstitutionMessages.LaunchCodeRequired).MaximumLength(AuthenticationLimits.LaunchCodeMaxLength).WithMessage(InstitutionMessages.LaunchCodeTooLong);
            RuleFor(input => input.EntityType).MaximumLength(AuthenticationLimits.LaunchEntityTypeMaxLength).WithMessage(InstitutionMessages.LaunchEntityTypeTooLong);
            RuleFor(input => input.EntityId).GreaterThan(0).When(input => input.EntityId.HasValue).WithMessage(InstitutionMessages.LaunchEntityIdInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for NewPasswordDTO (the base of the set and change bodies): the new password follows the rule of every portal (8 to 40 characters with a
    /// lower-case letter, an upper-case letter, a digit and a special character) and is typed twice.
    /// </summary>
    public class NewPasswordDTOValidator: AbstractValidator<NewPasswordDTO>
    {
        /// <summary>
        /// Declares the rules of the new password.
        /// </summary>
        public NewPasswordDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.NewPassword).NotEmpty().WithMessage(InstitutionMessages.PasswordRequired).MinimumLength(AuthenticationLimits.PasswordMinLength).WithMessage(InstitutionMessages.NewPasswordTooShort).MaximumLength(AuthenticationLimits.PasswordMaxLength).WithMessage(InstitutionMessages.PasswordTooLong).Matches(AuthenticationLimits.PasswordPattern).WithMessage(InstitutionMessages.NewPasswordWeak);
            RuleFor(input => input.ConfirmPassword).Equal(input => input.NewPassword).WithMessage(InstitutionMessages.PasswordsDoNotMatch);
        }
    }

    /// <summary>
    /// FluentValidation validator for SetPasswordDTO: the token of the link is given and not longer than any real token (the token itself is checked by the procedure; a 400
    /// does not consume it), plus the new password rules.
    /// </summary>
    public class SetPasswordDTOValidator: AbstractValidator<SetPasswordDTO>
    {
        /// <summary>
        /// Declares the rules of the set-password body.
        /// </summary>
        public SetPasswordDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Token).NotEmpty().WithMessage(InstitutionMessages.TokenRequired).MaximumLength(PasswordResetLimits.TokenMaxLength).WithMessage(InstitutionMessages.TokenTooLong);
            Include(new NewPasswordDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for ChangePasswordDTO: the current password is required, plus the new password rules.
    /// </summary>
    public class ChangePasswordDTOValidator: AbstractValidator<ChangePasswordDTO>
    {
        /// <summary>
        /// Declares the rules of the change password form.
        /// </summary>
        public ChangePasswordDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.CurrentPassword).NotEmpty().WithMessage(InstitutionMessages.CurrentPasswordRequired).MaximumLength(AuthenticationLimits.PasswordMaxLength).WithMessage(InstitutionMessages.PasswordTooLong);
            Include(new NewPasswordDTOValidator());
        }
    }
}
