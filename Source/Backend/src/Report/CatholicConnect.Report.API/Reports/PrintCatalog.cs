namespace CatholicConnect.Report.API.Reports
{
    /// <summary>
    /// The names of the reports the DevExpress viewer and the certificate designer can open (the four sacrament certificates), the names of their URL parameters
    /// and the template codes of their layouts (built-in, or a parish's own design). A report URL is "{ReportName}?id={entry id}&amp;template={code}" (for example "BaptismCertificate?id=7&amp;template=Classic"); the parish
    /// app uses the same names (REPORT_VIEWER in reportUtils.ts).
    /// </summary>
    public static class PrintCatalog
    {
        /// <summary>The Baptism Certificate report (Reports/SacramentCertificates/Baptism, a designer layout over one Parish baptism entry; parameter IdParameter).</summary>
        public const string BaptismCertificate = nameof(BaptismCertificate);

        /// <summary>The First Holy Communion Certificate report (Reports/SacramentCertificates/HolyCommunion, a designer layout over one Parish first holy communion entry; parameter IdParameter).</summary>
        public const string HolyCommunionCertificate = nameof(HolyCommunionCertificate);

        /// <summary>The Confirmation Certificate report (Reports/SacramentCertificates/Confirmation, a designer layout over one Parish confirmation entry; parameter IdParameter).</summary>
        public const string ConfirmationCertificate = nameof(ConfirmationCertificate);

        /// <summary>The Holy Matrimony Certificate report (Reports/SacramentCertificates/Matrimony, a designer layout over one Parish matrimony entry; parameter IdParameter).</summary>
        public const string MatrimonyCertificate = nameof(MatrimonyCertificate);

        /// <summary>The entry id parameter of the sacrament certificates (a positive integer; the frontend sends it as "id").</summary>
        public const string IdParameter = "id";

        /// <summary>
        /// The layout parameter of the sacrament certificates: the template code the parish chose in Report Settings (Parish.CertificateTemplate.Code), for example
        /// "BaptismCertificate?id=7&amp;template=Classic". A missing or unknown code prints the Standard layout (LayoutFactory).
        /// </summary>
        public const string TemplateParameter = "template";

        /// <summary>The parameter of the single-use view ticket of a certificate a member views once (phase 16 step C, F9); with it the entry comes from the claimed ticket, not from IdParameter.</summary>
        public const string TicketParameter = "ticket";

        /// <summary>The template code of the first layout of each certificate (the Parish.CertificateTemplate default row of each sacrament).</summary>
        public const string StandardTemplate = "Standard";

        /// <summary>The template code of the black-and-white ornate layout of each certificate (Reports/SacramentCertificates/{Sacrament}/{Sacrament}ClassicCertificateReport).</summary>
        public const string ClassicTemplate = "Classic";

        /// <summary>The template code of the red caption-and-line layout of each certificate (Reports/SacramentCertificates/{Sacrament}/{Sacrament}ModernCertificateReport).</summary>
        public const string ModernTemplate = "Modern";

        /// <summary>
        /// The prefix of the template code of a parish's own certificate template ("Custom" + its Parish.CertificateTemplate.Id, for example "Custom100001"): such a
        /// code is read from the database for the token's parish (its saved layout, the built-in layout an unsaved copy starts from, or a blank page) and can be
        /// opened and saved in the certificate designer (CertificateDesignerController).
        /// </summary>
        public const string CustomTemplatePrefix = "Custom";

        /// <summary>The route of the DevExpress report designer (CertificateDesignerController, from the DevExpress base class), given to the designer model.</summary>
        public const string DesignerUri = "DXXRD";

        /// <summary>The route of the DevExpress document viewer (ReportViewerController, from the DevExpress base class), which the designer's Preview uses.</summary>
        public const string ViewerUri = "DXXRDV";
    }
}
