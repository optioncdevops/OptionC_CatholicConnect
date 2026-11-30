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

        /// <summary>
        /// Reads the right of the signed-in user's role on a feature of the Parish menu, in the user's parish.
        /// </summary>
        /// <param name="featureId">The feature (a ParishFeature constant).</param>
        /// <returns>0 none, 1 Read/Write, 2 Read Only.</returns>
        Task<int> GetParishAccessRightAsync(int featureId);

        /// <summary>
        /// Reads one baptism entry of the signed-in user's parish with the parish header, as one certificate row.
        /// </summary>
        /// <param name="id">The identifier of the baptism entry.</param>
        /// <returns>The certificate row, or null when the entry is not in the parish (or not in a parishioner's own family).</returns>
        Task<BaptismCertificateReportResult?> GetBaptismCertificateAsync(int id);

        /// <summary>
        /// Reads one confirmation entry of the signed-in user's parish with the parish header, as one certificate row.
        /// </summary>
        /// <param name="id">The identifier of the confirmation entry.</param>
        /// <returns>The certificate row, or null when the entry is not in the parish (or not in a parishioner's own family).</returns>
        Task<ConfirmationCertificateReportResult?> GetConfirmationCertificateAsync(int id);

        /// <summary>
        /// Reads one first holy communion entry of the signed-in user's parish with the parish header, as one certificate row.
        /// </summary>
        /// <param name="id">The identifier of the first holy communion entry.</param>
        /// <returns>The certificate row, or null when the entry is not in the parish (or not in a parishioner's own family).</returns>
        Task<EucharistCertificateReportResult?> GetEucharistCertificateAsync(int id);

        /// <summary>
        /// Reads one matrimony entry of the signed-in user's parish with the parish header, as one certificate row.
        /// </summary>
        /// <param name="id">The identifier of the matrimony entry.</param>
        /// <returns>The certificate row, or null when the entry is not in the parish (or, for a parishioner, neither the groom nor the bride is of the own family).</returns>
        Task<MatrimonyCertificateReportResult?> GetMatrimonyCertificateAsync(int id);

        #endregion GET Methods
    }
}
