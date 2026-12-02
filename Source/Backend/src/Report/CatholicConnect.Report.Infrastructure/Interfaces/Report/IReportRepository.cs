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
        Task<HolyCommunionCertificateReportResult?> GetHolyCommunionCertificateAsync(int id);

        /// <summary>
        /// Reads one matrimony entry of the signed-in user's parish with the parish header, as one certificate row.
        /// </summary>
        /// <param name="id">The identifier of the matrimony entry.</param>
        /// <returns>The certificate row, or null when the entry is not in the parish (or, for a parishioner, neither the groom nor the bride is of the own family).</returns>
        Task<MatrimonyCertificateReportResult?> GetMatrimonyCertificateAsync(int id);

        /// <summary>
        /// Reads the stored state of an active certificate template of the signed-in user's parish: its saved layout, or where an unsaved template starts from.
        /// </summary>
        /// <param name="query">The sacrament and the template code.</param>
        /// <returns>The template, or null when the parish has no active template with that code for the sacrament.</returns>
        Task<CertificateTemplateLayoutResult?> GetCertificateTemplateLayoutAsync(CertificateLayoutQueryDTO query);

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves the layout of an active certificate template of the signed-in user's parish.
        /// </summary>
        /// <param name="input">The sacrament, the template code and the layout.</param>
        /// <returns>1 when the layout is saved, 0 when the parish has no active template with that code for the sacrament.</returns>
        Task<int> SaveCertificateTemplateLayoutAsync(CertificateLayoutDTO input);

        #endregion PUT Methods
    }
}
