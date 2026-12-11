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
        /// <returns>ResultArgs holding a List of one HolyCommunionCertificateReportResult on success.</returns>
        Task<ResultArgs> GetHolyCommunionCertificateReportAsync(CertificateReportQueryDTO query);

        /// <summary>
        /// Returns the row of the Holy Matrimony Certificate of one entry of the signed-in user's parish.
        /// </summary>
        /// <param name="query">The entry of the certificate.</param>
        /// <returns>ResultArgs holding a List of one MatrimonyCertificateReportResult on success.</returns>
        Task<ResultArgs> GetMatrimonyCertificateReportAsync(CertificateReportQueryDTO query);

        /// <summary>
        /// Returns the stored state of a certificate template of the signed-in user's parish (its saved layout, or where an unsaved template starts from).
        /// </summary>
        /// <param name="query">The sacrament and the template code of the report URL.</param>
        /// <returns>ResultArgs holding a CertificateTemplateLayoutResult on success.</returns>
        Task<ResultArgs> GetCertificateTemplateLayoutAsync(CertificateLayoutQueryDTO query);

        /// <summary>
        /// Checks that the signed-in user may design the certificate templates of the parish (Read/Write on Report Settings).
        /// </summary>
        /// <returns>ResultArgs with Success, or the refusal.</returns>
        Task<ResultArgs> GetCertificateDesignerAccessAsync();

        /// <summary>
        /// Returns the certificate a member views once through a single-use ticket: claims the ticket, reads the entry for its issuing parish, and releases the
        /// ticket when the read fails.
        /// </summary>
        /// <param name="query">The ticket and the kind of the report URL.</param>
        /// <returns>ResultArgs containing a one-row list of the certificate of the kind.</returns>
        Task<ResultArgs> GetTicketCertificateReportAsync(CertificateTicketQueryDTO query);

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves the layout of a certificate template of the signed-in user's parish (the designer's Save).
        /// </summary>
        /// <param name="input">The sacrament, the template code and the validated layout.</param>
        /// <returns>ResultArgs with the API's message.</returns>
        Task<ResultArgs> SaveCertificateTemplateLayoutAsync(CertificateLayoutDTO input);

        #endregion PUT Methods
    }
}
