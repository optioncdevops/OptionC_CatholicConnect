namespace CatholicConnect.Event.Infrastructure.Models.Input.Authentication
{
    /// <summary>
    /// Input DTO of the sign-in form: the e-mail and password of an Event portal user.
    /// Bound from the request body of AuthenticationController.SignIn and checked by SignInDTOValidator.
    /// </summary>
    public class SignInDTO
    {
        /// <summary>
        /// Gets or sets the e-mail address the user signs in with.
        /// </summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the password, compared in SQL Server with the stored encrypted one; it is never stored or logged.
        /// </summary>
        public string Password { get; set; } = string.Empty;
    }

    /// <summary>
    /// Input DTO of the role switch: the role the signed-in user wants to work with.
    /// </summary>
    public class SwitchRoleDTO
    {
        /// <summary>
        /// Gets or sets the identifier of the role (dbo.Role.Id); it must be one the user holds.
        /// </summary>
        public int RoleId { get; set; }
    }

    /// <summary>
    /// Input DTO of the password change of the signed-in user.
    /// </summary>
    public class ChangePasswordDTO
    {
        /// <summary>
        /// Gets or sets the current password, checked against the stored one before anything changes.
        /// </summary>
        public string CurrentPassword { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the new password.
        /// </summary>
        public string NewPassword { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the new password typed a second time; it must equal NewPassword.
        /// </summary>
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}
