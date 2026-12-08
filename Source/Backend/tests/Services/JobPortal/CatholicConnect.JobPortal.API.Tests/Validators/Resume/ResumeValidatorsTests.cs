namespace CatholicConnect.JobPortal.API.Tests.Validators.Resume
{
    /// <summary>
    /// Tests for the résumé validators (PHASE.md D3-7): a file and a display name pass (the name defaults to the file name), and each rule refuses its own bad
    /// value with its catalog message. The size and the type by content are the service's checks (413, 415).
    /// </summary>
    public class ResumeValidatorsTests
    {
        /// <summary>Builds an uploaded file.</summary>
        /// <param name="name">The file name.</param>
        /// <param name="length">The length in bytes.</param>
        /// <returns>The upload.</returns>
        private static FormFile Upload(string name, int length = 8)
        {
            return new FormFile(new MemoryStream(new byte[length]), 0, length, "file", name);
        }

        /// <summary>Validates an upload and returns the error messages.</summary>
        /// <param name="input">The upload.</param>
        /// <returns>The error messages, without duplicates.</returns>
        private static List<string> ErrorsOf(ResumeUploadDTO input)
        {
            return [.. new ResumeUploadDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage).Distinct()];
        }

        /// <summary>Validates a rename and returns the error messages.</summary>
        /// <param name="input">The rename.</param>
        /// <returns>The error messages, without duplicates.</returns>
        private static List<string> ErrorsOf(ResumeRenameDTO input)
        {
            return [.. new ResumeRenameDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage).Distinct()];
        }

        [Fact]
        public void Upload_FileWithOrWithoutName_IsValid()
        {
            Assert.Empty(ErrorsOf(new ResumeUploadDTO { File = Upload("cv.pdf"), Name = "My CV" }));
            Assert.Empty(ErrorsOf(new ResumeUploadDTO { File = Upload("cv.pdf") }));
        }

        [Fact]
        public void Upload_NoFileOrEmpty_IsRefused()
        {
            Assert.Equal([JobPortalMessages.ResumeFileRequired], ErrorsOf(new ResumeUploadDTO()));
            Assert.Equal([JobPortalMessages.ResumeFileRequired], ErrorsOf(new ResumeUploadDTO { File = Upload("cv.pdf", 0) }));
        }

        [Fact]
        public void Upload_NoNameAndNoFileName_IsRefused()
        {
            Assert.Contains(JobPortalMessages.ResumeNameRequired, ErrorsOf(new ResumeUploadDTO { File = Upload(".pdf"), Name = " " }));
        }

        [Theory]
        [InlineData("a/b")]
        [InlineData("cv:1")]
        [InlineData("cv?")]
        [InlineData("\"cv\"")]
        public void Upload_NameWithAForbiddenCharacter_IsRefused(string name)
        {
            Assert.Contains(JobPortalMessages.ResumeNameInvalid, ErrorsOf(new ResumeUploadDTO { File = Upload("cv.pdf"), Name = name }));
        }

        [Theory]
        [InlineData("cv\u202Excod.exe")]
        [InlineData("cv\nname")]
        [InlineData("cv\u0000")]
        [InlineData("cv\u200B")]
        public void Upload_NameWithAControlOrFormatCharacter_IsRefused(string name)
        {
            Assert.Contains(JobPortalMessages.ResumeNameInvalid, ErrorsOf(new ResumeUploadDTO { File = Upload("cv.pdf"), Name = name }));
            Assert.Contains(JobPortalMessages.ResumeNameInvalid, ErrorsOf(new ResumeRenameDTO { Id = 3, Name = name }));
        }

        [Fact]
        public void Upload_NameTooLong_IsRefused()
        {
            Assert.Contains(JobPortalMessages.ResumeNameInvalid, ErrorsOf(new ResumeUploadDTO { File = Upload("cv.pdf"), Name = new string('n', ResumeLimits.NameMaxLength + 1) }));
        }

        [Fact]
        public void Rename_Valid_IsValid()
        {
            Assert.Empty(ErrorsOf(new ResumeRenameDTO { Id = 3, Name = "Teaching CV" }));
        }

        [Fact]
        public void Rename_EachRule_RefusesItsValue()
        {
            Assert.Contains(JobPortalMessages.ResumeIdRequired, ErrorsOf(new ResumeRenameDTO { Id = 0, Name = "CV" }));
            Assert.Contains(JobPortalMessages.ResumeNameRequired, ErrorsOf(new ResumeRenameDTO { Id = 3, Name = " " }));
            Assert.Contains(JobPortalMessages.ResumeNameInvalid, ErrorsOf(new ResumeRenameDTO { Id = 3, Name = "a<b" }));
            Assert.Contains(JobPortalMessages.ResumeNameInvalid, ErrorsOf(new ResumeRenameDTO { Id = 3, Name = new string('n', ResumeLimits.NameMaxLength + 1) }));
        }
    }
}
