namespace CatholicConnect.Parish.Application.Tests.Services.Prayer
{
    /// <summary>
    /// Tests for <see cref="CatholicResourceService"/>: every method answers UnAuthorized without a user and InternalServerError (logged) when the repository throws; the list passes through; the save maps
    /// add and change; the delete answers 200 or 404 and a missing identifier never reaches the repository; the file upload checks the signature, stores under a server-chosen
    /// name and cleans up stale files; the file removal deletes the file the row named.
    /// </summary>
    public class CatholicResourceServiceTests
    {
        private readonly FakeStaffContentRepository _repository = new();
        private readonly FakeFileHandlerService _files = new();
        private readonly RecordingLogger<CatholicResourceService> _logger = new();

        /// <summary>Every method of the service.</summary>
        public static TheoryData<string> Methods { get; } = ["Get", "Save", "Delete", "Upload", "DeleteFile"];

        /// <summary>Creates the service over the fake.</summary>
        /// <param name="user">The user, or null for the signed-in test user.</param>
        /// <returns>The service.</returns>
        private CatholicResourceService Service(UserContextData? user = null)
        {
            return new CatholicResourceService(_repository, _files, user ?? TestUsers.SignedIn(), _logger);
        }

        /// <summary>Calls one method of the service by name.</summary>
        /// <param name="service">The service.</param>
        /// <param name="method">The method name of <see cref="Methods"/>.</param>
        /// <returns>The answer.</returns>
        private static Task<ResultArgs> Call(CatholicResourceService service, string method)
        {
            return method switch
            {
                "Get" => service.GetCatholicResourcesAsync(new CatholicResourceQueryDTO()),
                "Save" => service.SaveCatholicResourceAsync(new CatholicResourceDTO { Id = 1 }),
                "Upload" => service.UploadCatholicResourceFileAsync(new CatholicResourceFileDTO { Id = 1, File = Upload(Pdf, "bulletin.pdf") }),
                "DeleteFile" => service.DeleteCatholicResourceFileAsync(1),
                _ => service.DeleteCatholicResourceAsync(1)
            };
        }

        /// <summary>Gets the first bytes of a PDF file.</summary>
        private static byte[] Pdf => [0x25, 0x50, 0x44, 0x46, 0x2D, 0x31, 0x2E, 0x37, 0x0A];

        /// <summary>Gets the first bytes of a PNG file.</summary>
        private static byte[] Png => [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00];

        /// <summary>Gets the first bytes of a JPEG file.</summary>
        private static byte[] Jpeg => [0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10];

        /// <summary>The file signatures accepted, with the extension the stored name gets.</summary>
        public static TheoryData<string, string> Signatures { get; } = new() { { "pdf", ".pdf" }, { "png", ".png" }, { "jpeg", ".jpg" } };

        /// <summary>Builds an uploaded file.</summary>
        /// <param name="content">The bytes.</param>
        /// <param name="name">The client's file name.</param>
        /// <returns>The file.</returns>
        private static FormFile Upload(byte[] content, string name)
        {
            return new FormFile(new MemoryStream(content), 0, content.Length, "File", name);
        }

        /// <summary>The relative path of a stored resource file as the fake keeps it.</summary>
        /// <param name="name">The stored name.</param>
        /// <returns>The path.</returns>
        private static string Stored(string name)
        {
            return $"{ParishFilePaths.ResourceFolder}/{name}";
        }

        /// <summary>A valid file is stored under a server-chosen name with the extension of its signature, then recorded with the client's name; 200 with the updated message.</summary>
        /// <param name="kind">The signature.</param>
        /// <param name="extension">The extension expected on the stored name.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Signatures))]
        public async Task Upload_ValidFile_StoresThenRecords(string kind, string extension)
        {
            byte[] content = kind switch { "pdf" => Pdf, "png" => Png, _ => Jpeg };

            var result = await Service().UploadCatholicResourceFileAsync(new CatholicResourceFileDTO { Id = 7, File = Upload(content, "client-chose.exe") });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            var recorded = Assert.IsType<CatholicResourceFileSaveDTO>(_repository.LastFile);
            Assert.Equal(7, recorded.Id);
            Assert.Equal("client-chose.exe", recorded.OriginalFileName);
            Assert.EndsWith(extension, recorded.StoredFileName, StringComparison.Ordinal);
            Assert.DoesNotContain("client", recorded.StoredFileName, StringComparison.Ordinal);
            Assert.True(_files.Files.ContainsKey(Stored(recorded.StoredFileName)));
            Assert.Empty(_files.Deleted);
        }

