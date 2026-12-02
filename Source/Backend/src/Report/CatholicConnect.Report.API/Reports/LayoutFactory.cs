namespace CatholicConnect.Report.API.Reports
{
    /// <summary>
    /// Creates the report of a report URL (PrintCatalog: the four sacrament certificates of Reports/SacramentCertificates, each in its Standard, Classic and Modern
    /// layout) and reads the parts of a URL that name a parish's own certificate template (its sacrament and code) and its data type. The caller disposes a report.
    /// </summary>
    public static class LayoutFactory
    {
        /// <summary>
        /// Creates the built-in report of a report URL, without data: the report name (the part before "?") chooses the certificate and the "template" parameter
        /// (PrintCatalog.TemplateParameter, the template code the parish chose in Report Settings) its layout. A missing or unknown template code gives the
        /// Standard layout, so a parish without a choice, or a code the Report API does not know, still prints. A parish's own template (PrintCatalog.CustomTemplatePrefix)
        /// is read from the database by ViewerLayoutStore, not here.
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

        /// <summary>
        /// Reads the certificate template a report URL names: the sacrament of its report name (1 Baptism, 2 First Holy Communion, 3 Confirmation, 4 Matrimony, the
        /// Parish CertificateSacrament values; 0 for a name that is not a certificate) and the "template" code (empty when the URL has none).
        /// </summary>
        /// <param name="url">The report URL, for example "BaptismCertificate?template=Custom100001".</param>
        /// <returns>The sacrament and the template code.</returns>
        public static CertificateLayoutQueryDTO GetTemplateQuery(string url)
        {
            ArgumentNullException.ThrowIfNull(url);
            string[] parts = url.Split('?', 2);
            var parameters = QueryHelpers.ParseQuery(parts.Length > 1 ? parts[1] : string.Empty);
            return new CertificateLayoutQueryDTO
            {
                SacramentType = parts[0] switch
                {
                    PrintCatalog.BaptismCertificate => (int)DefaultNumber.One,
                    PrintCatalog.HolyCommunionCertificate => (int)DefaultNumber.Two,
                    PrintCatalog.ConfirmationCertificate => (int)DefaultNumber.Three,
                    PrintCatalog.MatrimonyCertificate => (int)DefaultNumber.Four,
                    _ => (int)DefaultNumber.Zero,
                },
                Code = parameters.TryGetValue(PrintCatalog.TemplateParameter, out var templateValue) ? templateValue.ToString() : string.Empty,
            };
        }

        /// <summary>
        /// Tells whether a report URL opens a parish's own certificate template: a certificate report name with a "template" code that starts with
        /// PrintCatalog.CustomTemplatePrefix (exact, case-sensitive) followed by more characters.
        /// </summary>
        /// <param name="url">The report URL.</param>
        /// <returns>True for a parish template.</returns>
        public static bool IsCustomTemplate(string url)
        {
            var query = GetTemplateQuery(url);
            return query.SacramentType > 0 && query.Code.Length > PrintCatalog.CustomTemplatePrefix.Length && query.Code.StartsWith(PrintCatalog.CustomTemplatePrefix, StringComparison.Ordinal);
        }

        /// <summary>
        /// Gives the data type of the certificate a report URL names: the one Result type every layout of that certificate (built-in or a parish design) is bound to.
        /// </summary>
        /// <param name="url">The report URL.</param>
        /// <returns>The data type, or null when the report name is not a certificate.</returns>
        public static Type? GetDataType(string url)
        {
            ArgumentNullException.ThrowIfNull(url);
            return url.Split('?', 2)[0] switch
            {
                PrintCatalog.BaptismCertificate => typeof(BaptismCertificateReportResult),
                PrintCatalog.HolyCommunionCertificate => typeof(HolyCommunionCertificateReportResult),
                PrintCatalog.ConfirmationCertificate => typeof(ConfirmationCertificateReportResult),
                PrintCatalog.MatrimonyCertificate => typeof(MatrimonyCertificateReportResult),
                _ => null,
            };
        }

        /// <summary>
        /// Creates the empty page a blank parish template starts from: A4 portrait, a top and bottom margin and one detail band filling the page, bound through an
        /// ObjectDataSource to the certificate's data type, so the designer's Field List offers exactly that certificate's fields.
        /// </summary>
        /// <param name="url">The report URL of the template.</param>
        /// <returns>The blank report, or null when the report name is not a certificate.</returns>
        public static XtraReport? CreateBlankReport(string url)
        {
            var dataType = GetDataType(url);
            if (dataType is null)
            {
                return null;
            }

            var dataSource = new ObjectDataSource { Name = CertificateDesignRules.DataSourceName, DataSource = dataType };
            var report = new XtraReport
            {
                PaperKind = DXPaperKind.A4,
                Landscape = false,
                ReportUnit = ReportUnit.HundredthsOfAnInch,
                Margins = new DXMargins(CertificateDesignRules.BlankMargin, CertificateDesignRules.BlankMargin, CertificateDesignRules.BlankMargin, CertificateDesignRules.BlankMargin),
                DataSource = dataSource,
            };
            report.ComponentStorage.Add(dataSource);
            report.Bands.AddRange([new TopMarginBand { HeightF = CertificateDesignRules.BlankMargin }, new DetailBand { HeightF = CertificateDesignRules.BlankDetailHeight }, new BottomMarginBand { HeightF = CertificateDesignRules.BlankMargin }]);
            return report;
        }
    }
}
