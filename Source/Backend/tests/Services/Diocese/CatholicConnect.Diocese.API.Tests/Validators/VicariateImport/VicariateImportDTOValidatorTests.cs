namespace CatholicConnect.Diocese.API.Tests.Validators.VicariateImport
{
    /// <summary>
    /// Tests for <see cref="VicariateImportDTOValidator"/>: a workbook must be present, not empty, at most 2 MB and named .xlsx; each refusal has its own message and only the first is reported.
    /// </summary>
    public class VicariateImportDTOValidatorTests
    {
        private static FormFile File(int length, string name)
        {
            byte[] content = new byte[length];
            return new FormFile(new MemoryStream(content), 0, length, "file", name);
        }

        private static string[] Messages(IFormFile? file)
        {
            return [.. new VicariateImportDTOValidator().Validate(new VicariateImportDTO { File = file }).Errors.Select(error => error.ErrorMessage)];
        }

        [Theory]
        [InlineData("vicariates.xlsx")]
        [InlineData("Vicariates.XLSX")]
        public void File_XlsxWithinTheLimits_IsValid(string name)
        {
            Assert.Empty(Messages(File(1024, name)));
        }

        [Fact]
        public void File_AtExactlyTwoMegabytes_IsValid()
        {
            Assert.Empty(Messages(File(VicariateImportLimits.MaxFileBytes, "vicariates.xlsx")));
        }

        [Fact]
        public void File_Missing_FailsWithFileRequired()
        {
            Assert.Equal([DioceseMessages.ImportFileRequired], Messages(null));
        }

        [Fact]
        public void File_Empty_FailsWithFileEmpty()
        {
            Assert.Equal([DioceseMessages.ImportFileEmpty], Messages(File(0, "vicariates.xlsx")));
        }

        [Fact]
        public void File_LargerThanTwoMegabytes_FailsWithFileTooLarge()
        {
            Assert.Equal([DioceseMessages.ImportFileTooLarge], Messages(File(VicariateImportLimits.MaxFileBytes + 1, "vicariates.xlsx")));
        }

        [Theory]
        [InlineData("vicariates.xls")]
        [InlineData("vicariates.csv")]
        [InlineData("vicariates")]
        [InlineData("vicariates.xlsx.exe")]
        public void File_NotNamedXlsx_FailsWithFileType(string name)
        {
            Assert.Equal([DioceseMessages.ImportFileType], Messages(File(1024, name)));
        }
    }
}
