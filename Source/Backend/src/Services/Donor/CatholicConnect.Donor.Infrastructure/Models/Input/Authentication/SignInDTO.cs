namespace CatholicConnect.Donor.Infrastructure.Models.Input.Authentication
{
    /// <summary>
    /// Input DTO of the forgot-password form: the e-mail of the account. Also the base of SignInDTO, which adds the password.
    /// </summary>
    public class ForgotPasswordDTO
    {
        /// <summary>
        /// Gets or sets the e-mail address of the account.
        /// </summary>
        public string Email { get; set; } = string.Empty;
    }

    /// <summary>
    /// Input DTO of the sign-in form: the e-mail and password of a donor-app user.
    /// Bound from the request body of AuthenticationController.SignIn and checked by SignInDTOValidator.
    /// </summary>
    public class SignInDTO: ForgotPasswordDTO
    {
        /// <summary>
        /// Gets or sets the password, compared in SQL Server with the stored encrypted password; it is never stored or logged as given.
        /// </summary>
        public string Password { get; set; } = string.Empty;
    }

    /// <summary>
    /// Input DTO of the organisation chooser: the organisation an Admin with several organisations works in.
    /// </summary>
    public class SelectOrganizationDTO
    {
        /// <summary>
        /// Gets or sets the identifier of the organisation (dbo.Organizations.OrganizationId); it must be an active organisation where the user is Admin.
        /// </summary>
        public int OrganizationId { get; set; }
    }

    /// <summary>
    /// Input DTO of the role switch: the role the signed-in user wants to work with.
    /// </summary>
    public class SwitchRoleDTO
    {
        /// <summary>
        /// Gets or sets the role: 2 Admin, 3 Donor (1 SuperAdmin was retired by script 070); it must be one the user holds.
        /// </summary>
        public int RoleId { get; set; }
    }

    /// <summary>
    /// Input DTO of the reset-password form and the base of ChangePasswordDTO: the new password.
    /// </summary>
    public class NewPasswordDTO
    {
        /// <summary>
        /// Gets or sets the new password.
        /// </summary>
        public string NewPassword { get; set; } = string.Empty;
    }

    /// <summary>
    /// Input DTO of the password change of the signed-in user.
    /// </summary>
    public class ChangePasswordDTO: NewPasswordDTO
    {
        /// <summary>
        /// Gets or sets the current password, checked in SQL Server before anything changes.
        /// </summary>
        public string CurrentPassword { get; set; } = string.Empty;
    }

    /// <summary>
    /// Input DTO of the reset-password form: the token of the reset link and the new password.
    /// </summary>
    public class ResetPasswordDTO: NewPasswordDTO
    {
        /// <summary>
        /// Gets or sets the token of the reset link; only its SHA-256 hash is compared with the database.
        /// </summary>
        public string Token { get; set; } = string.Empty;
    }
}
