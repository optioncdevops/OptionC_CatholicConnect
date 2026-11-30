namespace CatholicConnect.Report.Application.Contracts.Report
{
    /// <summary>
    /// Service contract for the data of the reports of the Report microservice.
    /// Acts as the business-logic layer between the report storage of the DevExpress viewer and IReportRepository.
    /// Responsibility:
    /// - Checks the signed-in user and the right, and answers each report's rows in a ResultArgs.
    /// </summary>
    public interface IReportService
    {
        #region GET Methods

        /// <summary>
        /// Returns the rows of the Diocese List report.
        /// </summary>
        /// <param name="query">The search, status and sort of the report.</param>
        /// <returns>ResultArgs holding a List of DioceseListReportResult on success.</returns>
        Task<ResultArgs> GetDioceseListReportAsync(DioceseListReportQueryDTO query);

        /// <summary>
        /// Checks the credentials of a Report Portal sign-in against the Acutis accounts (the password is compared by SQL Server).
        /// </summary>
        /// <param name="input">The e-mail and password typed.</param>
        /// <returns>ResultArgs holding the ReportPortalAccountResult the token is issued for on success.</returns>
        Task<ResultArgs> SignInPortalAsync(ReportPortalSignInDTO input);

        /// <summary>
        /// Returns the row of the Baptism Certificate of one entry of the signed-in user's parish.
        /// </summary>
        /// <param name="query">The entry of the certificate.</param>
        /// <returns>ResultArgs holding a List of one BaptismCertificateReportResult on success.</returns>
        Task<ResultArgs> GetBaptismCertificateReportAsync(BaptismCertificateReportQueryDTO query);

        /// <summary>
        /// Returns the row of the Confirmation Certificate of one entry of the signed-in user's parish.
        /// </summary>
        /// <param name="query">The entry of the certificate.</param>
        /// <returns>ResultArgs holding a List of one ConfirmationCertificateReportResult on success.</returns>
        Task<ResultArgs> GetConfirmationCertificateReportAsync(CertificateReportQueryDTO query);

        /// <summary>
        /// Returns the row of the First Holy Communion Certificate of one entry of the signed-in user's parish.
        /// </summary>
        /// <param name="query">The entry of the certificate.</param>
        /// <returns>ResultArgs holding a List of one EucharistCertificateReportResult on success.</returns>
        Task<ResultArgs> GetEucharistCertificateReportAsync(CertificateReportQueryDTO query);

        /// <summary>
        /// Returns the row of the Holy Matrimony Certificate of one entry of the signed-in user's parish.
        /// </summary>
        /// <param name="query">The entry of the certificate.</param>
        /// <returns>ResultArgs holding a List of one MatrimonyCertificateReportResult on success.</returns>
        Task<ResultArgs> GetMatrimonyCertificateReportAsync(CertificateReportQueryDTO query);

        #endregion GET Methods
    }
}
