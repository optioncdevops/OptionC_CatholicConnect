namespace CatholicConnect.Donor.API.Tests.Validators.DonorImport
{
    /// <summary>
    /// Tests for the import validators (<see cref="DonorImportFileDTOValidator"/>, <see cref="DonorImportCommitDTOValidator"/>,
    /// <see cref="DonorImportQueryDTOValidator"/>): the file is required, at most 2 MB and .xlsx; a commit has 1 to 2,000 rows.
    /// </summary>
    public class DonorImportValidatorTests
    {
        private static FormFile File(int length, string name = "donors.xlsx")
        {
            return new FormFile(new MemoryStream(new byte[length]), 0, length, "file", name);
        }

        [Fact]
        public void File_ValidWorkbook_IsValid()
        {
            Assert.True(new DonorImportFileDTOValidator().Validate(new DonorImportFileDTO { File = File(100) }).IsValid);
            Assert.True(new DonorImportFileDTOValidator().Validate(new DonorImportFileDTO { File = File(DonorImportLimits.MaxFileBytes, "DONORS.XLSX") }).IsValid);
        }

        [Fact]
        public void File_Missing_FailsWithRequired()
        {
            Assert.Equal(DonorMessages.ImportFileRequired, Assert.Single(new DonorImportFileDTOValidator().Validate(new DonorImportFileDTO()).Errors).ErrorMessage);
            Assert.Equal(DonorMessages.ImportFileRequired, Assert.Single(new DonorImportFileDTOValidator().Validate(new DonorImportFileDTO { File = File(0) }).Errors).ErrorMessage);
        }

        [Fact]
        public void File_Over2MB_FailsWithTooLarge()
        {
            Assert.Equal(DonorMessages.ImportFileTooLarge, Assert.Single(new DonorImportFileDTOValidator().Validate(new DonorImportFileDTO { File = File(DonorImportLimits.MaxFileBytes + 1) }).Errors).ErrorMessage);
        }

        [Theory]
        [InlineData("donors.xls")]
        [InlineData("donors.csv")]
        [InlineData("donors")]
        public void File_NotXlsx_FailsWithType(string name)
        {
            Assert.Equal(DonorMessages.ImportFileType, Assert.Single(new DonorImportFileDTOValidator().Validate(new DonorImportFileDTO { File = File(10, name) }).Errors).ErrorMessage);
        }

        [Fact]
        public void Commit_RowCount_From1To2000()
        {
            var validator = new DonorImportCommitDTOValidator();

            Assert.Equal(DonorMessages.ImportNoRows, Assert.Single(validator.Validate(new DonorImportCommitDTO()).Errors).ErrorMessage);
            Assert.True(validator.Validate(new DonorImportCommitDTO { Rows = [.. Enumerable.Range(0, DonorImportLimits.MaxDataRows).Select(_ => new DonorImportRowDTO())] }).IsValid);
            Assert.Equal(DonorMessages.ImportTooManyRows, Assert.Single(validator.Validate(new DonorImportCommitDTO { Rows = [.. Enumerable.Range(0, DonorImportLimits.MaxDataRows + 1).Select(_ => new DonorImportRowDTO())] }).Errors).ErrorMessage);
        }

        [Fact]
        public void Query_PageSizeAboveTheMaximum_Fails()
        {
            Assert.False(new DonorImportQueryDTOValidator().Validate(new DonorImportQueryDTO { PageSize = 1000 }).IsValid);
            Assert.True(new DonorImportQueryDTOValidator().Validate(new DonorImportQueryDTO()).IsValid);
        }
    }
}
