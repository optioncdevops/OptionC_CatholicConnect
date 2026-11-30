namespace CatholicConnect.Report.API.Tests.Services
{
    /// <summary>
    /// Tests for <see cref="DesignerDataTypeProvider"/> and <see cref="TrustedDataTypeRegistry"/>: the designer's ObjectDataSource wizard offers
    /// the report data types, and registering them as trusted succeeds (it runs once at start-up and may run again in tests).
    /// </summary>
    public class DesignerDataTypeProviderTests
    {
        [Fact]
        public void GetAvailableTypes_AnyContext_OffersTheDioceseListRows()
        {
            var types = new DesignerDataTypeProvider().GetAvailableTypes(string.Empty);

            Assert.Contains(typeof(DioceseListReportResult), types);
        }

        [Fact]
        public void GetAvailableTypes_AnyContext_OffersTheBaptismCertificateRow()
        {
            var types = new DesignerDataTypeProvider().GetAvailableTypes(string.Empty);

            Assert.Contains(typeof(BaptismCertificateReportResult), types);
        }

        [Theory]
        [InlineData(typeof(ConfirmationCertificateReportResult))]
        [InlineData(typeof(EucharistCertificateReportResult))]
        [InlineData(typeof(MatrimonyCertificateReportResult))]
        public void GetAvailableTypes_AnyContext_OffersTheSacramentCertificateRows(Type rowType)
        {
            var types = new DesignerDataTypeProvider().GetAvailableTypes(string.Empty);

            Assert.Contains(rowType, types);
        }

        [Fact]
        public void Register_CalledTwice_DoesNotThrow()
        {
            var error = Record.Exception(() =>
            {
                TrustedDataTypeRegistry.Register();
                TrustedDataTypeRegistry.Register();
            });

            Assert.Null(error);
        }
    }
}
