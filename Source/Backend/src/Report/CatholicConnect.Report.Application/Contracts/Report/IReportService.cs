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

        #endregion GET Methods
    }
}
