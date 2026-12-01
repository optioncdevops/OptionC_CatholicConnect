namespace CatholicConnect.Event.Infrastructure.Models.Output.PasswordReset
{
    /// <summary>
    /// The account a reset token was made for (Event.usp_PasswordReset_Manage ActionId 1); used to address the reset mail.
    /// </summary>
    public class PasswordResetUserResult
    {
        /// <summary>
        /// Gets or sets the account identifier.
        /// </summary>
        public int UserId { get; set; }

        /// <summary>
        /// Gets or sets the first name, for the greeting of the mail.
        /// </summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the e-mail address the reset link is sent to.
        /// </summary>
        public string Email { get; set; } = string.Empty;
    }
}