        /// <summary>A replaced file is deleted after the row change; the new file stays.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Upload_ReplacingAFile_DeletesThePreviousFile()
        {
            _files.Files[Stored("old.pdf")] = Pdf;
            _repository.PreviousStoredFileName = "old.pdf";

            var result = await Service().UploadCatholicResourceFileAsync(new CatholicResourceFileDTO { Id = 7, File = Upload(Pdf, "new.pdf") });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal([Stored("old.pdf")], _files.Deleted);
            Assert.True(_files.Files.ContainsKey(Stored(_repository.LastFile!.StoredFileName)));
        }

        /// <summary>A file whose bytes are no PDF, PNG or JPEG answers 422 and nothing is stored or recorded.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Upload_WrongSignature_Answers422WithoutStoring()
        {
            var result = await Service().UploadCatholicResourceFileAsync(new CatholicResourceFileDTO { Id = 7, File = Upload([0x4D, 0x5A, 0x90, 0x00, 0x03], "renamed.pdf") });

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(ParishMessages.CatholicResourceFileInvalid, result.StatusMessage);
            Assert.Empty(_files.Files);
            Assert.Empty(_repository.Calls);
        }

        /// <summary>An upload without a file answers 400 and touches no data.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Upload_NoFile_Answers400()
        {
            var result = await Service().UploadCatholicResourceFileAsync(new CatholicResourceFileDTO { Id = 7 });

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(ParishMessages.CatholicResourceFileRequired, result.StatusMessage);
            Assert.Empty(_repository.Calls);
        }

        /// <summary>A resource that is not the parish's answers 404 and the new file is removed again.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Upload_MissingResource_Answers404AndRemovesTheNewFile()
        {
            _repository.Outcome = 0;

            var result = await Service().UploadCatholicResourceFileAsync(new CatholicResourceFileDTO { Id = 99, File = Upload(Png, "a.png") });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ParishMessages.CatholicResourceNotFound, result.StatusMessage);
            Assert.Equal([Stored(_repository.LastFile!.StoredFileName)], _files.Deleted);
            Assert.Empty(_files.Files);
        }

        /// <summary>A failing row change answers 500, logs once and removes the new file.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Upload_RepositoryThrows_RemovesTheNewFileAndLogs()
        {
            _repository.Throws = true;

            var result = await Service().UploadCatholicResourceFileAsync(new CatholicResourceFileDTO { Id = 7, File = Upload(Pdf, "a.pdf") });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(LogLevel.Error, Assert.Single(_logger.Entries).Level);
            Assert.Single(_files.Deleted);
            Assert.Empty(_files.Files);
        }

        /// <summary>A stale file that cannot be deleted still answers the outcome and logs a warning.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Upload_CleanupFails_StillAnswersSuccessAndWarns()
        {
            _repository.PreviousStoredFileName = "old.pdf";
            _files.DeleteThrows = true;

            var result = await Service().UploadCatholicResourceFileAsync(new CatholicResourceFileDTO { Id = 7, File = Upload(Pdf, "a.pdf") });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Equal(LogLevel.Warning, Assert.Single(_logger.Entries).Level);
        }

