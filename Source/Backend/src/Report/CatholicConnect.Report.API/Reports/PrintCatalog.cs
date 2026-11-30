namespace CatholicConnect.Report.API.Reports
{
    /// <summary>
    /// The names of the reports the DevExpress viewer can open (the four sacrament certificates) and the name of their URL parameter. A report URL is
    /// "{ReportName}?id={entry id}" (for example "BaptismCertificate?id=7"); the parish app uses the same names (REPORT_VIEWER in reportUtils.ts).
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
    }
}
