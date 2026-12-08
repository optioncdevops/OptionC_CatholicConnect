namespace CatholicConnect.JobPortal.Infrastructure.Models.Output.Authentication
{
    /// <summary>
    /// The outcome of the password check of JobPortal.usp_Authentication_SignIn (a PasswordSignInOutcome value).
    /// </summary>
    public class PasswordCheckResult
    {
        /// <summary>Gets or sets the outcome: 1 matched, 0 refused, -1 the e-mail is locked (PasswordSignInOutcome).</summary>
        public int Outcome { get; set; }

        /// <summary>Gets or sets the dbo.UserDetails id the password belongs to; set only when Outcome is 1 (script 701).</summary>
        public int? UserId { get; set; }
    }

    /// <summary>
    /// The user a reset link is mailed to (JobPortal.usp_PasswordReset_Manage ActionId 1).
    /// </summary>
    public class PasswordResetUserResult
    {
        /// <summary>Gets or sets the dbo.UserDetails id of the user.</summary>
        public int UserId { get; set; }

        /// <summary>Gets or sets the first name used in the mail greeting.</summary>
        public string? FirstName { get; set; }

        /// <summary>Gets or sets the e-mail address the link is sent to.</summary>
        public string Email { get; set; } = string.Empty;
    }
}
