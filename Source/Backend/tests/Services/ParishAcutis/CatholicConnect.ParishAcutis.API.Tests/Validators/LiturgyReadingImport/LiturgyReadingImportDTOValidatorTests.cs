namespace CatholicConnect.ParishAcutis.API.Tests.Validators.LiturgyReadingImport
{
    /// <summary>
    /// Tests for <see cref="LiturgyReadingImportDTOValidator"/>: a named .xlsx file of 1 byte to 2 MB passes and each failing rule gives its catalog message.
    /// </summary>
    public class LiturgyReadingImportDTOValidatorTests
    {
        private static LiturgyReadingImportDTO Input(long length, string fileName)
        {
            return new LiturgyReadingImportDTO { File = new FormFile(new MemoryStream([0x50, 0x4B]), 0, length, "file", fileName) };
        }

        private static string[] Messages(LiturgyReadingImportDTO input)
        {
            return [.. new LiturgyReadingImportDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        [Theory]
        [InlineData(1, "readings.xlsx")]
        [InlineData(2048, "Readings 2027.XLSX")]
        [InlineData(LiturgyReadingImportLimits.MaxFileBytes, "readings.xlsx")]
        public void Validate_NamedXlsxFileWithinTheLimit_Passes(long length, string fileName)
        {
            Assert.Empty(Messages(Input(length, fileName)));
        }

        [Fact]
        public void Validate_NoFile_RequiresAFile()
        {
            Assert.Equal(["File Is Required."], Messages(new LiturgyReadingImportDTO()));
        }

        [Fact]
        public void Validate_EmptyFile_IsRefused()
        {
            Assert.Equal(["File Is Empty."], Messages(Input(0, "readings.xlsx")));
        }

        [Fact]
        public void Validate_FileOverTwoMegabytes_IsRefused()
        {
            Assert.Equal(["File Must Be At Most 2 MB."], Messages(Input(LiturgyReadingImportLimits.MaxFileBytes + 1, "readings.xlsx")));
        }

        [Theory]
        [InlineData("readings.xls")]
        [InlineData("readings.csv")]
        [InlineData("readings.xlsx.exe")]
        [InlineData("readings")]
        public void Validate_FileThatIsNotNamedXlsx_IsRefused(string fileName)
        {
            Assert.Equal(["File Must Be An Excel Workbook (.xlsx)."], Messages(Input(100, fileName)));
        }

        [Fact]
        public void Validate_SeveralProblems_StopsAtTheFirst()
        {
            Assert.Equal(["File Is Empty."], Messages(Input(0, "readings.csv")));
        }

        [Theory]
        [InlineData("READINGS.XLSX")]
        [InlineData("Readings.XlSx")]
        [InlineData("readings.2027.XLSX")]
        public void Validate_UpperOrMixedCaseExtension_Passes(string fileName)
        {
            Assert.Empty(Messages(Input(100, fileName)));
        }
    }
}
