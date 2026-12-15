namespace CatholicConnect.Report.API.Services
{
    /// <summary>
    /// Checks the design the certificate designer's Preview renders. The Preview takes the unsaved design straight from the browser, without the report storage, so
    /// before it is rendered it gets the checks of a saved design (CertificateLayoutDraftValidator): it must be bound to the data type of one of the four certificates
    /// (DesignerDataTypeProvider) and meet every rule of a certificate design. A refused design is not rendered: the designer shows the validator's message. An
    /// accepted design is filled with one invented row (CertificateSampleData), because a template of a parish or a diocese has no person behind it while it is designed.
    /// Registered as the DevExpress PreviewReportCustomizationService in ServiceExtension.AddReportingSetup.
    /// </summary>
    public class CertificatePreviewCustomizationService: PreviewReportCustomizationService
    {
        private readonly CertificateLayoutDraftValidator _validator = new();

        /// <summary>
        /// Checks the previewed design (asynchronous entry of the DevExpress engine). It runs the one check of CustomizeReport and does not call the base method: the
        /// DevExpress base CustomizeReportAsync calls the virtual CustomizeReport, so the design would be checked twice.
        /// </summary>
        /// <param name="report">The design the Preview is about to render.</param>
        /// <returns>A completed task when the design is accepted.</returns>
        /// <exception cref="FaultException">The design is not bound to a certificate's data, or it breaks a rule of a certificate design (every message, joined).</exception>
        public override Task CustomizeReportAsync(XtraReport report)
        {
            CustomizeReport(report);
            return Task.CompletedTask;
        }

        /// <summary>
        /// Checks the previewed design, fills it with the sample row of its data type (CertificateSampleData), then lets DevExpress prepare it (the base method, which does nothing today). The check is synchronous on purpose: it must never
        /// call CustomizeReportAsync, because the DevExpress base CustomizeReportAsync calls this method, and the two would call each other until the stack overflows
        /// (found in the browser test of 2026-12-02: the Report API process stopped on the Preview of a valid design).
        /// </summary>
        /// <param name="report">The design the Preview is about to render.</param>
        /// <exception cref="FaultException">The design is not bound to a certificate's data, or it breaks a rule of a certificate design (every message, joined).</exception>
        public override void CustomizeReport(XtraReport report)
        {
            ArgumentNullException.ThrowIfNull(report);
            var dataType = report.DataSource is ObjectDataSource { DataSource: Type type } && new DesignerDataTypeProvider().GetAvailableTypes(string.Empty).Contains(type) ? type : throw new FaultException(ReportMessages.CertificateDataSourceInvalid);
            using var stream = new MemoryStream();
            report.SaveLayoutToXml(stream);
            var validation = _validator.Validate(new CertificateLayoutDraft(report, dataType, (int)stream.Length));
            if (!validation.IsValid)
            {
                throw new FaultException(string.Join(" ", validation.Errors.Select(error => error.ErrorMessage).Distinct()));
            }

            report.DataSource = CertificateSampleData.Create(dataType);
            base.CustomizeReport(report);
        }
    }
}
