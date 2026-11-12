namespace CatholicConnect.Parish.API.Tests.Validators.Import
{
    /// <summary>
    /// Tests for the import validators: the upload (a file, its size, its name, an .xlsx workbook by extension and zip signature), the row query and the confirm.
    /// </summary>
    public class ImportValidatorTests
    {
        private static readonly byte[] _zip = [0x50, 0x4B, 0x03, 0x04, 0x14, 0x00];

        private static List<string> Errors(ImportFileDTO input)
        {
            return [.. new ImportFileDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        private static ImportFileDTO Upload(byte[] content, string fileName)
        {
            return new ImportFileDTO { File = new FormFile(new MemoryStream(content), 0, content.Length, "File", fileName) };
        }

        [Fact]
        public void File_XlsxWithTheZipSignature_IsValid()
        {
            Assert.Empty(Errors(Upload(_zip, "staff.XLSX")));
        }

        [Fact]
        public void File_Missing_IsRequired()
        {
            Assert.Equal([ParishMessages.ImportFileRequired], Errors(new ImportFileDTO()));
        }

        [Fact]
        public void File_Empty_IsRequired()
        {
            Assert.Equal([ParishMessages.ImportFileRequired], Errors(Upload([], "staff.xlsx")));
        }

        [Fact]
        public void File_AboveTheLimit_IsTooLarge()
        {
            var input = new ImportFileDTO { File = new FormFile(new MemoryStream(_zip), 0, ImportLimits.FileMaxBytes + 1, "File", "staff.xlsx") };

            Assert.Equal([ParishMessages.ImportFileTooLarge], Errors(input));
        }

        [Fact]
        public void File_NameTooLong_IsRefused()
        {
            Assert.Equal([ParishMessages.ImportFileNameTooLong], Errors(Upload(_zip, new string('a', ImportLimits.FileNameMaxLength) + ".xlsx")));
        }

        [Theory]
        [InlineData("staff.xls")]
        [InlineData("staff.csv")]
        [InlineData("staff")]
        public void File_OtherExtension_IsNotAWorkbook(string fileName)
        {
            Assert.Equal([ParishMessages.ImportFileInvalidType], Errors(Upload(_zip, fileName)));
        }

        [Fact]
        public void File_XlsxNameWithoutTheZipSignature_IsNotAWorkbook()
        {
            Assert.Equal([ParishMessages.ImportFileInvalidType], Errors(Upload(Encoding.UTF8.GetBytes("First Name,Last Name"), "staff.xlsx")));
        }

        [Fact]
        public void RowQuery_Defaults_AreValidAndAnOversizedPageIsNot()
        {
            Assert.True(new ImportRowQueryDTOValidator().Validate(new ImportRowQueryDTO { HasErrors = true }).IsValid);
            Assert.False(new ImportRowQueryDTOValidator().Validate(new ImportRowQueryDTO { PageSize = 1_000 }).IsValid);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-3)]
        public void Confirm_BatchNotPositive_IsInvalid(int batchId)
        {
            var errors = new ImportConfirmDTOValidator().Validate(new ImportConfirmDTO { BatchId = batchId }).Errors;

            Assert.Equal([ParishMessages.ImportBatchInvalid], errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void Confirm_Batch_IsValid()
        {
            Assert.True(new ImportConfirmDTOValidator().Validate(new ImportConfirmDTO { BatchId = 1 }).IsValid);
        }
    }
}
