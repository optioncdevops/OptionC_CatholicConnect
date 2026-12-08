namespace CatholicConnect.DPCommon.Infrastructure.Models.Output.InstitutionInvitation
{
    /// <summary>
    /// The account an invitation created or reused (Institution.usp_Invitation_Manage action 1): the receiver of the mail and whether a set-password token was stored.
    /// </summary>
    public class InstitutionInvitationResult
    {
        /// <summary>Gets or sets the account (dbo.UserDetails.Id).</summary>
        public int UserId { get; set; }

        /// <summary>Gets or sets the staff row the access comes from.</summary>
        public int StaffId { get; set; }

        /// <summary>Gets or sets the first name for the greeting of the mail.</summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>Gets or sets the e-mail address the mail is sent to.</summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>Gets or sets the name of the institution, shown in the mail.</summary>
        public string InstitutionName { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether a new account was created (a set-password token was stored); false when an existing account got the access (IN19).</summary>
        public bool IsNewAccount { get; set; }
    }
}
