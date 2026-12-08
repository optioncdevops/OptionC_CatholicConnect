namespace CatholicConnect.Institution.Application.Tests.Services.StaffCredential
{
    /// <summary>
    /// Tests for <see cref="StaffCredentialService"/> (Licences And Certifications and Catechist Certification tabs, IN5): the reads, every write outcome with its status code
    /// and message, the copy handling and the token guard.
    /// </summary>
    public class StaffCredentialServiceTests
    {
        private readonly FakeStaffCredentialRepository _repository = new();
        private readonly FakeFileHandlerService _files = new();

        private StaffCredentialService Service(UserContextData? user = null)
        {
            return new StaffCredentialService(_repository, _files, user ?? TestData.Token(14, 2), NullLogger<StaffCredentialService>.Instance);
        }

        private static StaffCredentialDTO Credential(IFormFile? file = null)
        {
            return new StaffCredentialDTO { StaffId = 12, CredentialKind = (byte)CredentialKind.Licence, CredentialTypeId = 1, Number = "TL-0001", File = file };
        }

        [Fact]
        public async Task Reads_AnswerTheData()
        {
            var list = await Service().GetListAsync(new StaffCredentialQueryDTO { StaffId = 12 });
            var one = await Service().GetByIdAsync(7);
            var types = await Service().GetTypesAsync(3);

            ResultArgs[] all = [list, one, types];
            Assert.All(all, result => Assert.Equal(ErrorCodes.Success, result.StatusCode));
            Assert.Same(_repository.Credential, one.ResultData);
            Assert.Equal((byte?)3, Assert.Single(_repository.Kinds));
        }

        [Fact]
        public async Task GetById_OtherInstitution_AnswersNotFound()
        {
            _repository.Credential = null;

            Assert.Equal(ErrorCodes.NotFound, (await Service().GetByIdAsync(99)).StatusCode);
        }

        [Fact]
        public async Task GetFile_Stored_AnswersTheClientName()
        {
            _files.Files[Path.Combine(StaffTrackingLimits.CopyFolder, "stored.png")] = [1];

            var result = await Service().GetFileAsync(7);

            Assert.Equal("licence.png", Assert.IsType<FileDownloadResult>(result.ResultData).FileName);
        }

        [Fact]
        public async Task Add_Created_PassesTheKindAndTheCopy()
        {
            var result = await Service().AddAsync(Credential(UploadFiles.File("licence.png", UploadFiles.Png)));

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(7, result.ResultData);
            var record = Assert.Single(_repository.Records);
            Assert.Equal((byte)CredentialKind.Licence, record.CredentialKind);
            Assert.Equal("image/png", record.Copy!.ContentType);
        }

        [Theory]
        [InlineData((int)StaffTrackingOutcome.CredentialTypeInvalid, ErrorCodes.UnprocessableEntity, StaffTrackingMessages.CredentialTypeInvalid)]
        [InlineData((int)StaffTrackingOutcome.DatesInvalid, ErrorCodes.UnprocessableEntity, StaffTrackingMessages.ExpiresBeforeIssued)]
        [InlineData((int)StaffTrackingOutcome.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        public async Task Add_Refusal_AnswersItsMessageAndRemovesTheCopy(int outcome, int code, string message)
        {
            _repository.Outcome = outcome;

            var result = await Service().AddAsync(Credential(UploadFiles.File("licence.pdf", UploadFiles.Pdf)));

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal(_files.Saved, _files.Deleted);
        }

        [Fact]
        public async Task Update_Done_AnswersUpdated()
        {
            var result = await Service().UpdateAsync(new StaffCredentialUpdateDTO { Id = 7, CredentialTypeId = 1 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
        }

        [Fact]
        public async Task Delete_Done_RemovesTheCopy()
        {
            _repository.Written = new StaffTrackingWriteResult { Result = 1, FileName = "stored.png" };

            var result = await Service().DeleteAsync(7);

            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
            Assert.Equal([Path.Combine(StaffTrackingLimits.CopyFolder, "stored.png")], _files.Deleted);
        }

        [Fact]
        public async Task DatabaseFails_AnswersInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetListAsync(new StaffCredentialQueryDTO { StaffId = 12 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task NoToken_AnswersUnAuthorized()
        {
            var result = await Service(new UserContextData()).AddAsync(Credential());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.Records);
        }
    }
}
