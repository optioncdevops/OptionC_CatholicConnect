namespace CatholicConnect.Report.API.Services
{
    /// <summary>
    /// The data types the ObjectDataSource wizard of the DevExpress report designer offers as data sources (registered in
    /// ServiceExtension.AddReportingSetup). Add the data type of every new designer report here and in TrustedDataTypeRegistry.
    /// </summary>
    public class DesignerDataTypeProvider: IObjectDataSourceWizardTypeProvider
    {
        /// <summary>
        /// Gives the data types of the reports.
        /// </summary>
        /// <param name="context">The wizard context (not used: every report offers the same list).</param>
        /// <returns>The data types.</returns>
        public IEnumerable<Type> GetAvailableTypes(string context)
        {
            return [typeof(DioceseListReportResult), typeof(BaptismCertificateReportResult), typeof(ConfirmationCertificateReportResult), typeof(EucharistCertificateReportResult), typeof(MatrimonyCertificateReportResult)];
        }
    }
}
