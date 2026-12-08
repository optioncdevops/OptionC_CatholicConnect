namespace CatholicConnect.Institution.Application.Tests.Services.SafeEnvironment
{
    /// <summary>
    /// Tests for <see cref="SafeEnvironmentService"/> (Safe Environment tab, IN5): every outcome with its status code and message, the copy handling (server name in the
    /// StaffTracking folder, checked content type, removed after a refusal, the replaced copy removed after an update, the copy of a deleted record removed, served only through
    /// the row) and the token guard.
    /// </summary>
    public class SafeEnvironmentServiceTests
    {
        private readonly FakeSafeEnvironmentRepository _repository = new();
        private readonly FakeFileHandlerService _files = new();

        private SafeEnvironmentService Service(UserContextData? user = null)
        {
            return new SafeEnvironmentService(_repository, _files, user ?? TestData.Token(14, 1), NullLogger<SafeEnvironmentService>.Instance);
        }

        [Fact]
        public async Task Get_AnswersTheRecord()
        {
            var result = await Service().GetAsync(12);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Record, result.ResultData);
        }

        [Fact]
        public async Task Get_OtherInstitution_AnswersNotFound()
        {
            _repository.Record = null;

            var result = await Service().GetAsync(99);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
        }

        [Fact]
        public async Task Get_NoToken_AnswersUnAuthorizedWithoutReading()
        {
            _repository.Throws = true;

            var result = await Service(new UserContextData()).GetAsync(12);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
        }

        [Fact]
        public async Task GetFile_Stored_AnswersTheClientName()
        {
            _files.Files[Path.Combine(StaffTrackingLimits.CopyFolder, "stored.pdf")] = [7];

            var result = await Service().GetFileAsync(4);

            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal("clearance.pdf", file.FileName);
            Assert.Equal("application/pdf", file.ContentType);
        }

        [Fact]
        public async Task GetFile_MissingOnDiskOrRow_AnswersNotFound()
        {
            var missingOnDisk = await Service().GetFileAsync(4);
            _repository.File = null;
            var noRow = await Service().GetFileAsync(4);

            Assert.Equal(ErrorCodes.NotFound, missingOnDisk.StatusCode);
            Assert.Equal(ErrorCodes.NotFound, noRow.StatusCode);
        }

        [Fact]
        public async Task Add_WithCopy_SavesUnderAServerNameAndPassesTheCopy()
        {
            var result = await Service().AddAsync(new SafeEnvironmentDTO { StaffId = 12, BackgroundCheckResult = 1, File = UploadFiles.File("Clearance.PDF", UploadFiles.Pdf) });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            string saved = Assert.Single(_files.Saved);
            Assert.StartsWith(StaffTrackingLimits.CopyFolder, saved, StringComparison.Ordinal);
            Assert.EndsWith(".pdf", saved, StringComparison.Ordinal);
            var copy = Assert.Single(_repository.Records).Copy!;
            Assert.Equal("Clearance.PDF", copy.OriginalFileName);
            Assert.Equal("application/pdf", copy.ContentType);
            Assert.Empty(_files.Deleted);
        }

        [Fact]
        public async Task Add_AlreadyRecorded_AnswersConflictAndRemovesTheCopy()
        {
            _repository.Outcome = (int)StaffTrackingOutcome.AlreadyRecorded;

            var result = await Service().AddAsync(new SafeEnvironmentDTO { StaffId = 12, File = UploadFiles.File("scan.png", UploadFiles.Png) });

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(StaffTrackingMessages.AlreadyRecorded, result.StatusMessage);
            Assert.Equal(_files.Saved, _files.Deleted);
        }

        [Fact]
        public async Task Add_DatesInvalidOrNotFound_AnswersTheirMessages()
        {
            _repository.Outcome = (int)StaffTrackingOutcome.DatesInvalid;
            var dates = await Service().AddAsync(new SafeEnvironmentDTO { StaffId = 12 });
            _repository.Outcome = (int)StaffTrackingOutcome.NotFound;
            var missing = await Service().AddAsync(new SafeEnvironmentDTO { StaffId = 99 });

            Assert.Equal(StaffTrackingMessages.RenewalBeforeTraining, dates.StatusMessage);
            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
        }

        [Fact]
        public async Task Add_FileOfAnotherKind_IsRefusedWithoutSaving()
        {
            var result = await Service().AddAsync(new SafeEnvironmentDTO { StaffId = 12, File = UploadFiles.File("fake.pdf", "text"u8.ToArray()) });

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Empty(_files.Saved);
            Assert.Empty(_repository.Records);
        }

        [Fact]
        public async Task Add_DatabaseFails_AnswersInternalServerErrorAndRemovesTheCopy()
        {
            _repository.Throws = true;

            var result = await Service().AddAsync(new SafeEnvironmentDTO { StaffId = 12, File = UploadFiles.File("scan.png", UploadFiles.Png) });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Single(_files.Deleted);
        }

        [Fact]
        public async Task Update_Done_RemovesTheReplacedCopy()
        {
            var result = await Service().UpdateAsync(new SafeEnvironmentUpdateDTO { Id = 4, File = UploadFiles.File("new.png", UploadFiles.Png) });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Equal([Path.Combine(StaffTrackingLimits.CopyFolder, "old.pdf")], _files.Deleted);
        }

        [Fact]
        public async Task Update_RemoveFileWithNewCopy_KeepsTheNewCopy()
        {
            await Service().UpdateAsync(new SafeEnvironmentUpdateDTO { Id = 4, RemoveFile = true, File = UploadFiles.File("new.png", UploadFiles.Png) });

            Assert.False(Assert.Single(_repository.Records).RemoveFile);
        }

        [Fact]
        public async Task Update_NotFound_RemovesTheNewCopy()
        {
            _repository.Written = new StaffTrackingWriteResult { Result = 0, FileName = null };

            var result = await Service().UpdateAsync(new SafeEnvironmentUpdateDTO { Id = 99, File = UploadFiles.File("new.png", UploadFiles.Png) });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(_files.Saved, _files.Deleted);
        }

        [Fact]
        public async Task Delete_Done_RemovesTheCopy()
        {
            var result = await Service().DeleteAsync(4);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
            Assert.Single(_files.Deleted);
        }

        [Fact]
        public async Task Delete_NotFound_KeepsEveryFile()
        {
            _repository.Written = new StaffTrackingWriteResult { Result = 0 };

            var result = await Service().DeleteAsync(99);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Empty(_files.Deleted);
        }
    }
}