        /// <summary>A null upload is refused before any work.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Upload_Null_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().UploadCatholicResourceFileAsync(null!));
        }

        /// <summary>A removed file answers 200 with the deleted message and deletes the file the row named.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task DeleteFile_Done_DeletesTheNamedFile()
        {
            _files.Files[Stored("old.pdf")] = Pdf;
            _repository.PreviousStoredFileName = "old.pdf";

            var result = await Service().DeleteCatholicResourceFileAsync(7);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
            Assert.Equal([nameof(FakeStaffContentRepository.ClearCatholicResourceFileAsync)], _repository.Calls);
            Assert.Equal([Stored("old.pdf")], _files.Deleted);
            Assert.Empty(_files.Files);
        }

        /// <summary>A resource without a file answers 200 and deletes nothing.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task DeleteFile_NoFile_Answers200WithoutDeleting()
        {
            var result = await Service().DeleteCatholicResourceFileAsync(7);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Empty(_files.Deleted);
        }

        /// <summary>A resource that is not the parish's answers 404 and deletes nothing; an identifier below 1 never reaches the repository.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task DeleteFile_MissingResource_Answers404()
        {
            _repository.Outcome = 0;
            _repository.PreviousStoredFileName = "old.pdf";
            var gone = await Service().DeleteCatholicResourceFileAsync(7);
            _repository.Calls.Clear();
            var none = await Service().DeleteCatholicResourceFileAsync(0);

            Assert.Equal(ErrorCodes.NotFound, gone.StatusCode);
            Assert.Equal(ParishMessages.CatholicResourceNotFound, gone.StatusMessage);
            Assert.Equal(ErrorCodes.NotFound, none.StatusCode);
            Assert.Empty(_repository.Calls);
            Assert.Empty(_files.Deleted);
        }

        /// <summary>A file that cannot be deleted still answers 200 and logs a warning.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task DeleteFile_CleanupFails_StillAnswers200AndWarns()
        {
            _repository.PreviousStoredFileName = "old.pdf";
            _files.DeleteThrows = true;

            var result = await Service().DeleteCatholicResourceFileAsync(7);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(LogLevel.Warning, Assert.Single(_logger.Entries).Level);
        }

        /// <summary>Every method answers UnAuthorized without a user and touches no data.</summary>
        /// <param name="method">The method.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Methods))]
        public async Task EveryMethod_WithoutAUser_AnswersUnAuthorized(string method)
        {
            var result = await Call(Service(TestUsers.Anonymous()), method);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Empty(_repository.Calls);
        }

        /// <summary>Every method answers InternalServerError and logs when the repository throws.</summary>
        /// <param name="method">The method.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Methods))]
        public async Task EveryMethod_WhenTheRepositoryThrows_AnswersInternalServerErrorAndLogs(string method)
        {
            _repository.Throws = true;

            var result = await Call(Service(), method);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Single(_logger.Entries);
        }

        /// <summary>The list returns the repository page with the standard message.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Get_ReturnsThePage()
        {
            var result = await Service().GetCatholicResourcesAsync(new CatholicResourceQueryDTO());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Equal(1, Assert.IsType<PagedResult<CatholicResourceListResult>>(result.ResultData).TotalCount);
        }

        /// <summary>An add answers 201 with the new value and the saved message.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Save_AnAdd_Answers201()
        {
            _repository.Outcome = 12;

            var result = await Service().SaveCatholicResourceAsync(new CatholicResourceDTO { Id = 0 });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(12, result.ResultData);
        }

        /// <summary>A change answers 200 with the updated message, or 404 when the row is gone.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Save_AChange_Answers200Or404()
        {
            var changed = await Service().SaveCatholicResourceAsync(new CatholicResourceDTO { Id = 3 });
            _repository.Outcome = 0;
            var gone = await Service().SaveCatholicResourceAsync(new CatholicResourceDTO { Id = 3 });

            Assert.Equal(ErrorCodes.Success, changed.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, changed.StatusMessage);
            Assert.Equal(ErrorCodes.NotFound, gone.StatusCode);
            Assert.Equal(ParishMessages.CatholicResourceNotFound, gone.StatusMessage);
        }

        /// <summary>A delete answers 200, or 404 when the row is gone; an identifier below 1 never reaches the repository.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Delete_Answers200Or404_AndRefusesAMissingIdWithoutTheRepository()
        {
            var deleted = await Service().DeleteCatholicResourceAsync(4);
            _repository.Outcome = 0;
            var gone = await Service().DeleteCatholicResourceAsync(4);
            _repository.Calls.Clear();
            var none = await Service().DeleteCatholicResourceAsync(0);

            Assert.Equal(ErrorCodes.Success, deleted.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, deleted.StatusMessage);
            Assert.Equal(ErrorCodes.NotFound, gone.StatusCode);
            Assert.Equal(ParishMessages.CatholicResourceNotFound, gone.StatusMessage);
            Assert.Equal(ErrorCodes.NotFound, none.StatusCode);
            Assert.Empty(_repository.Calls);
        }
    }
}
