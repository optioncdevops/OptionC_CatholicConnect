namespace CatholicConnect.JobPortal.Application.Tests.Services.Resume
{
    /// <summary>
    /// Hand-written fake of IResumeRepository: answers what a test sets and records what it was given.
    /// </summary>
    public sealed class FakeResumeRepository: IResumeRepository
    {
        /// <summary>Gets or sets the résumé answered by the file read (null = not the account's).</summary>
        public ResumeFileResult? File { get; set; }

        /// <summary>Gets or sets the answer of every write.</summary>
        public SeekerResult Answer { get; set; } = new() { Result = (int)SeekerStatus.Done };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the record the insert received.</summary>
        public ResumeRecordDTO? Inserted { get; private set; }

        /// <summary>Gets the ids received, in order.</summary>
        public List<int> Ids { get; } = [];

        /// <summary>Answers one résumé.</summary>
        /// <returns>The list.</returns>
        public Task<List<ResumeResult>> GetResumesAsync()
        {
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(new List<ResumeResult> { new() { Id = 1, Name = "CV", FileType = ResumeLimits.PdfType, IsDefault = true } });
        }

        /// <summary>Records the id and answers the configured résumé.</summary>
        /// <param name="id">The résumé id.</param>
        /// <returns>The résumé, or null.</returns>
        public Task<ResumeFileResult?> GetResumeFileAsync(int id)
        {
            Ids.Add(id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(File);
        }

        /// <summary>Records the insert and answers the configured result.</summary>
        /// <param name="input">The record.</param>
        /// <returns>The configured result.</returns>
        public Task<SeekerResult> InsertResumeAsync(ResumeRecordDTO input)
        {
            Inserted = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Answer);
        }

        /// <summary>Records the rename and answers the configured result.</summary>
        /// <param name="input">The rename.</param>
        /// <returns>The configured result.</returns>
        public Task<SeekerResult> RenameResumeAsync(ResumeRenameDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            Ids.Add(input.Id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Answer);
        }

        /// <summary>Records the id and answers the configured result.</summary>
        /// <param name="id">The résumé id.</param>
        /// <returns>The configured result.</returns>
        public Task<SeekerResult> SetDefaultResumeAsync(int id)
        {
            Ids.Add(id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Answer);
        }

        /// <summary>Records the id and answers the configured result.</summary>
        /// <param name="id">The résumé id.</param>
        /// <returns>The configured result.</returns>
        public Task<SeekerResult> DeleteResumeAsync(int id)
        {
            Ids.Add(id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Answer);
        }
    }

    /// <summary>
    /// Tests for <see cref="ResumeService"/> (PHASE.md D3-7): the size (413) and type by content (415) checks before anything is stored, the new file kept only
    /// when the database records it (removed on a refusal or an error), the download named by the display name, the old file removed after a delete, and every
    /// SeekerStatus mapped to its status and catalog message.
    /// </summary>
    public class ResumeServiceTests
    {
        private readonly FakeResumeRepository _repository = new();

        private readonly FakeFileHandlerService _files = new();

        private readonly RecordingLogger<ResumeService> _logger = new();

        /// <summary>Builds the service for account 7.</summary>
        /// <returns>The service.</returns>
        private ResumeService Service()
        {
            return new ResumeService(_repository, _files, new UserContextData { UserId = 7 }, _logger);
        }

        /// <summary>Builds an uploaded file.</summary>
        /// <param name="name">The file name.</param>
        /// <param name="content">The bytes.</param>
        /// <returns>The upload.</returns>
        private static FormFile Upload(string name, byte[] content)
        {
            return new FormFile(new MemoryStream(content), 0, content.Length, "file", name);
        }

        /// <summary>The first bytes of a PDF.</summary>
        /// <returns>A small PDF-like content.</returns>
        private static byte[] Pdf()
        {
            return [.. "%PDF-1.7 test"u8];
        }

        [Fact]
        public async Task UploadResumeAsync_Pdf_StoresAndRecordsIt()
        {
            _repository.Answer = new SeekerResult { Result = 12 };

            var result = await Service().UploadResumeAsync(new ResumeUploadDTO { File = Upload("My CV.pdf", Pdf()) });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(12, Assert.IsType<ResumeSavedResult>(result.ResultData).Id);
            Assert.Equal("My CV", _repository.Inserted!.Name);
            Assert.Equal(ResumeLimits.PdfType, _repository.Inserted.FileType);
            Assert.EndsWith(".pdf", _repository.Inserted.FileName, StringComparison.Ordinal);
            Assert.NotEqual("My CV.pdf", _repository.Inserted.FileName);
            Assert.Single(_files.Saved);
            Assert.Empty(_files.Deleted);
        }

        [Fact]
        public async Task UploadResumeAsync_TooLarge_Returns413WithoutStoring()
        {
            var result = await Service().UploadResumeAsync(new ResumeUploadDTO { File = Upload("cv.pdf", new byte[ResumeLimits.MaxBytes + 1]) });

            Assert.Equal(ErrorCodes.PayloadTooLarge, result.StatusCode);
            Assert.Equal(JobPortalMessages.ResumeTooLarge, result.StatusMessage);
            Assert.Empty(_files.Saved);
            Assert.Null(_repository.Inserted);
        }

        [Theory]
        [InlineData("cv.txt")]
        [InlineData("cv.docx")]
        [InlineData("cv.exe")]
        public async Task UploadResumeAsync_TypeNotMatchingTheContent_Returns415WithoutStoring(string name)
        {
            var result = await Service().UploadResumeAsync(new ResumeUploadDTO { File = Upload(name, Pdf()) });

            Assert.Equal(ErrorCodes.UnsupportedMediaType, result.StatusCode);
            Assert.Equal(JobPortalMessages.ResumeTypeInvalid, result.StatusMessage);
            Assert.Empty(_files.Saved);
        }

        /// <summary>Builds a zip holding the given entries (each with a little text).</summary>
        /// <param name="entries">The entry names.</param>
        /// <returns>The zip bytes.</returns>
        private static byte[] Zip(params string[] entries)
        {
            using var memory = new MemoryStream();
            using (var zip = new ZipArchive(memory, ZipArchiveMode.Create, leaveOpen: true))
            {
                foreach (string entry in entries)
                {
                    using var writer = new StreamWriter(zip.CreateEntry(entry).Open());
                    writer.Write("<x/>");
                }
            }

            return memory.ToArray();
        }

        /// <summary>Builds an OLE compound file header followed by a directory name (UTF-16): the Word stream of a DOC, or the Excel stream of a workbook.</summary>
        /// <param name="withWordStream">Whether the "WordDocument" stream name is present.</param>
        /// <returns>The bytes.</returns>
        private static byte[] Ole(bool withWordStream)
        {
            byte[] header = [0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1, 0, 0, 0, 0];
            byte[] name = Encoding.Unicode.GetBytes(withWordStream ? "WordDocument" : "Workbook");
            return [.. header, .. name, 0, 0];
        }

        [Fact]
        public async Task UploadResumeAsync_WordPackage_IsADocx()
        {
            _repository.Answer = new SeekerResult { Result = 3 };

            var result = await Service().UploadResumeAsync(new ResumeUploadDTO { File = Upload("cv.DOCX", Zip(ResumeLimits.PackageContentTypesEntry, ResumeLimits.PackageDocumentEntry)), Name = "Teaching" });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ResumeLimits.DocxType, _repository.Inserted!.FileType);
            Assert.Equal("Teaching", _repository.Inserted.Name);
        }

        [Fact]
        public async Task UploadResumeAsync_OtherZipRenamedDocx_Returns415()
        {
            var result = await Service().UploadResumeAsync(new ResumeUploadDTO { File = Upload("cv.docx", Zip(ResumeLimits.PackageContentTypesEntry, "xl/workbook.xml")) });

            Assert.Equal(ErrorCodes.UnsupportedMediaType, result.StatusCode);
            Assert.Empty(_files.Saved);
        }

        [Fact]
        public async Task UploadResumeAsync_DamagedZip_Returns415()
        {
            var result = await Service().UploadResumeAsync(new ResumeUploadDTO { File = Upload("cv.docx", [0x50, 0x4B, 0x03, 0x04, 0, 0, 0, 0]) });

            Assert.Equal(ErrorCodes.UnsupportedMediaType, result.StatusCode);
        }

        [Fact]
        public async Task UploadResumeAsync_WordBinary_IsADoc()
        {
            _repository.Answer = new SeekerResult { Result = 4 };

            var result = await Service().UploadResumeAsync(new ResumeUploadDTO { File = Upload("cv.doc", Ole(withWordStream: true)) });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ResumeLimits.DocType, _repository.Inserted!.FileType);
        }

        [Fact]
        public async Task UploadResumeAsync_OtherOleFileRenamedDoc_Returns415()
        {
            var result = await Service().UploadResumeAsync(new ResumeUploadDTO { File = Upload("cv.doc", Ole(withWordStream: false)) });

            Assert.Equal(ErrorCodes.UnsupportedMediaType, result.StatusCode);
            Assert.Empty(_files.Saved);
        }

        [Theory]
        [InlineData(SeekerStatus.ResumeLimit, ErrorCodes.Conflict, JobPortalMessages.ResumeLimitReached)]
        [InlineData(SeekerStatus.NotSeeker, ErrorCodes.Forbidden, JobPortalMessages.SeekerOnly)]
        [InlineData(SeekerStatus.Invalid, ErrorCodes.UnprocessableEntity, JobPortalMessages.SeekerValueInvalid)]
        public async Task UploadResumeAsync_Refused_RemovesTheNewFile(SeekerStatus status, int expected, string message)
        {
            _repository.Answer = new SeekerResult { Result = (int)status };

            var result = await Service().UploadResumeAsync(new ResumeUploadDTO { File = Upload("cv.pdf", Pdf()) });

            Assert.Equal(expected, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal(_files.Saved, _files.Deleted);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task UploadResumeAsync_RepositoryThrows_RemovesTheNewFile()
        {
            _repository.Throws = true;

            var result = await Service().UploadResumeAsync(new ResumeUploadDTO { File = Upload("cv.pdf", Pdf()) });

            Assert.Equal((ErrorCodes.InternalServerError, ErrorMessages.InternalServerError), (result.StatusCode, result.StatusMessage));
            Assert.Equal(_files.Saved, _files.Deleted);
            Assert.Equal((LogLevel.Error, typeof(InvalidOperationException)), (Assert.Single(_logger.Entries).Level, _logger.Entries[0].Exception?.GetType()));
        }

        [Fact]
        public async Task GetResumesAsync_ReturnsTheList()
        {
            var result = await Service().GetResumesAsync();

            Assert.Equal((ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully), (result.StatusCode, result.StatusMessage));
            Assert.Single(Assert.IsType<List<ResumeResult>>(result.ResultData));
        }

        [Fact]
        public async Task GetResumeFileAsync_Own_ReturnsTheFileNamedByItsDisplayName()
        {
            _repository.File = new ResumeFileResult { Id = 3, Name = "My CV", FileName = "abc.pdf", FileType = ResumeLimits.PdfType };
            _files.Add(JobPortalFilePaths.ResumeFolder, "abc.pdf", Pdf());

            var result = await Service().GetResumeFileAsync(3);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal("My CV.pdf", file.FileName);
            Assert.Equal(ResumeLimits.PdfContentType, file.ContentType);
        }

        [Fact]
        public async Task GetResumeFileAsync_NotTheAccounts_Returns404()
        {
            var result = await Service().GetResumeFileAsync(3);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(JobPortalMessages.ResumeNotFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetResumeFileAsync_StoredFileMissing_Returns404()
        {
            _repository.File = new ResumeFileResult { Id = 3, Name = "My CV", FileName = "gone.pdf", FileType = ResumeLimits.PdfType };

            var result = await Service().GetResumeFileAsync(3);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task RenameAndSetDefault_Done_ReturnTheirMessages()
        {
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, (await Service().RenameResumeAsync(new ResumeRenameDTO { Id = 3, Name = "CV" })).StatusMessage);
            Assert.Equal(JobPortalMessages.ResumeDefaultSet, (await Service().SetDefaultResumeAsync(4)).StatusMessage);
            Assert.Equal([3, 4], _repository.Ids);
        }

        [Fact]
        public async Task WritesOfAnotherAccount_Return404()
        {
            _repository.Answer = new SeekerResult { Result = (int)SeekerStatus.NotFound };

            Assert.Equal(ErrorCodes.NotFound, (await Service().RenameResumeAsync(new ResumeRenameDTO { Id = 3, Name = "CV" })).StatusCode);
            Assert.Equal(ErrorCodes.NotFound, (await Service().SetDefaultResumeAsync(3)).StatusCode);
            Assert.Equal(ErrorCodes.NotFound, (await Service().DeleteResumeAsync(3)).StatusCode);
            Assert.Empty(_files.Deleted);
        }

        [Fact]
        public async Task DeleteResumeAsync_Done_RemovesTheStoredFile()
        {
            _repository.Answer = new SeekerResult { Result = (int)SeekerStatus.Done, OldFileName = "abc.pdf" };

            var result = await Service().DeleteResumeAsync(3);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
            Assert.Equal([Path.Combine(JobPortalFilePaths.ResumeFolder, "abc.pdf")], _files.Deleted);
        }

        [Fact]
        public async Task DeleteResumeAsync_StoredFileCannotBeRemoved_StillAnswersDeleted()
        {
            _repository.Answer = new SeekerResult { Result = (int)SeekerStatus.Done, OldFileName = "abc.pdf" };
            _files.DeleteThrows = true;

            var result = await Service().DeleteResumeAsync(3);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
        }

        [Fact]
        public async Task DeleteResumeAsync_UnexpectedOutcome_AnswersDeleteFailed()
        {
            _repository.Answer = new SeekerResult { Result = (int)SeekerStatus.Invalid };

            var result = await Service().DeleteResumeAsync(3);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteFailed, result.StatusMessage);
        }

        [Fact]
        public async Task Calls_RepositoryThrows_Return500WithTheCatalogMessageAndLogTheError()
        {
            _repository.Throws = true;

            ResultArgs[] results =
            [
                await Service().GetResumesAsync(),
                await Service().GetResumeFileAsync(1),
                await Service().RenameResumeAsync(new ResumeRenameDTO { Id = 1, Name = "CV" }),
                await Service().SetDefaultResumeAsync(1),
                await Service().DeleteResumeAsync(1)
            ];

            Assert.All(results, result => Assert.Equal((ErrorCodes.InternalServerError, ErrorMessages.InternalServerError), (result.StatusCode, result.StatusMessage)));
            Assert.Equal(results.Length, _logger.Entries.Count);
            Assert.All(_logger.Entries, entry => Assert.Equal((LogLevel.Error, typeof(InvalidOperationException)), (entry.Level, entry.Exception?.GetType())));
        }
    }
}
