namespace CatholicConnect.Parish.Application.Tests.Services.DocumentLibrary
{
    /// <summary>
    /// Tests for the phase DC3 behaviour of <see cref="DocumentLibraryService"/> and <see cref="DocumentLibraryRepository"/>: the family picker, the PDF form
    /// fields, the personalisation keys and the field map (401 without a user, 403 for any role but the Parish Admin and the Pastor, 404, 422 with the catalog
    /// message, 500 logged); a personalised upload must be a PDF with form fields (checked in memory before the file is stored); an Online Form takes no file;
    /// the new procedure refusals map to 422; the repository sends ActionIds 14 and 15, the audience and the personalised flag.
    /// </summary>
    public class DocumentLibraryDc3ServiceTests
    {
        /// <summary>The first bytes of a PDF file.</summary>
        private static readonly byte[] _pdf = [0x25, 0x50, 0x44, 0x46, 0x2D, 0x31, 0x2E, 0x37, 1, 2];

        /// <summary>The fake repository.</summary>
        private readonly FakeDocumentLibraryRepository _repository = new();

        /// <summary>The fake file store.</summary>
        private readonly FakeFileHandlerService _files = new();

        /// <summary>The fake PDF form reader and filler.</summary>
        private readonly FakePdfFormFiller _pdfFiller = new();

        /// <summary>The recording logger.</summary>
        private readonly MessageLogger<DocumentLibraryService> _logger = new();

        /// <summary>Gets the new procedure refusals with their message.</summary>
        public static TheoryData<DocumentSaveStatus, string> NewRefusals { get; } = new()
        {
            { DocumentSaveStatus.AudienceInvalid, ParishMessages.DocumentAudienceFamilyInvalid },
            { DocumentSaveStatus.PersonalisedInvalid, ParishMessages.DocumentPersonalisedNeedsPdf },
            { DocumentSaveStatus.OnlineFormNoField, ParishMessages.DocumentOnlineFormNoField }
        };

        /// <summary>Creates the service over the fakes.</summary>
        /// <param name="user">The signed-in user, or null for the Parish Admin of parish 12.</param>
        /// <returns>The service.</returns>
        private DocumentLibraryService Service(UserContextData? user = null)
        {
            return new DocumentLibraryService(_repository, _files, _pdfFiller, user ?? TestUsers.SignedIn(), _logger);
        }

        /// <summary>Stores the PDF of the fake repository's file under the parish folder.</summary>
        private void StoreFile()
        {
            _files.Files[$"{Path.Combine(ParishFilePaths.DocumentFolder, "12")}/stored.pdf"] = _pdf;
        }

        /// <summary>A personalised View And Download document with a file.</summary>
        /// <param name="name">The file name.</param>
        /// <returns>The form.</returns>
        private static DocumentDTO Personalised(string name = "form.pdf")
        {
            return new DocumentDTO { CategoryId = 2, Title = "Registration", AccessMode = DocumentLimits.AccessModeViewAndDownload, LanguageId = 1, IsPersonalised = true, File = new FormFile(new MemoryStream(_pdf), 0, _pdf.Length, "file", name) };
        }

        /// <summary>The templates logged at a level.</summary>
        /// <param name="level">The level.</param>
        /// <returns>The templates.</returns>
        private string[] Logged(LogLevel level)
        {
            return [.. _logger.Entries.Where(entry => entry.Level == level).Select(entry => entry.Template ?? string.Empty)];
        }

        /// <summary>No user gives 401 on every new method without a repository call.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task NoUser_New_Returns401()
        {
            var service = Service(TestUsers.Anonymous());

            ResultArgs[] results =
            [
                await service.GetFamiliesAsync(new DocumentFamilyQueryDTO()), await service.GetFormFieldsAsync(4, 9), service.GetPersonalisationKeys(),
                await service.SaveFieldMapAsync(new DocumentFieldMapDTO { DocumentId = 4, FileId = 9 })
            ];

            Assert.All(results, result => Assert.Equal((ErrorCodes.UnAuthorized, ErrorMessages.UnAuthorized), (result.StatusCode, result.StatusMessage)));
            Assert.Empty(_repository.Calls);
        }

