namespace CatholicConnect.Report.API.Tests.Security
{
    /// <summary>
    /// Hand-written fake of <see cref="IReportService"/> for the Report Portal tests: answers the sign-in with <see cref="SignInAnswer"/> and records the credentials.
    /// </summary>
    internal sealed class PortalReportServiceFake: IReportService
    {
        /// <summary>The account a successful sign-in answers.</summary>
        public static readonly ReportPortalAccountResult Account = new() { UserId = 7, RoleId = 2, Email = "admin@example.org", FirstName = "Report", LastName = "Admin" };

        /// <summary>Gets or sets the answer of the sign-in (success with <see cref="Account"/> by default).</summary>
        public ResultArgs SignInAnswer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ReportMessages.PortalSignedIn, ResultData = Account };

        /// <summary>Gets the credentials of the last sign-in.</summary>
        public ReportPortalSignInDTO? ReceivedSignIn { get; private set; }

        /// <summary>
        /// Not used by the Report Portal.
        /// </summary>
        /// <param name="query">The filters of the report.</param>
        /// <returns>Never returns.</returns>
        /// <exception cref="NotSupportedException">Always.</exception>
        public Task<ResultArgs> GetDioceseListReportAsync(DioceseListReportQueryDTO query)
        {
            throw new NotSupportedException();
        }

        /// <summary>
        /// Not used by the Report Portal.
        /// </summary>
        /// <param name="query">The entry of the certificate.</param>
        /// <returns>Never returns.</returns>
        /// <exception cref="NotSupportedException">Always.</exception>
        public Task<ResultArgs> GetBaptismCertificateReportAsync(BaptismCertificateReportQueryDTO query)
        {
            throw new NotSupportedException();
        }

        /// <summary>
        /// Not used by the Report Portal.
        /// </summary>
        /// <param name="query">The entry of the certificate.</param>
        /// <returns>Never returns.</returns>
        /// <exception cref="NotSupportedException">Always.</exception>
        public Task<ResultArgs> GetConfirmationCertificateReportAsync(CertificateReportQueryDTO query)
        {
            throw new NotSupportedException();
        }

        /// <summary>
        /// Not used by the Report Portal.
        /// </summary>
        /// <param name="query">The entry of the certificate.</param>
        /// <returns>Never returns.</returns>
        /// <exception cref="NotSupportedException">Always.</exception>
        public Task<ResultArgs> GetEucharistCertificateReportAsync(CertificateReportQueryDTO query)
        {
            throw new NotSupportedException();
        }

        /// <summary>
        /// Not used by the Report Portal.
        /// </summary>
        /// <param name="query">The entry of the certificate.</param>
        /// <returns>Never returns.</returns>
        /// <exception cref="NotSupportedException">Always.</exception>
        public Task<ResultArgs> GetMatrimonyCertificateReportAsync(CertificateReportQueryDTO query)
        {
            throw new NotSupportedException();
        }

        /// <summary>
        /// Records the credentials and answers <see cref="SignInAnswer"/>.
        /// </summary>
        /// <param name="input">The credentials typed.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SignInPortalAsync(ReportPortalSignInDTO input)
        {
            ReceivedSignIn = input;
            return Task.FromResult(SignInAnswer);
        }

        /// <summary>
        /// Builds a session over this fake with a test JWT key.
        /// </summary>
        /// <param name="enabled">Whether the Report Portal is on.</param>
        /// <returns>The session.</returns>
        public ReportPortalSession Session(bool enabled = true)
        {
            return new ReportPortalSession(this, Options.Create(Jwt), Options.Create(new ReportPortalSetting { Enabled = enabled, SessionMinutes = 30 }));
        }

        /// <summary>The JWT settings of the tests (a 64-character test key).</summary>
        public static readonly JWTSetting Jwt = new() { Issuer = "CatholicConnect", Audience = "CatholicConnect.Clients", SecurityKey = new string('k', 64) };
    }
}
