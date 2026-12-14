namespace CatholicConnect.Parish.Application.Tests.Services.DocumentLibrary
{
    /// <summary>
    /// Tests for <see cref="DocumentLibraryService"/> and <see cref="DocumentLibraryRepository"/>: no user gives 401 without a repository call; the reads answer
    /// 200 or 404; every change is refused with 403 and the catalog message for any role but the Parish Admin (1) and the Pastor (6) (decision D1); the outcomes
    /// map to their status and exact message; a file is checked by its content signature against its extension and the access mode before it is stored under a
    /// server-chosen name, a refused or failed save deletes the new file; a failure gives 500 and is logged; the repository sends the token's parish and user
    /// with the ActionId of each call.
    /// </summary>
    public class DocumentLibraryServiceTests
    {
        /// <summary>The first bytes of a PDF file.</summary>
        private static readonly byte[] _pdf = [0x25, 0x50, 0x44, 0x46, 0x2D, 0x31, 0x2E, 0x37, 1, 2];

        /// <summary>The first bytes of a JPEG image.</summary>
        private static readonly byte[] _jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46, 1, 2];

        /// <summary>The first bytes of a zip package (DOCX, XLSX).</summary>
        private static readonly byte[] _zip = [0x50, 0x4B, 0x03, 0x04, 0x14, 0x00, 0x06, 0x00, 1, 2];

        /// <summary>The first bytes of an OLE compound file (DOC, XLS).</summary>
        private static readonly byte[] _ole = [0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1, 1, 2];

        /// <summary>Bytes that are no accepted file.</summary>
        private static readonly byte[] _text = [.. Encoding.ASCII.GetBytes("<script>alert(1)</script>")];

        /// <summary>The fake repository.</summary>
        private readonly FakeDocumentLibraryRepository _repository = new();

        /// <summary>The fake file store.</summary>
        private readonly FakeFileHandlerService _files = new();

        /// <summary>The recording logger.</summary>
        private readonly MessageLogger<DocumentLibraryService> _logger = new();

        /// <summary>Gets roles that may not change the library.</summary>
        public static TheoryData<int> OtherRoles { get; } = [2, 7, 10, 11, 12];

        /// <summary>Gets every refusal of the procedures with its status and message (the title message for a document).</summary>
        public static TheoryData<DocumentSaveStatus, int, string> Refusals { get; } = new()
        {
            { DocumentSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound },
            { DocumentSaveStatus.Exists, ErrorCodes.Conflict, ParishMessages.DocumentTitleExists },
            { DocumentSaveStatus.InUse, ErrorCodes.Conflict, ParishMessages.DocumentCategoryInUse },
            { DocumentSaveStatus.FeaturedLimit, ErrorCodes.Conflict, ParishMessages.DocumentFeaturedLimit },
            { DocumentSaveStatus.CategoryInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.DocumentCategoryInvalid },
            { DocumentSaveStatus.LanguageInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.DocumentLanguageInvalid },
            { DocumentSaveStatus.FilesDoNotFitMode, ErrorCodes.UnprocessableEntity, ParishMessages.DocumentFilesDoNotFitMode },
            { DocumentSaveStatus.LastFile, ErrorCodes.UnprocessableEntity, ParishMessages.DocumentLastFile },
            { DocumentSaveStatus.LinkPageInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.DocumentLinkPageInvalid }
        };

        /// <summary>Creates the service over the fakes.</summary>
        /// <param name="user">The signed-in user, or null for the Parish Admin of parish 12.</param>
        /// <returns>The service.</returns>
        private DocumentLibraryService Service(UserContextData? user = null)
        {
            return new DocumentLibraryService(_repository, _files, new FakePdfFormFiller(), user ?? TestUsers.SignedIn(), _logger);
        }

        /// <summary>A signed-in user of parish 12 with the given role.</summary>
        /// <param name="roleId">The role.</param>
        /// <returns>The user.</returns>
        private static UserContextData WithRole(int roleId)
        {
            return new UserContextData { UserId = 7, ParishId = 12, RoleId = roleId };
        }

        /// <summary>An uploaded file.</summary>
        /// <param name="content">The bytes.</param>
        /// <param name="name">The file name.</param>
        /// <returns>The file.</returns>
        private static FormFile Upload(byte[] content, string name)
        {
            return new FormFile(new MemoryStream(content), 0, content.Length, "file", name);
        }

        /// <summary>An add form of a document with a file.</summary>
        /// <param name="mode">The access mode.</param>
        /// <param name="content">The file bytes.</param>
        /// <param name="name">The file name.</param>
        /// <returns>The form.</returns>
        private static DocumentDTO Form(byte mode, byte[] content, string name)
        {
            return new DocumentDTO { CategoryId = 2, Title = "Baptism Form", AccessMode = mode, LanguageId = 1, File = Upload(content, name) };
        }

        /// <summary>The templates logged at a level.</summary>
        /// <param name="level">The level.</param>
        /// <returns>The templates.</returns>
        private string[] Logged(LogLevel level)
        {
            return [.. _logger.Entries.Where(entry => entry.Level == level).Select(entry => entry.Template ?? string.Empty)];
        }

        /// <summary>Asserts the token scope of a repository call.</summary>
        /// <param name="call">The call.</param>
        /// <param name="procedure">The procedure name.</param>
        /// <param name="action">The ActionId.</param>
        private static void AssertScope((string Method, string Sql, DynamicParameters Parameters, CommandType CommandType) call, string procedure, DefaultNumber action)
        {
            Assert.Equal(procedure, call.Sql);
            Assert.Equal(CommandType.StoredProcedure, call.CommandType);
            Assert.Equal((int)action, call.Parameters.Get<int>(Params.Common.ActionId));
            Assert.Equal(33, call.Parameters.Get<int>(Params.Common.ParishId));
            Assert.Equal(44, call.Parameters.Get<int>(Params.Authentication.UserId));
        }

        /// <summary>No user gives 401 on every method without a repository call.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task NoUser_Every_Returns401()
        {
            var service = Service(TestUsers.Anonymous());

            ResultArgs[] results =
            [
                await service.GetCategoriesAsync(new DocumentCategoryQueryDTO()), await service.GetCategoryAsync(2), await service.GetOptionsAsync(),
                await service.GetDocumentsAsync(new DocumentQueryDTO()), await service.GetDocumentAsync(4), await service.GetDocumentFileAsync(4, 9),
                await service.AddCategoryAsync(new DocumentCategoryDTO()), await service.AddDocumentAsync(new DocumentDTO()),
                await service.UpdateCategoryAsync(new DocumentCategoryUpdateDTO()), await service.UpdateDocumentAsync(new DocumentUpdateDTO()),
                await service.SetDocumentStatusAsync(new DocumentStatusDTO()), await service.DeleteCategoryAsync(2), await service.DeleteDocumentAsync(4),
                await service.RemoveDocumentFileAsync(4, 9)
            ];

            Assert.All(results, result => Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage));
            Assert.Empty(_repository.Calls);
        }

        /// <summary>Any role but the Parish Admin and the Pastor is refused every change with 403 and no repository call or stored file; it may read.</summary>
        /// <param name="roleId">The role.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(OtherRoles))]
        public async Task OtherRole_Changes_Return403(int roleId)
        {
            var service = Service(WithRole(roleId));

            ResultArgs[] results =
            [
                await service.AddCategoryAsync(new DocumentCategoryDTO { Name = "Forms" }), await service.AddDocumentAsync(Form(DocumentLimits.AccessModeViewOnly, _pdf, "a.pdf")),
                await service.UpdateCategoryAsync(new DocumentCategoryUpdateDTO { Id = 2 }), await service.UpdateDocumentAsync(new DocumentUpdateDTO { Id = 4 }),
                await service.SetDocumentStatusAsync(new DocumentStatusDTO { Id = 4, Status = 2 }), await service.DeleteCategoryAsync(2), await service.DeleteDocumentAsync(4),
                await service.RemoveDocumentFileAsync(4, 9)
            ];

            Assert.All(results, result => Assert.Equal(ErrorCodes.Forbidden, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ParishMessages.DocumentLibraryRoleForbidden, result.StatusMessage));
            Assert.Empty(_repository.Calls);
            Assert.Empty(_files.Files);
            Assert.Equal(ErrorCodes.Success, (await service.GetDocumentsAsync(new DocumentQueryDTO())).StatusCode);
        }

        /// <summary>The Pastor may change the library.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Pastor_AddCategory_Returns201()
        {
            _repository.Outcome = new DocumentOutcomeResult { Result = 15 };

            var result = await Service(WithRole(ParishRoleIds.Pastor)).AddCategoryAsync(new DocumentCategoryDTO { Name = "Forms" });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(15, result.ResultData);
        }

        /// <summary>The reads answer their data with 200.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Reads_Return200WithTheData()
        {
            var service = Service();

            var categories = await service.GetCategoriesAsync(new DocumentCategoryQueryDTO());
            var category = await service.GetCategoryAsync(2);
            var options = await service.GetOptionsAsync();
            var documents = await service.GetDocumentsAsync(new DocumentQueryDTO());
            var document = await service.GetDocumentAsync(4);

            Assert.Same(_repository.CategoryPage, categories.ResultData);
            Assert.Same(_repository.Category, category.ResultData);
            Assert.Same(_repository.Options, options.ResultData);
            Assert.Same(_repository.DocumentPage, documents.ResultData);
            Assert.Same(_repository.Document, document.ResultData);
            Assert.All([categories, category, options, documents, document], result => Assert.Equal(ErrorCodes.Success, result.StatusCode));
            Assert.All([categories, category, options, documents, document], result => Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage));
        }

        /// <summary>A missing category or document, or a non-positive id, gives 404.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Reads_Missing_Return404()
        {
            _repository.Category = null;
            _repository.Document = null;
            var service = Service();

            ResultArgs[] results = [await service.GetCategoryAsync(2), await service.GetDocumentAsync(4), await service.GetCategoryAsync(0), await service.GetDocumentAsync(-1)];

            Assert.All(results, result => Assert.Equal(ErrorCodes.NotFound, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage));
            Assert.Equal(2, _repository.Calls.Count);
        }

        /// <summary>The library file read answers the stored file inline (no file name).</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetDocumentFile_Stored_ReturnsItInline()
        {
            _files.Files[$"{Path.Combine(ParishFilePaths.DocumentFolder, "12")}/stored.pdf"] = _pdf;

            var result = await Service().GetDocumentFileAsync(4, 9);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal(_pdf, file.Content);
            Assert.Equal(DocumentLimits.PdfContentType, file.ContentType);
            Assert.Equal(string.Empty, file.FileName);
        }

        /// <summary>A file row without its file on disk gives 404 and a warning; no row gives 404.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetDocumentFile_Missing_Returns404()
        {
            var missing = await Service().GetDocumentFileAsync(4, 9);
            _repository.File = null;
            var none = await Service().GetDocumentFileAsync(4, 9);

            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
            Assert.Equal(ErrorCodes.NotFound, none.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, none.StatusMessage);
            Assert.Equal([ParishLogMessages.DocumentFileMissing], Logged(LogLevel.Warning));
        }

        /// <summary>A View Only PDF is stored under a GUID name in the parish folder and sent with its columns.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task AddDocument_Pdf_StoresAndReturns201()
        {
            _repository.Outcome = new DocumentOutcomeResult { Result = 21 };

            var result = await Service().AddDocumentAsync(Form(DocumentLimits.AccessModeViewOnly, _pdf, "Baptism Form.pdf"));

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(21, result.ResultData);
            var file = _repository.ReceivedFile!;
            Assert.Equal("Baptism Form.pdf", file.OriginalFileName);
            Assert.Equal(DocumentLimits.PdfExtension, file.FileExtension);
            Assert.Equal(DocumentLimits.PdfContentType, file.ContentType);
            Assert.Equal(1, file.LanguageId);
            Assert.Equal(_pdf.Length, file.SizeBytes);
            Assert.Matches("^[0-9a-f]{32}\\.pdf$", file.StoredFileName);
            Assert.Equal(_pdf, _files.Files[$"{Path.Combine(ParishFilePaths.DocumentFolder, "12")}/{file.StoredFileName}"]);
            Assert.Empty(_files.Deleted);
        }

        /// <summary>A JPEG sent as .jpeg is stored as .jpg; Word and Excel files of a View And Download document get their media types.</summary>
        /// <param name="name">The file name.</param>
        /// <param name="kind">The content kind.</param>
        /// <param name="extension">The stored extension.</param>
        /// <param name="contentType">The stored media type.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData("photo.JPEG", "jpeg", ".jpg", "image/jpeg")]
        [InlineData("form.docx", "zip", ".docx", "application/vnd.openxmlformats-officedocument.wordprocessingml.document")]
        [InlineData("sheet.xlsx", "zip", ".xlsx", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet")]
        [InlineData("form.doc", "ole", ".doc", "application/msword")]
        [InlineData("sheet.xls", "ole", ".xls", "application/vnd.ms-excel")]
        public async Task AddDocument_ViewAndDownload_StoresTheServerType(string name, string kind, string extension, string contentType)
        {
            byte[] content = kind switch { "jpeg" => _jpeg, "zip" => _zip, _ => _ole };

            var result = await Service().AddDocumentAsync(Form(DocumentLimits.AccessModeViewAndDownload, content, name));

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(extension, _repository.ReceivedFile!.FileExtension);
            Assert.Equal(contentType, _repository.ReceivedFile.ContentType);
            Assert.EndsWith(extension, _repository.ReceivedFile.StoredFileName, StringComparison.Ordinal);
        }

        /// <summary>A file whose bytes are refused gives 422 with its message, nothing stored and no repository call.</summary>
        /// <param name="mode">The access mode.</param>
        /// <param name="kind">The content kind.</param>
        /// <param name="name">The file name.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(DocumentLimits.AccessModeViewAndDownload, "text", "form.pdf", ParishMessages.DocumentFileInvalid)]
        [InlineData(DocumentLimits.AccessModeViewAndDownload, "pdf", "form.png", ParishMessages.DocumentFileTypeMismatch)]
        [InlineData(DocumentLimits.AccessModeViewAndDownload, "zip", "form.doc", ParishMessages.DocumentFileTypeMismatch)]
        [InlineData(DocumentLimits.AccessModeViewAndDownload, "pdf", "form.exe", ParishMessages.DocumentFileTypeNotAllowed)]
        [InlineData(DocumentLimits.AccessModeViewOnly, "zip", "form.docx", ParishMessages.DocumentViewOnlyFileTypeNotAllowed)]
        [InlineData(DocumentLimits.AccessModeLink, "pdf", "form.pdf", ParishMessages.DocumentFileNotAllowedForLink)]
        public async Task AddDocument_RefusedFile_Returns422(byte mode, string kind, string name, string message)
        {
            byte[] content = kind switch { "text" => _text, "pdf" => _pdf, _ => _zip };

            var result = await Service().AddDocumentAsync(Form(mode, content, name));

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Empty(_files.Files);
            Assert.Empty(_repository.Calls);
        }

        /// <summary>A Link document is sent without a file.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task AddDocument_Link_SendsNoFile()
        {
            _repository.Outcome = new DocumentOutcomeResult { Result = 22 };

            var result = await Service().AddDocumentAsync(new DocumentDTO { CategoryId = 2, Title = "Events", AccessMode = DocumentLimits.AccessModeLink, LinkUrl = "/events" });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Null(_repository.ReceivedFile);
            Assert.Empty(_files.Files);
        }

        /// <summary>A refusal of the procedure maps to its status and message and deletes the new file.</summary>
        /// <param name="status">The refusal.</param>
        /// <param name="code">The expected status.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Refusals))]
        public async Task AddDocument_Refused_MapsAndDeletesTheFile(DocumentSaveStatus status, int code, string message)
        {
            _repository.Outcome = new DocumentOutcomeResult { Result = (int)status };

            var result = await Service().AddDocumentAsync(Form(DocumentLimits.AccessModeViewOnly, _pdf, "a.pdf"));

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Equal($"{Path.Combine(ParishFilePaths.DocumentFolder, "12")}/{_repository.ReceivedFile!.StoredFileName}".Replace('\\', '/'), Assert.Single(_files.Deleted));
        }

        /// <summary>A failure gives 500, is logged and deletes the new file; a failed cleanup is a warning.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task AddDocument_Throws_Returns500AndCleansUp()
        {
            _repository.Throws = true;

            var result = await Service().AddDocumentAsync(Form(DocumentLimits.AccessModeViewOnly, _pdf, "a.pdf"));
            _files.DeleteThrows = true;
            var second = await Service().AddDocumentAsync(Form(DocumentLimits.AccessModeViewOnly, _pdf, "a.pdf"));

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Equal(ErrorCodes.InternalServerError, second.StatusCode);
            Assert.Single(_files.Deleted);
            Assert.Equal([ParishLogMessages.SaveDocumentFailed, ParishLogMessages.SaveDocumentFailed], Logged(LogLevel.Error));
            Assert.Equal([ParishLogMessages.DocumentFileCleanupFailed], Logged(LogLevel.Warning));
        }

        /// <summary>An update answers 200; a refused update deletes the new file; no file sends none.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task UpdateDocument_Outcomes()
        {
            var service = Service();
            var update = new DocumentUpdateDTO { Id = 4, CategoryId = 2, Title = "Baptism Form", AccessMode = DocumentLimits.AccessModeViewAndDownload, LanguageId = 3, File = Upload(_pdf, "forma.pdf") };

            var done = await service.UpdateDocumentAsync(update);
            Assert.Equal(ErrorCodes.Success, done.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, done.StatusMessage);
            Assert.Equal(3, _repository.ReceivedFile!.LanguageId);
            Assert.Empty(_files.Deleted);

            _repository.Outcome = new DocumentOutcomeResult { Result = (int)DocumentSaveStatus.FilesDoNotFitMode };
            update.File = Upload(_pdf, "forma.pdf");
            var refused = await service.UpdateDocumentAsync(update);
            Assert.Equal(ErrorCodes.UnprocessableEntity, refused.StatusCode);
            Assert.Equal(ParishMessages.DocumentFilesDoNotFitMode, refused.StatusMessage);
            Assert.Single(_files.Deleted);

            _repository.Outcome = new DocumentOutcomeResult { Result = (int)DocumentSaveStatus.Done };
            update.File = null;
            await service.UpdateDocumentAsync(update);
            Assert.Null(_repository.ReceivedFile);
        }

        /// <summary>The category changes answer their standard messages and map their refusals.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Categories_Outcomes()
        {
            var service = Service();

            var updated = await service.UpdateCategoryAsync(new DocumentCategoryUpdateDTO { Id = 2, Name = "Forms" });
            var deleted = await service.DeleteCategoryAsync(2);
            _repository.Outcome = new DocumentOutcomeResult { Result = (int)DocumentSaveStatus.Exists };
            var exists = await service.AddCategoryAsync(new DocumentCategoryDTO { Name = "Forms" });
            _repository.Outcome = new DocumentOutcomeResult { Result = (int)DocumentSaveStatus.InUse };
            var inUse = await service.DeleteCategoryAsync(2);
            var invalid = await service.DeleteCategoryAsync(0);

            Assert.Equal((ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully), (updated.StatusCode, updated.StatusMessage));
            Assert.Equal((ErrorCodes.Success, ErrorMessages.DeleteSuccess), (deleted.StatusCode, deleted.StatusMessage));
            Assert.Equal((ErrorCodes.Conflict, ParishMessages.DocumentCategoryNameExists), (exists.StatusCode, exists.StatusMessage));
            Assert.Equal((ErrorCodes.Conflict, ParishMessages.DocumentCategoryInUse), (inUse.StatusCode, inUse.StatusMessage));
            Assert.Equal((ErrorCodes.NotFound, ErrorMessages.NoRecordFound), (invalid.StatusCode, invalid.StatusMessage));
        }

        /// <summary>The status, delete and file removal answer their standard messages and map their refusals.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Documents_StatusDeleteRemove_Outcomes()
        {
            var service = Service();

            var status = await service.SetDocumentStatusAsync(new DocumentStatusDTO { Id = 4, Status = 2 });
            var deleted = await service.DeleteDocumentAsync(4);
            var removed = await service.RemoveDocumentFileAsync(4, 9);
            _repository.Outcome = new DocumentOutcomeResult { Result = (int)DocumentSaveStatus.FeaturedLimit };
            var featured = await service.SetDocumentStatusAsync(new DocumentStatusDTO { Id = 4, Status = 2 });
            _repository.Outcome = new DocumentOutcomeResult { Result = (int)DocumentSaveStatus.LastFile };
            var last = await service.RemoveDocumentFileAsync(4, 9);

            Assert.Equal((ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully), (status.StatusCode, status.StatusMessage));
            Assert.Equal((ErrorCodes.Success, ErrorMessages.DeleteSuccess), (deleted.StatusCode, deleted.StatusMessage));
            Assert.Equal((ErrorCodes.Success, ErrorMessages.DeleteSuccess), (removed.StatusCode, removed.StatusMessage));
            Assert.Equal((ErrorCodes.Conflict, ParishMessages.DocumentFeaturedLimit), (featured.StatusCode, featured.StatusMessage));
            Assert.Equal((ErrorCodes.UnprocessableEntity, ParishMessages.DocumentLastFile), (last.StatusCode, last.StatusMessage));
        }

        /// <summary>A failure of a read gives 500 and is logged.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Reads_Throw_Return500()
        {
            _repository.Throws = true;

            var result = await Service().GetDocumentsAsync(new DocumentQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Equal([ParishLogMessages.GetLibraryDocumentsFailed], Logged(LogLevel.Error));
        }

        /// <summary>The repository sends the token's parish and user with the ActionId of each call to its procedure.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Repository_SendsTheTokenScopeAndTheActionIds()
        {
            var handler = new RecordingDapperHandler();
            var repository = new DocumentLibraryRepository(handler, new UserContextData { UserId = 44, ParishId = 33, RoleId = 1 });

            await repository.AddCategoryAsync(new DocumentCategoryDTO { Name = "Forms" });
            await repository.UpdateCategoryAsync(new DocumentCategoryUpdateDTO { Id = 2, Name = "Forms" });
            await repository.DeleteCategoryAsync(2);
            await repository.GetCategoryByIdAsync(2);
            await repository.GetCategoryListAsync(new DocumentCategoryQueryDTO { IsActive = true });
            await repository.AddDocumentAsync(new DocumentDTO { Title = "A", Status = 2 }, new DocumentFileSaveDTO { LanguageId = 3, StoredFileName = "s.pdf", FileExtension = ".pdf" }, ParishNotificationContents.DocumentPublishedTitle);
            await repository.UpdateDocumentAsync(new DocumentUpdateDTO { Id = 4, Title = "A" }, null);
            await repository.DeleteDocumentAsync(4);
            await repository.GetDocumentByIdAsync(4);
            await repository.GetDocumentListAsync(new DocumentQueryDTO { CategoryId = 2 });
            await repository.GetOptionsAsync();
            await repository.RemoveFileAsync(4, 9);
            await repository.SetStatusAsync(new DocumentStatusDTO { Id = 4, Status = 1 }, ParishNotificationContents.DocumentPublishedTitle);
            await repository.GetDocumentFileAsync(4, 9);

            DefaultNumber[] category = [DefaultNumber.One, DefaultNumber.Two, DefaultNumber.Three, DefaultNumber.Four, DefaultNumber.Five];
            DefaultNumber[] document = [DefaultNumber.One, DefaultNumber.Two, DefaultNumber.Three, DefaultNumber.Four, DefaultNumber.Five, DefaultNumber.Six, DefaultNumber.Seven, DefaultNumber.Eight, DefaultNumber.Nine];
            Assert.Equal(14, handler.Calls.Count);
            for (int index = 0; index < category.Length; index++)
            {
                AssertScope(handler.Calls[index], StoredProcedure.DocumentCategoryManage, category[index]);
            }

            for (int index = 0; index < document.Length; index++)
            {
                AssertScope(handler.Calls[category.Length + index], StoredProcedure.DocumentManage, document[index]);
            }

            Assert.Equal(3, handler.Calls[5].Parameters.Get<int>(Params.Common.LanguageId));
            Assert.Equal("s.pdf", handler.Calls[5].Parameters.Get<string>(Params.DocumentLibrary.StoredFileName));
            Assert.DoesNotContain(Params.DocumentLibrary.StoredFileName.TrimStart('@'), handler.Calls[6].Parameters.ParameterNames);
            Assert.Equal(9, handler.Calls[11].Parameters.Get<int>(Params.Common.FileId));
        }
    }
}
