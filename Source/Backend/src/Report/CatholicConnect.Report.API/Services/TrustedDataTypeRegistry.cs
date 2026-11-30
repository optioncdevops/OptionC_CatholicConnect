namespace CatholicConnect.Report.API.Services
{
    /// <summary>
    /// Registers the data types of the reports as trusted for DevExpress deserialization: DevExpress refuses a layout whose ObjectDataSource
    /// names a type it does not trust (a designer report such as DXItem carries its type in the layout). Add the data type of every new report
    /// and every Result type it holds, child Results included.
    /// </summary>
    public static class TrustedDataTypeRegistry
    {
        /// <summary>
        /// Registers the report data types; called once at start-up by ServiceExtension.AddReportingSetup.
        /// </summary>
        public static void Register()
        {
            DeserializationSettings.RegisterTrustedClass(typeof(DioceseListReportResult));
            DeserializationSettings.RegisterTrustedClass(typeof(BaptismCertificateReportResult));
            DeserializationSettings.RegisterTrustedClass(typeof(ConfirmationCertificateReportResult));
            DeserializationSettings.RegisterTrustedClass(typeof(EucharistCertificateReportResult));
            DeserializationSettings.RegisterTrustedClass(typeof(MatrimonyCertificateReportResult));
            DeserializationSettings.RegisterTrustedClass(typeof(CertificatePersonResult));
            DeserializationSettings.RegisterTrustedClass(typeof(CertificateBaseResult));
        }
    }
}
