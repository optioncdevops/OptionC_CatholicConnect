namespace CatholicConnect.ParishAcutis.Infrastructure.Models.Input.PasswordReset
{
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
    /// The body of AuthenticationController.ValidateResetToken, and the base of ResetPasswordDTO: the token of the reset link.
    /// </summary>
    public class ValidateResetTokenDTO
    {
        /// <summary>
        /// Gets or sets the token of the reset link (the plain value from the mail; only its SHA-256 hash is ever stored).
        /// </summary>
        public string Token { get; set; } = string.Empty;
    }

    /// <summary>
    /// The body of AuthenticationController.ResetPassword: the token of the reset link and the new password typed twice.
    /// </summary>
    public class ResetPasswordDTO: ValidateResetTokenDTO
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
