namespace CatholicConnect.JobPortal.Infrastructure.Models.Input.Authentication
{
    /// <summary>
    /// The body of AuthenticationController.ForgotPassword, and the base of the sign-in body: an e-mail address.
    /// </summary>
    public class ForgotPasswordDTO
    {
        /// <summary>Gets or sets the e-mail address typed by the person.</summary>
        public string Email { get; set; } = string.Empty;
    }

    /// <summary>
    /// The body of AuthenticationController.SignIn: the e-mail and the password of the parish site (dbo.UserDetails).
    /// </summary>
    public class PasswordSignInDTO: ForgotPasswordDTO
    {
        /// <summary>Gets or sets the password as typed; checked in SQL Server only, never logged.</summary>
        public string Password { get; set; } = string.Empty;
    }

    /// <summary>
    /// The body of AuthenticationController.ResetPassword: the token of the reset link and the new password.
    /// </summary>
    public class ResetPasswordDTO
    {
        /// <summary>Gets or sets the token of the reset link (the plain value from the mail; only its SHA-256 hash is ever stored).</summary>
        public string Token { get; set; } = string.Empty;

        /// <summary>Gets or sets the new password; encrypted in SQL Server, never logged.</summary>
        public string NewPassword { get; set; } = string.Empty;
    }
}
