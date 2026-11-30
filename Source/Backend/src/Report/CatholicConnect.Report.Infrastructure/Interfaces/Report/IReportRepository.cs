namespace CatholicConnect.Report.Infrastructure.Interfaces.Report
{
    /// <summary>
    /// Repository interface for the data of the reports of the Report microservice.
    /// Repository Responsibility:
    /// - Declares the SQL Server stored procedure calls used by ReportService (the existing procedures of the services that own the data).
    /// </summary>
    public interface IReportRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the right of the signed-in user's role on a feature of the Parish Acutis menu.
        /// </summary>
        /// <param name="featureId">The feature (an AcutisFeature constant).</param>
        /// <returns>0 none, 1 Read/Write, 2 Read Only.</returns>
        Task<int> GetAcutisAccessRightAsync(int featureId);

        /// <summary>
        /// Reads an Acutis account by e-mail and checks the typed password in SQL Server (Report Portal sign-in).
        /// </summary>
        /// <param name="input">The e-mail and password typed.</param>
        /// <returns>The account and the outcome of the password check, or null when no Acutis account has that e-mail.</returns>
        Task<ReportPortalCredentialResult?> GetPortalAccountAsync(ReportPortalSignInDTO input);

        /// <summary>
        /// Reads the rows of the Diocese List report.
        /// </summary>
        /// <param name="query">The search, status and sort of the report.</param>
        /// <returns>The rows (at most ReportLimits.MaxRows) and the number of all matching rows.</returns>
        Task<DioceseListReportDataResult> GetDioceseListReportAsync(DioceseListReportQueryDTO query);

        #endregion GET Methods
    }
}
