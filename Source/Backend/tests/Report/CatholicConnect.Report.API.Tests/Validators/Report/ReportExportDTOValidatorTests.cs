namespace CatholicConnect.Report.API.Tests.Validators.Report
{
    /// <summary>
    /// Tests for <see cref="ReportExportDTOValidator"/>: a valid request passes, and each failing rule answers with its message.
    /// </summary>
    public sealed class ReportExportDTOValidatorTests
    {
        private readonly ReportExportDTOValidator _validator = new();

        private static ReportExportDTO Valid()
        {
            return new ReportExportDTO { ReportKey = "Diocese.Parish-List_1", Format = ReportFormat.Xlsx, Parameters = new Dictionary<string, string?> { ["FromDate"] = "2026-01-31", ["Search"] = null } };
        }

        private string[] Messages(ReportExportDTO input)
        {
            return [.. _validator.Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void Validate_ValidRequest_HasNoError()
        {
            Assert.Empty(Messages(Valid()));
        }

        [Theory]
        [InlineData("", "Report Key Is Required.")]
        [InlineData("Report Key", "Report Key May Contain Only Letters, Digits, Dots, Hyphens And Underscores.")]
        [InlineData("x;DROP", "Report Key May Contain Only Letters, Digits, Dots, Hyphens And Underscores.")]
        public void Validate_BadKey_ReturnsItsMessage(string key, string message)
        {
            var input = Valid();
            input.ReportKey = key;

            Assert.Contains(message, Messages(input));
        }

        [Fact]
        public void Validate_KeyTooLong_ReturnsItsMessage()
        {
            var input = Valid();
            input.ReportKey = new string('a', ReportLimits.KeyMaxLength + 1);

            Assert.Contains(ReportMessages.ReportKeyTooLong, Messages(input));
        }

        [Fact]
        public void Validate_UnknownFormat_ReturnsItsMessage()
        {
            var input = Valid();
            input.Format = (ReportFormat)9;

            Assert.Contains(ReportMessages.FormatInvalid, Messages(input));
        }

        [Fact]
        public void Validate_NullParameters_ReturnsItsMessage()
        {
            var input = Valid();
            input.Parameters = null!;

            Assert.Contains(ReportMessages.ParametersRequired, Messages(input));
        }

        [Fact]
        public void Validate_TooManyParameters_ReturnsItsMessage()
        {
            var input = Valid();
            input.Parameters = Enumerable.Range(0, ReportLimits.MaxParameterCount + 1).ToDictionary(index => "P" + index, index => (string?)"1");

            Assert.Contains(ReportMessages.TooManyParameters, Messages(input));
        }

        [Theory]
        [InlineData("1Start")]
        [InlineData("From Date")]
        [InlineData("@ParishId")]
        public void Validate_BadParameterName_ReturnsItsMessage(string name)
        {
            var input = Valid();
            input.Parameters[name] = "1";

            Assert.Contains(ReportMessages.ParameterNameInvalid, Messages(input));
        }

        [Fact]
        public void Validate_SameNameInOtherCase_ReturnsItsMessage()
        {
            var input = Valid();
            input.Parameters["FROMDATE"] = "2026-02-01";

            Assert.Contains(ReportMessages.ParameterNameDuplicate, Messages(input));
        }

        [Fact]
        public void Validate_ValueTooLong_ReturnsItsMessage()
        {
            var input = Valid();
            input.Parameters["Search"] = new string('a', ReportLimits.ParameterValueMaxLength + 1);

            Assert.Contains(ReportMessages.ParameterValueTooLong, Messages(input));
        }
    }
}
