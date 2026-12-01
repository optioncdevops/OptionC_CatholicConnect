namespace CatholicConnect.Report.API.Reports
{
    /// <summary>
    /// Creates the report of a report URL (PrintCatalog: the four sacrament certificates of Reports/SacramentCertificates, each in its Standard, Classic and Modern
    /// layout). The caller disposes the report.
    /// </summary>
    public static class LayoutFactory
    {
        /// <summary>
        /// Creates the report of a report URL, without data: the report name (the part before "?") chooses the certificate and the "template" parameter
        /// (PrintCatalog.TemplateParameter, the template code the parish chose in Report Settings) its layout. A missing or unknown template code gives the
        /// Standard layout, so a parish without a choice, or a code the Report API does not know, still prints.
        /// </summary>
        /// <param name="url">The report URL, for example "BaptismCertificate?id=7&amp;template=Classic", or only the report name.</param>
        /// <returns>The report, or null when the report name is not known.</returns>
        public static XtraReport? GetReport(string url)
        {
            ArgumentNullException.ThrowIfNull(url);
            string[] parts = url.Split('?', 2);
            var parameters = QueryHelpers.ParseQuery(parts.Length > 1 ? parts[1] : string.Empty);
            string template = parameters.TryGetValue(PrintCatalog.TemplateParameter, out var templateValue) ? templateValue.ToString() : PrintCatalog.StandardTemplate;
            return (parts[0], template) switch
            {
                (PrintCatalog.BaptismCertificate, PrintCatalog.ClassicTemplate) => new BaptismClassicCertificateReport(),
                (PrintCatalog.BaptismCertificate, PrintCatalog.ModernTemplate) => new BaptismModernCertificateReport(),
                (PrintCatalog.BaptismCertificate, _) => new BaptismCertificateReport(),
                (PrintCatalog.ConfirmationCertificate, PrintCatalog.ClassicTemplate) => new ConfirmationClassicCertificateReport(),
                (PrintCatalog.ConfirmationCertificate, PrintCatalog.ModernTemplate) => new ConfirmationModernCertificateReport(),
                (PrintCatalog.ConfirmationCertificate, _) => new ConfirmationCertificateReport(),
                (PrintCatalog.HolyCommunionCertificate, PrintCatalog.ClassicTemplate) => new HolyCommunionClassicCertificateReport(),
                (PrintCatalog.HolyCommunionCertificate, PrintCatalog.ModernTemplate) => new HolyCommunionModernCertificateReport(),
                (PrintCatalog.HolyCommunionCertificate, _) => new HolyCommunionCertificateReport(),
                (PrintCatalog.MatrimonyCertificate, PrintCatalog.ClassicTemplate) => new MatrimonyClassicCertificateReport(),
                (PrintCatalog.MatrimonyCertificate, PrintCatalog.ModernTemplate) => new MatrimonyModernCertificateReport(),
                (PrintCatalog.MatrimonyCertificate, _) => new MatrimonyCertificateReport(),
                _ => null,
            };
        }
    }
}
