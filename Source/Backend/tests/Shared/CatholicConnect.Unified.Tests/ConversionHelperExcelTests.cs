namespace CatholicConnect.Unified.Tests
{
    /// <summary>
    /// Tests for ConversionHelper.ToCellText: the text an uploaded workbook cell is read as.
    /// </summary>
    public class ConversionHelperExcelTests
    {
        [Fact]
        public void ToCellText_Null_IsNull()
        {
            Assert.Null(ConversionHelper.ToCellText(null, false, false));
        }

        [Theory]
        [InlineData("  Anna ", false, "Anna")]
        [InlineData("  Pass word ", true, "  Pass word ")]
        [InlineData("   ", false, null)]
        [InlineData("   ", true, null)]
        [InlineData("", false, null)]
        public void ToCellText_Text_TrimsUnlessSpacesAreKept(string value, bool keepSpaces, string? expected)
        {
            Assert.Equal(expected, ConversionHelper.ToCellText(value, false, keepSpaces));
        }

        [Fact]
        public void ToCellText_Date_IsIsoDate()
        {
            Assert.Equal("1990-05-17", ConversionHelper.ToCellText(new DateTime(1990, 5, 17, 13, 45, 0, DateTimeKind.Unspecified), false, false));
        }

        [Fact]
        public void ToCellText_SerialInDateColumn_IsIsoDate()
        {
            Assert.Equal("1990-05-17", ConversionHelper.ToCellText(new DateTime(1990, 5, 17, 0, 0, 0, DateTimeKind.Unspecified).ToOADate(), true, false));
        }

        [Theory]
        [InlineData(9876543210d, false, "9876543210")]
        [InlineData(12345d, false, "12345")]
        [InlineData(12.5d, false, "12.5")]
        [InlineData(0.5d, true, "0.5")]
        [InlineData(3000000d, true, "3000000")]
        public void ToCellText_Number_KeepsEveryDigit(double value, bool isDate, string expected)
        {
            Assert.Equal(expected, ConversionHelper.ToCellText(value, isDate, false));
        }

        [Theory]
        [InlineData(true, "Yes")]
        [InlineData(false, "No")]
        public void ToCellText_Boolean_IsYesOrNo(bool value, string expected)
        {
            Assert.Equal(expected, ConversionHelper.ToCellText(value, false, false));
        }

        [Fact]
        public void ToCellText_CultureWithCommaDecimal_StillUsesDot()
        {
            var original = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = new CultureInfo("de-DE");

                Assert.Equal("12.5", ConversionHelper.ToCellText(12.5d, false, false));
                Assert.Equal("2024-12-05", ConversionHelper.ToCellText(new DateTime(2024, 12, 5, 0, 0, 0, DateTimeKind.Unspecified), false, false));
            }
            finally
            {
                CultureInfo.CurrentCulture = original;
            }
        }
    }
}
