namespace CatholicConnect.Institution.API.Tests.Validators.InstitutionDocument
{
    /// <summary>
    /// Tests for <see cref="InstitutionDocumentDTOValidator"/>, <see cref="InstitutionDocumentUpdateDTOValidator"/> and <see cref="InstitutionDocumentQueryDTOValidator"/>: valid
    /// inputs pass, each failing rule (fields, dates, file presence, size, kind by extension and first bytes) answers its message.
    /// </summary>
    public class InstitutionDocumentValidatorsTests
    {
        private readonly InstitutionDocumentDTOValidator _upload = new();

        private static InstitutionDocumentDTO Upload(IFormFile? file)
        {
            return new InstitutionDocumentDTO { DocumentTypeId = 1, Title = "Charter", DocumentDate = new DateTime(2020, 1, 1), ValidTo = new DateTime(2030, 1, 1), File = file };
        }

        [Theory]
        [InlineData("charter.pdf")]
        [InlineData("scan.png")]
        [InlineData("scan.jpeg")]
        public void Upload_AllowedKinds_AreValid(string name)
        {
            ArgumentNullException.ThrowIfNull(name);
            byte[] content = name.EndsWith(".pdf", StringComparison.Ordinal) ? TestFiles.Pdf : name.EndsWith(".png", StringComparison.Ordinal) ? TestFiles.Png : TestFiles.Jpeg;

            Assert.True(_upload.Validate(Upload(TestFiles.File(name, content))).IsValid);
        }

        [Fact]
        public void Upload_NoFile_IsRefused()
        {
            Assert.Contains(_upload.Validate(Upload(null)).Errors, error => error.ErrorMessage == InstitutionDocumentMessages.FileRequired);
        }

        [Fact]
        public void Upload_Over5Mb_IsRefused()
        {
            Assert.Contains(_upload.Validate(Upload(TestFiles.Sized("big.png", InstitutionDocumentLimits.MaxBytes + 1))).Errors, error => error.ErrorMessage == InstitutionDocumentMessages.FileTooLarge);
        }

        [Theory]
        [InlineData("virus.exe")]
        [InlineData("fake.pdf")]
        public void Upload_OtherKindOrWrongSignature_IsRefused(string name)
        {
            var result = _upload.Validate(Upload(TestFiles.File(name, [0x4D, 0x5A, 0x90, 0x00])));

            Assert.Contains(result.Errors, error => error.ErrorMessage == InstitutionDocumentMessages.FileInvalidType);
        }

        [Fact]
        public void Upload_ExpiresBeforeIssued_IsRefused()
        {
            var input = Upload(TestFiles.File("charter.pdf", TestFiles.Pdf));
            input.ValidTo = new DateTime(2019, 1, 1);

            Assert.Contains(_upload.Validate(input).Errors, error => error.ErrorMessage == InstitutionDocumentMessages.ValidToBeforeDate);
        }

        [Theory]
        [InlineData(0, "Charter", InstitutionDocumentMessages.DocumentTypeRequired)]
        [InlineData(1, " ", InstitutionDocumentMessages.TitleRequired)]
        public void Upload_MissingField_AnswersItsMessage(int type, string title, string message)
        {
            var input = Upload(TestFiles.File("charter.pdf", TestFiles.Pdf));
            input.DocumentTypeId = type;
            input.Title = title;

            Assert.Contains(_upload.Validate(input).Errors, error => error.ErrorMessage == message);
        }

        [Fact]
        public void Update_NoIdOrLongNotes_IsRefused_AndValidEditPasses()
        {
            var validator = new InstitutionDocumentUpdateDTOValidator();

            var noId = validator.Validate(new InstitutionDocumentUpdateDTO { Id = 0, DocumentTypeId = 1, Title = "Charter" });
            var notes = validator.Validate(new InstitutionDocumentUpdateDTO { Id = 3, DocumentTypeId = 1, Title = "Charter", Notes = new string('n', InstitutionDocumentLimits.NotesMaxLength + 1) });
            var valid = validator.Validate(new InstitutionDocumentUpdateDTO { Id = 3, DocumentTypeId = 1, Title = "Charter" });

            Assert.Contains(noId.Errors, error => error.ErrorMessage == InstitutionDocumentMessages.DocumentRequired);
            Assert.Contains(notes.Errors, error => error.ErrorMessage == InstitutionDocumentMessages.NotesTooLong);
            Assert.True(valid.IsValid);
        }

        [Theory]
        [InlineData("uploadedAt", true)]
        [InlineData("validTo", true)]
        [InlineData("fileName", false)]
        public void Query_SortColumn_FollowsTheWhitelist(string sortBy, bool valid)
        {
            Assert.Equal(valid, new InstitutionDocumentQueryDTOValidator().Validate(new InstitutionDocumentQueryDTO { SortBy = sortBy }).IsValid);
        }

        [Fact]
        public void Query_NonPositiveType_IsRefused()
        {
            Assert.False(new InstitutionDocumentQueryDTOValidator().Validate(new InstitutionDocumentQueryDTO { DocumentTypeId = 0 }).IsValid);
        }
    }
}
