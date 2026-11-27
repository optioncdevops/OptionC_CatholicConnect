namespace CatholicConnect.Congregation.Infrastructure.Models.Input.Authentication
{
    /// <summary>
    /// Input DTO of the sign-in form: the e-mail and password of a congregation account.
    /// Bound from the request body of AuthenticationController.SignIn and checked by SignInDTOValidator.
    /// </summary>
    public class SignInDTO
    {
        /// <summary>
        /// Gets or sets the e-mail address the user signs in with.
        /// </summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the password, compared in the service with the stored hash; it is never stored or logged.
        /// </summary>
        public string Password { get; set; } = string.Empty;
    }

    /// <summary>
    /// Input DTO of the password change of the signed-in user.
    /// </summary>
    public class ChangePasswordDTO
    {
        /// <summary>
        /// Gets or sets the current password, checked against the stored hash before anything changes.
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

    /// <summary>
    /// The body of AuthenticationController.ForgotPassword: the e-mail of the account that asks for a reset link.
    /// </summary>
    public class ForgotPasswordDTO
    {
        /// <summary>
        /// Gets or sets the e-mail address of the account.
        /// </summary>
        public string Email { get; set; } = string.Empty;
    }

    /// <summary>
    /// The base of ResetPasswordDTO: the token of the reset link.
    /// </summary>
    public class ResetTokenDTO
    {
        /// <summary>
        /// Gets or sets the token of the reset link (the plain value from the mail; only its SHA-256 hash is ever stored).
        /// </summary>
        public string Token { get; set; } = string.Empty;
    }

    /// <summary>
    /// The body of AuthenticationController.ResetPassword: the token of the reset link and the new password typed twice.
    /// </summary>
    public class ResetPasswordDTO: ResetTokenDTO
    {
        /// <summary>
        /// Gets or sets the new password.
        /// </summary>
        public string NewPassword { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the new password typed a second time.
        /// </summary>
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}
