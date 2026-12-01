namespace CatholicConnect.DPCommon.Application.Tests.Services.Institution
{
    /// <summary>
    /// Tests for <see cref="InstitutionImportService"/>: the template, the refusals of the file itself, the shape checks of the rows, the database findings (errors and
    /// warnings), the check answer and the confirm that saves the valid rows.
    /// </summary>
    public class InstitutionImportServiceTests
    {
        private readonly FakeInstitutionImportRepository _repository = new();

        private readonly FakeInstitutionRepository _institutionRepository = new();

        private readonly FakeInstitutionExcelWorkbookService _excel = new();

        private InstitutionImportService Service(UserContextData? user = null)
        {
            return new InstitutionImportService(_repository, _institutionRepository, _excel, user ?? TestUsers.SignedIn(), NullLogger<InstitutionImportService>.Instance);
        }

        private static InstitutionImportDTO Upload(string fileName = "Institutions.xlsx")
        {
            byte[] content = [InstitutionImportLimits.ZipFirstByte, InstitutionImportLimits.ZipSecondByte, 3, 4];
            return new InstitutionImportDTO { File = new FormFile(new MemoryStream(content), 0, content.Length, "file", fileName) };
        }

        private void Sheet(params IReadOnlyList<string?>[] rows)
        {
            _excel.Content = new ExcelSheetContent { Rows = [InstitutionImportLimits.Headings, .. rows] };
        }

        [Fact]
        public async Task GetImportTemplateAsync_BuildsTheFourSheetsWithTheLists()
        {
            _institutionRepository.Options = new InstitutionOptionsResult { Types = [new InstitutionLookupResult { Id = 1, Name = "Elementary School" }], Parishes = [new InstitutionParishOptionResult { Id = 7, Name = "St Anne" }] };

            var result = await Service().GetImportTemplateAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal(InstitutionImportLimits.TemplateFileName, file.FileName);
            Assert.Equal([InstitutionImportLimits.InstitutionsSheetName, InstitutionImportLimits.TypesSheetName, InstitutionImportLimits.ParishesSheetName, InstitutionImportLimits.InstructionsSheetName], _excel.CreatedSheets.Select(sheet => sheet.Name));
            Assert.Equal("Elementary School", _excel.CreatedSheets[1].Rows[1][0]);
        }

        [Fact]
        public async Task EveryMethod_NoUser_ReturnsUnAuthorized()
        {
            var service = Service(TestUsers.Anonymous());

            Assert.Equal(ErrorCodes.UnAuthorized, (await service.GetImportTemplateAsync()).StatusCode);
            Assert.Equal(ErrorCodes.UnAuthorized, (await service.ValidateImportAsync(Upload())).StatusCode);
            Assert.Equal(ErrorCodes.UnAuthorized, (await service.CommitImportAsync(Upload())).StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task ValidateImportAsync_FileProblems_AreRefused()
        {
            Assert.Equal(DPCommonMessages.ImportFileRequired, (await Service().ValidateImportAsync(new InstitutionImportDTO())).StatusMessage);
            Assert.Equal(DPCommonMessages.ImportFileType, (await Service().ValidateImportAsync(Upload("Institutions.csv"))).StatusMessage);
            _excel.UnreadableWorkbook = true;
            Assert.Equal(DPCommonMessages.ImportFileInvalid, (await Service().ValidateImportAsync(Upload())).StatusMessage);
        }

        [Fact]
        public async Task ValidateImportAsync_WrongHeading_IsRefused()
        {
            _excel.Content = new ExcelSheetContent { Rows = [["Title"]] };

            var result = await Service().ValidateImportAsync(Upload());

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.StartsWith("Heading Of Column A", result.StatusMessage, StringComparison.Ordinal);
        }

        [Fact]
        public async Task ValidateImportAsync_NoDataRows_IsRefused()
        {
            Sheet();

            var result = await Service().ValidateImportAsync(Upload());

            Assert.Equal(DPCommonMessages.ImportNoRows, result.StatusMessage);
        }

        [Fact]
        public async Task ValidateImportAsync_ShapeErrors_AreListedAndTheRowIsNotSentToTheDatabase()
        {
            Sheet(["St Mary School", null, "Elementary School", "Diocese", null, "2001-09-01", null, null, null, null], [string.Empty, null, string.Empty, string.Empty, null, "31/12/2001", null, null, null, "not-an-email"]);

            var result = await Service().ValidateImportAsync(Upload());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(DPCommonMessages.ImportValidatedWithErrors, result.StatusMessage);
            var check = Assert.IsType<InstitutionImportValidationResult>(result.ResultData);
            Assert.Equal(2, check.TotalRows);
            Assert.Equal(1, check.ValidRows);
            Assert.Equal(1, check.ErrorRows);
            Assert.Contains(check.Messages, message => message.RowNumber == 3 && message.Message == DPCommonMessages.InstitutionNameRequired);
            Assert.Contains(check.Messages, message => message.RowNumber == 3 && message.Message == DPCommonMessages.ImportDateInvalid);
            Assert.Contains(check.Messages, message => message.RowNumber == 3 && message.Message == DPCommonMessages.EmailInvalid);
            var sent = Assert.Single(_repository.ReceivedRows);
            Assert.Equal(2, sent.RowNumber);
            Assert.Equal("2001-09-01", sent.EstablishedOn);
        }

        [Fact]
        public async Task ValidateImportAsync_DatabaseFindings_AreMappedToErrorsAndWarnings()
        {
            Sheet(["St Mary School", null, "Elementary School", "Diocese", null, null, null, null, null, null], ["St Marys School", null, "Elementary School", "Parish", null, null, null, null, null, null]);
            _repository.Findings = [new InstitutionImportFindingResult { RowNumber = 2, ResultCode = (int)InstitutionImportCode.SimilarName, Severity = (byte)InstitutionImportSeverity.Warning }, new InstitutionImportFindingResult { RowNumber = 3, ResultCode = (int)InstitutionImportCode.OwnerInvalid, Severity = (byte)InstitutionImportSeverity.Error }];

            var result = await Service().ValidateImportAsync(Upload());

            var check = Assert.IsType<InstitutionImportValidationResult>(result.ResultData);
            Assert.Equal(1, check.ValidRows);
            Assert.Equal(1, check.WarningRows);
            Assert.Contains(check.Messages, message => message.RowNumber == 2 && message.IsWarning && message.Message == DPCommonMessages.ImportSimilarName);
            Assert.Contains(check.Messages, message => message.RowNumber == 3 && !message.IsWarning && message.Message == DPCommonMessages.InstitutionOwnerInvalid);
            Assert.True(check.Rows.Single(row => row.RowNumber == 2).HasWarning);
            Assert.False(check.Rows.Single(row => row.RowNumber == 3).IsValid);
        }

        [Fact]
        public async Task ValidateImportAsync_NoFinding_IsValidated()
        {
            Sheet(["St Mary School", null, "Elementary School", "Diocese", null, null, null, null, null, null]);

            var result = await Service().ValidateImportAsync(Upload());

            Assert.Equal(DPCommonMessages.ImportValidated, result.StatusMessage);
        }

        [Fact]
        public async Task CommitImportAsync_ValidRows_SavesAndReturnsTheCounts()
        {
            Sheet(["St Mary School", null, "Elementary School", "Diocese", null, null, null, null, null, null], [string.Empty, null, "Elementary School", "Diocese", null, null, null, null, null, null]);
            _repository.Committed = new InstitutionImportOutcomeResult { ImportedRows = 1 };

            var result = await Service().CommitImportAsync(Upload());

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(DPCommonMessages.ImportSaved, result.StatusMessage);
            var saved = Assert.IsType<InstitutionImportCommitResult>(result.ResultData);
            Assert.Equal(1, saved.ImportedRows);
            Assert.Equal(1, saved.SkippedRows);
        }

        [Fact]
        public async Task CommitImportAsync_NoValidRow_IsRefusedWithoutSaving()
        {
            Sheet([string.Empty, null, "Elementary School", "Diocese", null, null, null, null, null, null]);

            var result = await Service().CommitImportAsync(Upload());

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(DPCommonMessages.ImportNothingToSave, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task CommitImportAsync_NothingSavedByTheDatabase_IsRefused()
        {
            Sheet(["St Mary School", null, "Elementary School", "Diocese", null, null, null, null, null, null]);
            _repository.Committed = new InstitutionImportOutcomeResult { ImportedRows = 0 };

            var result = await Service().CommitImportAsync(Upload());

            Assert.Equal(DPCommonMessages.ImportNothingToSave, result.StatusMessage);
        }

        [Fact]
        public async Task ValidateImportAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            Sheet(["St Mary School", null, "Elementary School", "Diocese", null, null, null, null, null, null]);
            _repository.Throws = true;

            var result = await Service().ValidateImportAsync(Upload());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }
    }
}
