namespace CatholicConnect.Donor.API.Validators.Authentication
{
    /// <summary>
    /// FluentValidation validator for ForgotPasswordDTO: an e-mail address is required, at most 50 characters (dbo.UserDetails.Email).
    /// </summary>
    public class ForgotPasswordDTOValidator: AbstractValidator<ForgotPasswordDTO>
    {
        /// <summary>
        /// Declares the rules of the forgot-password form.
        /// </summary>
        public ForgotPasswordDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Email).NotEmpty().WithMessage(DonorMessages.EmailRequired).MaximumLength(AuthenticationLimits.EmailMaxLength).WithMessage(DonorMessages.EmailTooLong).Matches(AuthenticationLimits.EmailPattern).WithMessage(DonorMessages.EmailInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for SignInDTO: the e-mail rules of ForgotPasswordDTOValidator and a password. No strength rule here, so the
    /// accounts with older legacy passwords (some shorter than 8 characters) can still sign in; the rule applies when a password is set.
    /// </summary>
    public class SignInDTOValidator: AbstractValidator<SignInDTO>
    {
        /// <summary>
        /// Declares the rules of the sign-in form.
        /// </summary>
        public SignInDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new ForgotPasswordDTOValidator());
            RuleFor(input => input.Password).NotEmpty().WithMessage(DonorMessages.PasswordRequired).MaximumLength(AuthenticationLimits.PasswordMaxLength).WithMessage(DonorMessages.PasswordTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for CfrLaunchDTO: exactly one of the launch code and the hand-over token is required, each with a maximum length.
    /// </summary>
    public class CfrLaunchDTOValidator: AbstractValidator<CfrLaunchDTO>
    {
        /// <summary>
        /// Declares the rules of the CFR launch request.
        /// </summary>
        public CfrLaunchDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input).Must(input => string.IsNullOrWhiteSpace(input.Code) != string.IsNullOrWhiteSpace(input.Transfer)).WithMessage(DonorMessages.LaunchCodeRequired);
            RuleFor(input => input.Code).MaximumLength(AuthenticationLimits.LaunchCodeMaxLength).WithMessage(DonorMessages.LaunchCodeTooLong);
            RuleFor(input => input.Transfer).MaximumLength(AuthenticationLimits.LaunchCodeMaxLength).WithMessage(DonorMessages.LaunchCodeTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for SelectOrganizationDTO: an organisation id greater than zero.
    /// </summary>
    public class SelectOrganizationDTOValidator: AbstractValidator<SelectOrganizationDTO>
    {
        /// <summary>
        /// Declares the rules of the organisation chooser.
        /// </summary>
        public SelectOrganizationDTOValidator()
        {
            RuleFor(input => input.OrganizationId).GreaterThan(0).WithMessage(DonorMessages.OrganizationRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for SwitchRoleDTO: one of the Donor roles a user can hold, 2 Admin or 3 Donor (the SuperAdmin role 1 was
    /// retired by script 070).
    /// </summary>
    public class SwitchRoleDTOValidator: AbstractValidator<SwitchRoleDTO>
    {
        /// <summary>
        /// Declares the rules of the role switch.
        /// </summary>
        public SwitchRoleDTOValidator()
        {
            RuleFor(input => input.RoleId).Must(roleId => roleId is (int)DonorRole.Admin or (int)DonorRole.Donor).WithMessage(DonorMessages.RoleRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for NewPasswordDTO: the legacy password rule, now enforced on the server too (8 to 50 characters with an
    /// upper-case letter, a lower-case letter, a digit and one of !@#$%&amp;; the legacy checked it in the browser only).
    /// </summary>
    public class NewPasswordDTOValidator: AbstractValidator<NewPasswordDTO>
    {
        /// <summary>
        /// Declares the rules of a new password.
        /// </summary>
        public NewPasswordDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.NewPassword).NotEmpty().WithMessage(DonorMessages.NewPasswordRequired).MinimumLength(AuthenticationLimits.PasswordMinLength).WithMessage(DonorMessages.NewPasswordTooShort).MaximumLength(AuthenticationLimits.PasswordMaxLength).WithMessage(DonorMessages.PasswordTooLong).Matches(AuthenticationLimits.PasswordPattern).WithMessage(DonorMessages.NewPasswordWeak);
        }
    }

    /// <summary>
    /// FluentValidation validator for ChangePasswordDTO: the current password is required; the new password follows NewPasswordDTOValidator.
    /// </summary>
    public class ChangePasswordDTOValidator: AbstractValidator<ChangePasswordDTO>
    {
        /// <summary>
        /// Declares the rules of the change password form.
        /// </summary>
        public ChangePasswordDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.CurrentPassword).NotEmpty().WithMessage(DonorMessages.CurrentPasswordRequired).MaximumLength(AuthenticationLimits.PasswordMaxLength).WithMessage(DonorMessages.PasswordTooLong);
            Include(new NewPasswordDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for ResetPasswordDTO: a token of at most 256 characters; the new password follows NewPasswordDTOValidator.
    /// </summary>
    public class ResetPasswordDTOValidator: AbstractValidator<ResetPasswordDTO>
    {
        /// <summary>
        /// Declares the rules of the reset-password form.
        /// </summary>
        public ResetPasswordDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Token).NotEmpty().WithMessage(DonorMessages.TokenRequired).MaximumLength(PasswordResetLimits.TokenMaxLength).WithMessage(DonorMessages.TokenTooLong);
            Include(new NewPasswordDTOValidator());
        }
    }
}
