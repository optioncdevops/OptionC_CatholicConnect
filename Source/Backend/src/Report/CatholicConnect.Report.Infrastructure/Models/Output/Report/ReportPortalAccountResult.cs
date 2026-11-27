namespace CatholicConnect.Report.Infrastructure.Models.Output.Report
{
    /// <summary>
    /// The account a Report Portal sign-in is issued for: the user and role the token carries (columns of the first result set of
    /// ParishAcutis.usp_Authentication_GetUser, mapped by name).
    /// </summary>
    public class ReportPortalAccountResult
    {
        /// <summary>Gets or sets the user id.</summary>
        public int UserId { get; set; }

        /// <summary>Gets or sets the e-mail address (the token's user name).</summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>Gets or sets the first name.</summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>Gets or sets the last name.</summary>
        public string LastName { get; set; } = string.Empty;

        /// <summary>Gets or sets the Acutis role whose rights decide which reports print.</summary>
        public int RoleId { get; set; }
    }

    /// <summary>
    /// The sign-in lookup of an account: the account and the outcome of the password check made by SQL Server.
    /// </summary>
    public class ReportPortalCredentialResult: ReportPortalAccountResult
    {
        /// <summary>Gets or sets a value indicating whether the typed password matched (compared in SQL Server).</summary>
        public bool PasswordMatches { get; set; }

        /// <summary>Gets or sets a value indicating whether the account is active.</summary>
        public bool IsActive { get; set; }

        /// <summary>Gets or sets a value indicating whether the account is locked.</summary>
        public bool IsLocked { get; set; }
    }
}
