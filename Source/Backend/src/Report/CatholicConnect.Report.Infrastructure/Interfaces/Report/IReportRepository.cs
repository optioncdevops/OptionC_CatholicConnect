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
        /// Reads the right of the signed-in user's role on a feature of the Diocese menu, in the user's diocese (a diocese token).
        /// </summary>
        /// <param name="featureId">The feature (a DioceseFeature constant).</param>
        /// <returns>0 none, 1 Read/Write, 2 Read Only.</returns>
        Task<int> GetDioceseAccessRightAsync(int featureId);

        /// <summary>
        /// Reads one baptism entry of the signed-in user's parish with the parish header, as one certificate row.
        /// </summary>
        /// <param name="selection">The baptism entry, and the parish and role it is read for.</param>
        /// <returns>The certificate row, or null when the entry is not in the parish (or not in a parishioner's own family).</returns>
        Task<BaptismCertificateReportResult?> GetBaptismCertificateAsync(CertificateEntryDTO selection);

        /// <summary>
        /// Reads one confirmation entry of the signed-in user's parish with the parish header, as one certificate row.
        /// </summary>
        /// <param name="selection">The confirmation entry, and the parish and role it is read for.</param>
        /// <returns>The certificate row, or null when the entry is not in the parish (or not in a parishioner's own family).</returns>
        Task<ConfirmationCertificateReportResult?> GetConfirmationCertificateAsync(CertificateEntryDTO selection);

        /// <summary>
        /// Reads one first holy communion entry of the signed-in user's parish with the parish header, as one certificate row.
        /// </summary>
        /// <param name="selection">The first holy communion entry, and the parish and role it is read for.</param>
        /// <returns>The certificate row, or null when the entry is not in the parish (or not in a parishioner's own family).</returns>
        Task<HolyCommunionCertificateReportResult?> GetHolyCommunionCertificateAsync(CertificateEntryDTO selection);

        /// <summary>
        /// Reads one matrimony entry of the signed-in user's parish with the parish header, as one certificate row.
        /// </summary>
        /// <param name="selection">The matrimony entry, and the parish and role it is read for.</param>
        /// <returns>The certificate row, or null when the entry is not in the parish (or, for a parishioner, neither the groom nor the bride is of the own family).</returns>
        Task<MatrimonyCertificateReportResult?> GetMatrimonyCertificateAsync(CertificateEntryDTO selection);

        /// <summary>
        /// Reads the stored state of an active certificate template of the signed-in user's parish: its saved layout, or where an unsaved template starts from.
        /// </summary>
        /// <param name="query">The sacrament and the template code.</param>
        /// <returns>The template, or null when the parish has no active template with that code for the sacrament.</returns>
        Task<CertificateTemplateLayoutResult?> GetCertificateTemplateLayoutAsync(CertificateLayoutQueryDTO query);

        /// <summary>
        /// Reads the stored state of an active certificate template of the signed-in user's diocese: its saved layout, or where an unsaved template starts from.
        /// </summary>
        /// <param name="query">The sacrament and the template code.</param>
        /// <returns>The template, or null when the diocese has no active template with that code for the sacrament.</returns>
        Task<CertificateTemplateLayoutResult?> GetDioceseCertificateTemplateLayoutAsync(CertificateLayoutQueryDTO query);

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves the layout of an active certificate template of the signed-in user's parish.
        /// </summary>
        /// <param name="input">The sacrament, the template code and the layout.</param>
        /// <returns>1 when the layout is saved, 0 when the parish has no active template with that code for the sacrament.</returns>
        Task<int> SaveCertificateTemplateLayoutAsync(CertificateLayoutDTO input);

        /// <summary>
        /// Saves the layout of an active certificate template of the signed-in user's diocese.
        /// </summary>
        /// <param name="input">The sacrament, the template code and the layout.</param>
        /// <returns>1 when the layout is saved, 0 when the diocese has no active template with that code for the sacrament.</returns>
        Task<int> SaveDioceseCertificateTemplateLayoutAsync(CertificateLayoutDTO input);

        /// <summary>
        /// Claims the single-use view ticket of a certificate a member views once: the certificate goes from Approved to Viewed.
        /// </summary>
        /// <param name="query">The ticket and the kind of the report URL (a ticket of another kind is refused).</param>
        /// <returns>The outcome with whether this call made the claim, the kind, the entry and the issuing parish.</returns>
        Task<CertificateTicketClaimResult> ClaimCertificateTicketAsync(CertificateTicketQueryDTO query);

        /// <summary>
        /// Releases a claimed ticket after a failed render: the certificate goes back to Approved.
        /// </summary>
        /// <param name="ticketId">The ticket.</param>
        /// <returns>1 released, 0 nothing to release.</returns>
        Task<int> ReleaseCertificateTicketAsync(Guid ticketId);

        #endregion PUT Methods
    }
}
