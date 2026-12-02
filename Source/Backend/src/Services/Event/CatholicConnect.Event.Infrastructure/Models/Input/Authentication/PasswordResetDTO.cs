namespace CatholicConnect.Event.Infrastructure.Models.Input.Authentication
{
    /// <summary>
    /// Input DTO of the forgot-password form: the e-mail of the account.
    /// </summary>
    public class ForgotPasswordDTO
    {
        /// <summary>
        /// Gets or sets the e-mail address of the account.
        /// </summary>
        public string Email { get; set; } = string.Empty;
    }

    /// <summary>
    /// Input DTO of the reset-password form: the token of the reset link and the new password typed twice.
    /// </summary>
    public class ResetPasswordDTO
    {
        /// <summary>
        /// Gets or sets the token of the reset link; only its SHA-256 hash is compared with the database.
        /// </summary>
        public string Token { get; set; } = string.Empty;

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
