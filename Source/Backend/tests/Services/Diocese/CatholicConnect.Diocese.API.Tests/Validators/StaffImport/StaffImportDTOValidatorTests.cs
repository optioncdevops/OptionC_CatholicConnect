namespace CatholicConnect.Diocese.API.Tests.Validators.StaffImport
{
    /// <summary>
    /// Tests for <see cref="StaffImportDTOValidator"/>: a workbook must be present, not empty, at most 2 MB and named .xlsx; each refusal has its own message and only the first is reported.
    /// </summary>
    public class StaffImportDTOValidatorTests
    {
        private static FormFile File(int length, string name)
        {
            byte[] content = new byte[length];
            return new FormFile(new MemoryStream(content), 0, length, "file", name);
        }

        private static string[] Messages(IFormFile? file)
        {
            return [.. new StaffImportDTOValidator().Validate(new StaffImportDTO { File = file }).Errors.Select(error => error.ErrorMessage)];
        }

        [Theory]
        [InlineData("staff.xlsx")]
        [InlineData("Staff.XLSX")]
        public void File_XlsxWithinTheLimits_IsValid(string name)
        {
            Assert.Empty(Messages(File(1024, name)));
        }

        [Fact]
        public void File_AtExactlyTwoMegabytes_IsValid()
        {
            Assert.Empty(Messages(File(StaffImportLimits.MaxFileBytes, "staff.xlsx")));
        }

        [Fact]
        public void File_Missing_FailsWithFileRequired()
        {
            Assert.Equal([DioceseMessages.ImportFileRequired], Messages(null));
        }

        [Fact]
        public void File_Empty_FailsWithFileEmpty()
        {
            Assert.Equal([DioceseMessages.ImportFileEmpty], Messages(File(0, "staff.xlsx")));
        }

        [Fact]
        public void File_LargerThanTwoMegabytes_FailsWithFileTooLarge()
        {
            Assert.Equal([DioceseMessages.ImportFileTooLarge], Messages(File(StaffImportLimits.MaxFileBytes + 1, "staff.xlsx")));
        }

        [Theory]
        [InlineData("staff.xls")]
        [InlineData("staff.csv")]
        [InlineData("staff")]
        [InlineData("staff.xlsx.exe")]
        public void File_NotNamedXlsx_FailsWithFileType(string name)
        {
            Assert.Equal([DioceseMessages.ImportFileType], Messages(File(1024, name)));
        }
    }

    /// <summary>
    /// Tests for <see cref="StaffImportCommitDTOValidator"/>: the file rules of the upload and the rules of the default password (required, 8 to 40 characters, a lower-case letter, an upper-case letter,
    /// a digit and a special character, typed twice).
    /// </summary>
    public class StaffImportCommitDTOValidatorTests
    {
        private const string GoodPassword = "Defaultp@ss1";

        private static FormFile File(int length, string name)
        {
            return new FormFile(new MemoryStream(new byte[length]), 0, length, "file", name);
        }

        private static string[] Messages(IFormFile? file, string? password, string? confirm)
        {
            return [.. new StaffImportCommitDTOValidator().Validate(new StaffImportCommitDTO { File = file, DefaultPassword = password, ConfirmPassword = confirm }).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void Commit_FileAndStrongPasswordTypedTwice_IsValid()
        {
            Assert.Empty(Messages(File(1024, "staff.xlsx"), GoodPassword, GoodPassword));
        }

        [Fact]
        public void Commit_FileMissing_FailsWithFileRequired()
        {
            Assert.Contains(DioceseMessages.ImportFileRequired, Messages(null, GoodPassword, GoodPassword));
        }

        [Fact]
        public void Commit_WrongFileType_FailsWithFileType()
        {
            Assert.Contains(DioceseMessages.ImportFileType, Messages(File(1024, "staff.csv"), GoodPassword, GoodPassword));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        public void Commit_PasswordMissing_FailsWithPasswordRequired(string? password)
        {
            Assert.Contains(DioceseMessages.PasswordRequired, Messages(File(1024, "staff.xlsx"), password, password));
        }

        [Fact]
        public void Commit_PasswordTooShort_FailsWithTooShort()
        {
            Assert.Contains(DioceseMessages.NewPasswordTooShort, Messages(File(1024, "staff.xlsx"), "Ab1@", "Ab1@"));
        }

        [Fact]
        public void Commit_PasswordTooLong_FailsWithTooLong()
        {
            string password = "Aa1@" + new string('x', AuthenticationLimits.PasswordMaxLength);

            Assert.Contains(DioceseMessages.PasswordTooLong, Messages(File(1024, "staff.xlsx"), password, password));
        }

        [Theory]
        [InlineData("alllowercase1@")]
        [InlineData("ALLUPPERCASE1@")]
        [InlineData("NoDigitsHere@@")]
        [InlineData("NoSpecial12345")]
        public void Commit_PasswordWithoutEveryKindOfCharacter_FailsWithWeak(string password)
        {
            Assert.Contains(DioceseMessages.NewPasswordWeak, Messages(File(1024, "staff.xlsx"), password, password));
        }

        [Fact]
        public void Commit_ConfirmationDiffers_FailsWithDoNotMatch()
        {
            Assert.Equal([DioceseMessages.PasswordsDoNotMatch], Messages(File(1024, "staff.xlsx"), GoodPassword, "Other@pass12"));
        }

        [Fact]
        public void Commit_PasswordIsNeverPartOfAnErrorMessage()
        {
            string[] messages = Messages(File(1024, "staff.xlsx"), "weak", "different");

            Assert.DoesNotContain(messages, message => message.Contains("weak", StringComparison.OrdinalIgnoreCase) && message.Contains("different", StringComparison.OrdinalIgnoreCase));
            Assert.DoesNotContain(messages, message => message.Contains("different", StringComparison.Ordinal));
        }
    }
}
