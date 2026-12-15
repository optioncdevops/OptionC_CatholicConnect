namespace CatholicConnect.Report.API.Tests.Reports
{
    /// <summary>
    /// Tests for <see cref="CertificateSampleData"/>: each of the four certificate data types gets one invented row of its own type with its names and dates filled,
    /// any other type gets no data, and a null type is refused.
    /// </summary>
    public class CertificateSampleDataTests
    {
        [Theory]
        [InlineData(typeof(BaptismCertificateReportResult))]
        [InlineData(typeof(HolyCommunionCertificateReportResult))]
        [InlineData(typeof(ConfirmationCertificateReportResult))]
        [InlineData(typeof(MatrimonyCertificateReportResult))]
        public void Create_CertificateDataType_ReturnsOneRowOfTheTypeWithTheParishHeader(Type dataType)
        {
            var rows = CertificateSampleData.Create(dataType);

            Assert.NotNull(rows);
            var row = Assert.IsAssignableFrom<CertificateBaseResult>(Assert.Single(rows));
            Assert.IsType(dataType, row);
            Assert.False(string.IsNullOrEmpty(row.ParishName));
            Assert.False(string.IsNullOrEmpty(row.DioceseName));
            Assert.False(string.IsNullOrEmpty(row.PastorName));
        }

        [Fact]
        public void Create_Baptism_FillsThePersonAndTheBaptismDate()
        {
            var row = Assert.IsType<BaptismCertificateReportResult>(Assert.Single(CertificateSampleData.Create(typeof(BaptismCertificateReportResult))!));

            Assert.False(string.IsNullOrEmpty(row.FirstName));
            Assert.False(string.IsNullOrEmpty(row.LastName));
            Assert.NotEqual(default, row.BaptismDate);
        }

        [Fact]
        public void Create_Matrimony_FillsTheGroomTheBrideAndTheMarriageDate()
        {
            var row = Assert.IsType<MatrimonyCertificateReportResult>(Assert.Single(CertificateSampleData.Create(typeof(MatrimonyCertificateReportResult))!));

            Assert.False(string.IsNullOrEmpty(row.GroomFirstName));
            Assert.False(string.IsNullOrEmpty(row.BrideFirstName));
            Assert.NotEqual(default, row.MarriageDate);
        }

        [Fact]
        public void Create_OtherType_ReturnsNull()
        {
            Assert.Null(CertificateSampleData.Create(typeof(CertificateLayoutQueryDTO)));
        }

        [Fact]
        public void Create_NullType_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => CertificateSampleData.Create(null!));
        }
    }
}
