namespace CatholicConnect.Diocese.API.Tests.Validators.ParishImport
{
    /// <summary>
    /// Tests for <see cref="ParishImportDTOValidator"/>: a workbook must be present, not empty, at most 2 MB and named .xlsx; each refusal has its own message and only the first is reported.
    /// </summary>
    public class ParishImportDTOValidatorTests
    {
        private static FormFile File(int length, string name)
        {
            byte[] content = new byte[length];
            return new FormFile(new MemoryStream(content), 0, length, "file", name);
        }

        private static string[] Messages(IFormFile? file)
        {
            return [.. new ParishImportDTOValidator().Validate(new ParishImportDTO { File = file }).Errors.Select(error => error.ErrorMessage)];
        }

        [Theory]
        [InlineData("parishes.xlsx")]
        [InlineData("Parishes.XLSX")]
        public void File_XlsxWithinTheLimits_IsValid(string name)
        {
            Assert.Empty(Messages(File(1024, name)));
        }

        [Fact]
        public void File_AtExactlyTwoMegabytes_IsValid()
        {
            Assert.Empty(Messages(File(ParishImportLimits.MaxFileBytes, "parishes.xlsx")));
        }

        [Fact]
        public void File_Missing_FailsWithFileRequired()
        {
            Assert.Equal([DioceseMessages.ImportFileRequired], Messages(null));
        }

        [Fact]
        public void File_Empty_FailsWithFileEmpty()
        {
            Assert.Equal([DioceseMessages.ImportFileEmpty], Messages(File(0, "parishes.xlsx")));
        }

        [Fact]
        public void File_LargerThanTwoMegabytes_FailsWithFileTooLarge()
        {
            Assert.Equal([DioceseMessages.ImportFileTooLarge], Messages(File(ParishImportLimits.MaxFileBytes + 1, "parishes.xlsx")));
        }

        [Theory]
        [InlineData("parishes.xls")]
        [InlineData("parishes.csv")]
        [InlineData("parishes")]
        [InlineData("parishes.xlsx.exe")]
        public void File_NotNamedXlsx_FailsWithFileType(string name)
        {
            Assert.Equal([DioceseMessages.ImportFileType], Messages(File(1024, name)));
        }
    }
}
