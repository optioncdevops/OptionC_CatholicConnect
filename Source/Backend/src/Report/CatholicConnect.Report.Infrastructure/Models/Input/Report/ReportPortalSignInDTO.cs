namespace CatholicConnect.Report.Infrastructure.Models.Input.Report
{
    /// <summary>
    /// The credentials typed on the Report Portal sign-in page: an Acutis account's e-mail and password.
    /// </summary>
    public class ReportPortalSignInDTO
    {
        /// <summary>Gets or sets the e-mail address of the Acutis account.</summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>Gets or sets the password, checked by SQL Server only; never logged, stored or returned.</summary>
        public string Password { get; set; } = string.Empty;
    }
}
