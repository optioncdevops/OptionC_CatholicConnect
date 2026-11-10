namespace CatholicConnect.ParishAcutis.Infrastructure.Models.Input.Authentication
{
    /// <summary>
    /// The sign-in form: the e-mail address and the password of an Acutis user.
    /// </summary>
    public class SignInDTO
    {
        /// <summary>
        /// Gets or sets the e-mail address (the login).
        /// </summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the password.
        /// </summary>
        public string Password { get; set; } = string.Empty;
    }

    /// <summary>
    /// The change password form of the signed-in user. The user is the one in the token; no user id is sent.
    /// </summary>
    public class ChangePasswordDTO
    {
        /// <summary>
        /// Gets or sets the current password.
        /// </summary>
        public string CurrentPassword { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the new password.
        /// </summary>
        public string NewPassword { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the confirmation of the new password.
        /// </summary>
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}
