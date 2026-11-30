namespace CatholicConnect.Report.API.Tests.Validators.Report
{
    /// <summary>
    /// Tests for <see cref="BaptismCertificateReportQueryDTOValidator"/>: a positive entry id is valid; zero or a negative id is refused with its message.
    /// </summary>
    public class BaptismCertificateReportQueryDTOValidatorTests
    {
        private readonly BaptismCertificateReportQueryDTOValidator _validator = new();

        [Fact]
        public void Validate_PositiveId_IsValid()
        {
            var result = _validator.Validate(new BaptismCertificateReportQueryDTO { Id = 7 });

            Assert.True(result.IsValid);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void Validate_IdNotPositive_ReturnsBaptismEntryInvalid(int id)
        {
            var result = _validator.Validate(new BaptismCertificateReportQueryDTO { Id = id });

            Assert.Equal(ReportMessages.BaptismEntryInvalid, Assert.Single(result.Errors).ErrorMessage);
        }
    }
}
