namespace CatholicConnect.Diocese.Infrastructure.Models.Output.PasswordReset
{
    /// <summary>
    /// The account a reset token was created for (Diocese.usp_PasswordReset_Manage ActionId 1): what the service needs to address the mail. It never carries a password, a hash or a token.
    /// </summary>
    public class PasswordResetUserResult
    {
        /// <summary>
        /// Gets or sets the id of the user (dbo.UserDetails.Id).
        /// </summary>
        public int UserId { get; set; }

        /// <summary>
        /// Gets or sets the first name.
        /// </summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the e-mail address the reset mail is sent to.
        /// </summary>
        public string Email { get; set; } = string.Empty;
    }
}