        /// <summary>A parishioner is refused the family picker, the PDF fields and the field map with 403 and no repository call; the keys are open.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Parishioner_New_Returns403()
        {
            var service = Service(new UserContextData { UserId = 7, ParishId = 12, RoleId = 10 });

            ResultArgs[] results = [await service.GetFamiliesAsync(new DocumentFamilyQueryDTO()), await service.GetFormFieldsAsync(4, 9), await service.SaveFieldMapAsync(new DocumentFieldMapDTO { DocumentId = 4, FileId = 9 })];

            Assert.All(results, result => Assert.Equal(ErrorCodes.Forbidden, result.StatusCode));
            Assert.Equal([ParishMessages.DocumentFormRoleForbidden, ParishMessages.DocumentFormRoleForbidden, ParishMessages.DocumentLibraryRoleForbidden], results.Select(result => result.StatusMessage));
            Assert.Empty(_repository.Calls);
            Assert.Equal(ErrorCodes.Success, service.GetPersonalisationKeys().StatusCode);
        }

        /// <summary>The family picker answers the page; the Pastor may read it.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Families_Returns200AndThePage()
        {
            var query = new DocumentFamilyQueryDTO { Search = "smith" };

            var result = await Service(new UserContextData { UserId = 7, ParishId = 12, RoleId = 6 }).GetFamiliesAsync(query);

            Assert.Equal((ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully), (result.StatusCode, result.StatusMessage));
            Assert.Same(_repository.Families, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        /// <summary>The keys are the fixed catalog in its order with Title Case labels.</summary>
        [Fact]
        public void PersonalisationKeys_ReturnTheCatalog()
        {
            var result = Service().GetPersonalisationKeys();

            var keys = Assert.IsType<List<DocumentPersonalisationKeyResult>>(result.ResultData);
            Assert.Equal(DocumentPersonalisationKeys.All.Select(entry => entry.Key), keys.Select(key => key.Key));
            Assert.Contains(keys, key => key.Key == DocumentPersonalisationKeys.MemberFirstName && key.Label == "Member First Name");
            Assert.Equal(15, keys.Count);
        }

        /// <summary>The PDF fields of a stored PDF are read in memory and answered.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task FormFields_StoredPdf_Returns200AndTheFields()
        {
            StoreFile();

            var result = await Service().GetFormFieldsAsync(4, 9);

            Assert.Equal((ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully), (result.StatusCode, result.StatusMessage));
            Assert.Same(_pdfFiller.Fields, result.ResultData);
            Assert.Equal(1, _pdfFiller.ReadCalls);
        }

        /// <summary>A file that is not a PDF gives 422, an unreadable PDF 422 (logged), an unknown or missing file 404, a bad id 404 without a call.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task FormFields_Refusals()
        {
            var service = Service();
            _repository.File = new DocumentStoredFileResult { StoredFileName = "stored.docx", ContentType = DocumentLimits.DocxContentType };
            var word = await service.GetFormFieldsAsync(4, 9);
            _repository.File = new DocumentStoredFileResult { StoredFileName = "stored.pdf", ContentType = DocumentLimits.PdfContentType };
            var missing = await service.GetFormFieldsAsync(4, 9);
            StoreFile();
            _pdfFiller.Throws = true;
            var unreadable = await service.GetFormFieldsAsync(4, 9);
            _repository.File = null;
            var unknown = await service.GetFormFieldsAsync(4, 9);
            _repository.Calls.Clear();
            var bad = await service.GetFormFieldsAsync(0, 9);

            Assert.Equal((ErrorCodes.UnprocessableEntity, ParishMessages.DocumentFileNotPdf), (word.StatusCode, word.StatusMessage));
            Assert.Equal((ErrorCodes.NotFound, ErrorMessages.NoRecordFound), (missing.StatusCode, missing.StatusMessage));
            Assert.Equal((ErrorCodes.UnprocessableEntity, ParishMessages.DocumentPdfUnreadable), (unreadable.StatusCode, unreadable.StatusMessage));
            Assert.Equal((ErrorCodes.NotFound, ErrorMessages.NoRecordFound), (unknown.StatusCode, unknown.StatusMessage));
            Assert.Equal((ErrorCodes.NotFound, ErrorMessages.NoRecordFound), (bad.StatusCode, bad.StatusMessage));
            Assert.Empty(_repository.Calls);
            Assert.Equal([ParishLogMessages.DocumentFileMissing, ParishLogMessages.DocumentPdfUnreadable], Logged(LogLevel.Warning));
        }

        /// <summary>A field map of text fields of the PDF is saved with "Updated Successfully.".</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task FieldMap_TextFields_Returns200()
        {
            StoreFile();
            var input = new DocumentFieldMapDTO { DocumentId = 4, FileId = 9, Fields = [new DocumentFieldMapRowDTO { FieldName = "first_name", DataKey = DocumentPersonalisationKeys.MemberFirstName }] };

            var result = await Service().SaveFieldMapAsync(input);

            Assert.Equal((ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully), (result.StatusCode, result.StatusMessage));
            Assert.Equal([nameof(IDocumentLibraryRepository.GetDocumentFileAsync), nameof(IDocumentLibraryRepository.SaveFieldMapAsync)], _repository.Calls);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        /// <summary>A name that is not a text field of the PDF (a check box included) is refused with 422 naming it, without a save.</summary>
        /// <param name="name">The field name.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData("agree")]
        [InlineData("unknown_field")]
        public async Task FieldMap_NotATextField_Returns422(string name)
        {
            StoreFile();

            var result = await Service().SaveFieldMapAsync(new DocumentFieldMapDTO { DocumentId = 4, FileId = 9, Fields = [new DocumentFieldMapRowDTO { FieldName = name, DataKey = DocumentPersonalisationKeys.City }] });

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(string.Format(CultureInfo.InvariantCulture, ParishMessages.DocumentFieldMapFieldUnknown, name), result.StatusMessage);
            Assert.DoesNotContain(nameof(IDocumentLibraryRepository.SaveFieldMapAsync), _repository.Calls);
        }

        /// <summary>The field map refusals: not a PDF 422, unreadable 422, no file 404, the procedure's 404 and 422 (not personalised).</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task FieldMap_Refusals()
        {
            var service = Service();
            var input = new DocumentFieldMapDTO { DocumentId = 4, FileId = 9 };
            _repository.File = new DocumentStoredFileResult { StoredFileName = "stored.docx", ContentType = DocumentLimits.DocxContentType };
            var word = await service.SaveFieldMapAsync(input);
            _repository.File = new DocumentStoredFileResult { StoredFileName = "stored.pdf", ContentType = DocumentLimits.PdfContentType };
            var missing = await service.SaveFieldMapAsync(input);
            StoreFile();
            _repository.Outcome = new DocumentOutcomeResult { Result = (int)DocumentSaveStatus.PersonalisedInvalid };
            var notPersonalised = await service.SaveFieldMapAsync(input);
            _repository.Outcome = new DocumentOutcomeResult { Result = (int)DocumentSaveStatus.NotFound };
            var notCurrent = await service.SaveFieldMapAsync(input);
            _pdfFiller.Throws = true;
            var unreadable = await service.SaveFieldMapAsync(input);
            _repository.File = null;
            var unknown = await service.SaveFieldMapAsync(input);

            Assert.Equal((ErrorCodes.UnprocessableEntity, ParishMessages.DocumentPersonalisedNeedsPdf), (word.StatusCode, word.StatusMessage));
            Assert.Equal((ErrorCodes.NotFound, ErrorMessages.NoRecordFound), (missing.StatusCode, missing.StatusMessage));
            Assert.Equal((ErrorCodes.UnprocessableEntity, ParishMessages.DocumentPersonalisedNeedsPdf), (notPersonalised.StatusCode, notPersonalised.StatusMessage));
            Assert.Equal((ErrorCodes.NotFound, ErrorMessages.NoRecordFound), (notCurrent.StatusCode, notCurrent.StatusMessage));
            Assert.Equal((ErrorCodes.UnprocessableEntity, ParishMessages.DocumentPdfUnreadable), (unreadable.StatusCode, unreadable.StatusMessage));
            Assert.Equal((ErrorCodes.NotFound, ErrorMessages.NoRecordFound), (unknown.StatusCode, unknown.StatusMessage));
        }

        /// <summary>A personalised PDF with form fields is read in memory and stored; the document is created.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task AddPersonalised_PdfWithFields_Returns201()
        {
            var result = await Service().AddDocumentAsync(Personalised());

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(1, _pdfFiller.ReadCalls);
            Assert.Single(_files.Files);
            Assert.True(Assert.IsType<DocumentDTO>(_repository.ReceivedArgument).IsPersonalised);
        }

        /// <summary>A personalised PDF without form fields, or one that cannot be read (logged), is refused with 422 before anything is stored.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task AddPersonalised_NoFieldsOrUnreadable_Returns422()
        {
            _pdfFiller.Fields = [];
            var empty = await Service().AddDocumentAsync(Personalised());
            _pdfFiller.Throws = true;
            var unreadable = await Service().AddDocumentAsync(Personalised());

            Assert.Equal((ErrorCodes.UnprocessableEntity, ParishMessages.DocumentPersonalisedNoFields), (empty.StatusCode, empty.StatusMessage));
            Assert.Equal((ErrorCodes.UnprocessableEntity, ParishMessages.DocumentPdfUnreadable), (unreadable.StatusCode, unreadable.StatusMessage));
            Assert.Empty(_files.Files);
            Assert.Empty(_repository.Calls);
            Assert.Equal([ParishLogMessages.DocumentPdfUnreadable], Logged(LogLevel.Warning));
        }

        /// <summary>A personalised update with a new PDF without form fields is refused with 422 before anything is stored.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task UpdatePersonalised_NoFields_Returns422()
        {
            _pdfFiller.Fields = [];
            var input = new DocumentUpdateDTO { Id = 4, CategoryId = 2, Title = "Registration", AccessMode = DocumentLimits.AccessModeViewAndDownload, LanguageId = 1, IsPersonalised = true, File = new FormFile(new MemoryStream(_pdf), 0, _pdf.Length, "file", "form.pdf") };

            var result = await Service().UpdateDocumentAsync(input);

            Assert.Equal((ErrorCodes.UnprocessableEntity, ParishMessages.DocumentPersonalisedNoFields), (result.StatusCode, result.StatusMessage));
            Assert.Empty(_files.Files);
        }

        /// <summary>An Online Form that is sent a file is refused with 422 before anything is stored.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task AddOnlineForm_WithAFile_Returns422()
        {
            var input = Personalised();
            input.IsPersonalised = false;
            input.AccessMode = DocumentLimits.AccessModeOnlineForm;

            var result = await Service().AddDocumentAsync(input);

            Assert.Equal((ErrorCodes.UnprocessableEntity, ParishMessages.DocumentFileNotAllowedForOnlineForm), (result.StatusCode, result.StatusMessage));
            Assert.Empty(_files.Files);
            Assert.Equal(0, _pdfFiller.ReadCalls);
        }

        /// <summary>An Online Form without a file is created.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task AddOnlineForm_NoFile_Returns201()
        {
            var result = await Service().AddDocumentAsync(new DocumentDTO { CategoryId = 2, Title = "Volunteer Sign-Up", AccessMode = DocumentLimits.AccessModeOnlineForm });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Null(_repository.ReceivedFile);
        }

        /// <summary>The new procedure refusals of an add, an update and a status change map to 422 with their message.</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(NewRefusals))]
        public async Task NewRefusals_Return422(DocumentSaveStatus status, string message)
        {
            _repository.Outcome = new DocumentOutcomeResult { Result = (int)status };
            var service = Service();

            ResultArgs[] results =
            [
                await service.AddDocumentAsync(new DocumentDTO { CategoryId = 2, Title = "Volunteer Sign-Up", AccessMode = DocumentLimits.AccessModeOnlineForm }),
                await service.UpdateDocumentAsync(new DocumentUpdateDTO { Id = 4, CategoryId = 2, Title = "Volunteer Sign-Up", AccessMode = DocumentLimits.AccessModeOnlineForm }),
                await service.SetDocumentStatusAsync(new DocumentStatusDTO { Id = 4, Status = DocumentLimits.StatusPublished })
            ];

            Assert.All(results, result => Assert.Equal((ErrorCodes.UnprocessableEntity, message), (result.StatusCode, result.StatusMessage)));
        }

        /// <summary>A failure of a new method gives 500 and is logged.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task NewMethods_Failure_Returns500AndLogs()
        {
            _repository.Throws = true;
            var service = Service();

            ResultArgs[] results = [await service.GetFamiliesAsync(new DocumentFamilyQueryDTO()), await service.GetFormFieldsAsync(4, 9), await service.SaveFieldMapAsync(new DocumentFieldMapDTO { DocumentId = 4, FileId = 9 })];

            Assert.All(results, result => Assert.Equal((ErrorCodes.InternalServerError, ErrorMessages.InternalServerError), (result.StatusCode, result.StatusMessage)));
            Assert.Equal(3, Logged(LogLevel.Error).Length);
            Assert.All(Logged(LogLevel.Error), template => Assert.Equal(ParishLogMessages.DocumentPersonalisationFailed, template));
        }

        /// <summary>The repository sends ActionIds 14 and 15 with the token scope, the field map as a table, and the audience and personalised flag on add.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Repository_SendsTheDc3ActionsAndValues()
        {
            var handler = new RecordingDapperHandler();
            var repository = new DocumentLibraryRepository(handler, new UserContextData { UserId = 44, ParishId = 33, RoleId = 1 });

            await repository.GetFamiliesAsync(new DocumentFamilyQueryDTO { Search = "smith" });
            await repository.SaveFieldMapAsync(new DocumentFieldMapDTO { DocumentId = 4, FileId = 9, Fields = [new DocumentFieldMapRowDTO { FieldName = "first_name", DataKey = DocumentPersonalisationKeys.MemberFirstName }] });
            await repository.AddDocumentAsync(new DocumentDTO { Title = "A", Audience = DocumentLimits.AudienceSelectedFamilies, FamilyIds = [5, 6], IsPersonalised = true }, null, ParishNotificationContents.DocumentPublishedTitle);

            DefaultNumber[] actions = [DefaultNumber.Fourteen, DefaultNumber.Fifteen, DefaultNumber.One];
            Assert.Equal(3, handler.Calls.Count);
            for (int index = 0; index < actions.Length; index++)
            {
                var call = handler.Calls[index];
                Assert.Equal(StoredProcedure.DocumentManage, call.Sql);
                Assert.Equal(CommandType.StoredProcedure, call.CommandType);
                Assert.Equal((int)actions[index], call.Parameters.Get<int>(Params.Common.ActionId));
                Assert.Equal(33, call.Parameters.Get<int>(Params.Common.ParishId));
                Assert.Equal(44, call.Parameters.Get<int>(Params.Authentication.UserId));
            }

            Assert.Contains(Params.DocumentLibrary.FieldMap.TrimStart('@'), handler.Calls[1].Parameters.ParameterNames);
            Assert.Equal(4, handler.Calls[1].Parameters.Get<int>(Params.Common.Id));
            Assert.Equal(DocumentLimits.AudienceSelectedFamilies, handler.Calls[2].Parameters.Get<byte>(Params.DocumentLibrary.Audience));
            Assert.True(handler.Calls[2].Parameters.Get<bool>(Params.DocumentLibrary.IsPersonalised));
            Assert.Contains(Params.DocumentLibrary.AudienceFamilyIds.TrimStart('@'), handler.Calls[2].Parameters.ParameterNames);
        }
    }
}
