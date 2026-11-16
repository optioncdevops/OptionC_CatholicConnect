namespace CatholicConnect.Donor.Infrastructure.Models.Output.Registration
{
    /// <summary>
    /// The answer of the e-mail check of the public sign-up (Donor.usp_Registration_Manage ActionId 2).
    /// </summary>
    public class EmailCheckResult
    {
        /// <summary>
        /// Gets or sets the status: "New" (no account has this e-mail), "Existing" (an account exists; it signs up with its own password) or
        /// "AlreadyMember" (the account is already a member of the organisation).
        /// </summary>
        public string Status { get; set; } = string.Empty;
    }
}
