namespace CatholicConnect.Report.API.Tests.Validators.Report
{
    /// <summary>
    /// Tests for <see cref="CertificateReportQueryDTOValidator"/> (Confirmation, First Holy Communion and Holy Matrimony Certificates): a positive entry id is valid;
    /// zero or a negative id is refused with its message.
    /// </summary>
    public class CertificateReportQueryDTOValidatorTests
    {
        private readonly CertificateReportQueryDTOValidator _validator = new();

        [Fact]
        public void Validate_PositiveId_IsValid()
        {
            var result = _validator.Validate(new CertificateReportQueryDTO { Id = 7 });

            Assert.True(result.IsValid);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void Validate_IdNotPositive_ReturnsCertificateEntryInvalid(int id)
        {
            var result = _validator.Validate(new CertificateReportQueryDTO { Id = id });

            Assert.Equal(ReportMessages.CertificateEntryInvalid, Assert.Single(result.Errors).ErrorMessage);
        }
    }
}
