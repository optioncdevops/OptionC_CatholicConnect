namespace CatholicConnect.Institution.Application.Tests.Services.StaffImport
{
    /// <summary>
    /// Tests for <see cref="StaffImportService"/> (IN28): the template, the refusals of the file, the shape checks of a row, the database findings, the confirm with the
    /// invitations of the Can Sign In rows, and the exception path. Workbooks are built in memory with the real ExcelWorkbookService.
    /// </summary>
    public class StaffImportServiceTests
    {
        private readonly FakeStaffImportRepository _repository = new();
        private readonly FakeStaffInvitationService _invitation = new();
        private readonly ExcelWorkbookService _excel = new();

        private StaffImportService Service(int institutionId = 14)
        {
            return new StaffImportService(_repository, new FakeStaffJobRoleRepository(), _invitation, _excel, TestData.Token(institutionId, 1), NullLogger<StaffImportService>.Instance);
        }

        private StaffImportDTO Upload(params IReadOnlyList<string?>[] rows)
        {
            List<IReadOnlyList<string?>> all = [StaffImportLimits.Headings];
            all.AddRange(rows);
            byte[] content = _excel.CreateWorkbook([new ExcelSheetData { Name = StaffImportLimits.StaffSheetName, Rows = all }]);
            var stream = new MemoryStream(content);
            return new StaffImportDTO { File = new FormFile(stream, 0, content.Length, "file", "staff.xlsx") };
        }

        private static StaffImportDTO Raw(byte[] content, string name)
        {
            return new StaffImportDTO { File = new FormFile(new MemoryStream(content), 0, content.Length, "file", name) };
        }

        [Fact]
        public async Task GetImportTemplate_AnswersTheWorkbook()
        {
            var result = await Service().GetImportTemplateAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal(StaffImportLimits.TemplateFileName, file.FileName);
            Assert.Equal(StaffImportLimits.ContentType, file.ContentType);
            Assert.NotEmpty(file.Content);
        }

        [Fact]
        public async Task GetImportTemplate_ChoiceToken_AnswersUnAuthorized()
        {
            var result = await Service(0).GetImportTemplateAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
        }

        [Fact]
        public async Task ValidateImport_NoFile_AnswersBadRequest()
        {
            var result = await Service().ValidateImportAsync(new StaffImportDTO());

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(DPCommonMessages.ImportFileRequired, result.StatusMessage);
        }

        [Fact]
        public async Task ValidateImport_WrongExtension_AnswersBadRequest()
        {
            var result = await Service().ValidateImportAsync(Raw([1, 2, 3], "staff.csv"));

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(DPCommonMessages.ImportFileType, result.StatusMessage);
        }

        [Fact]
        public async Task ValidateImport_NotAZip_AnswersUnprocessable()
        {
            var result = await Service().ValidateImportAsync(Raw([1, 2, 3], "staff.xlsx"));

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(DPCommonMessages.ImportFileType, result.StatusMessage);
        }

        [Fact]
        public async Task ValidateImport_WrongHeading_AnswersUnprocessable()
        {
            byte[] content = _excel.CreateWorkbook([new ExcelSheetData { Name = "Staff", Rows = [["Name", "Last Name *"]] }]);

            var result = await Service().ValidateImportAsync(Raw(content, "staff.xlsx"));

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.StartsWith("Heading Of Column A", result.StatusMessage, StringComparison.Ordinal);
        }

        [Fact]
        public async Task ValidateImport_NoDataRows_AnswersUnprocessable()
        {
            var result = await Service().ValidateImportAsync(Upload());

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(DPCommonMessages.ImportNoRows, result.StatusMessage);
        }

        [Fact]
        public async Task ValidateImport_ValidRows_SendsThemToTheDatabaseAndAnswersValidated()
        {
            var result = await Service().ValidateImportAsync(Upload(["Ada", "Lee", "ada@example.org", "(555) 123-4567", "Teacher", "2026-09-01", "Yes"], ["Bo", "Ray", null, null, "Nurse", "2026-09-02", null]));

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(DPCommonMessages.ImportValidated, result.StatusMessage);
            var check = Assert.IsType<StaffImportValidationResult>(result.ResultData);
            Assert.Equal(2, check.ValidRows);
            Assert.Equal(2, _repository.LastRows.Count);
            Assert.True(_repository.LastRows[0].CanSignIn);
            Assert.Equal("2026-09-01", _repository.LastRows[0].DateFrom);
        }

        [Fact]
        public async Task ValidateImport_ShapeErrors_AreListedPerRowAndNotSentToTheDatabase()
        {
            var result = await Service().ValidateImportAsync(Upload([null, "Lee", null, null, "Teacher", "2026-09-01", null], ["Ada", "Lee", "not-an-email", null, null, "01/09/2026", "Maybe"], ["Bo", "Ray", null, null, "Nurse", "2026-09-02", "Yes"]));

            var check = Assert.IsType<StaffImportValidationResult>(result.ResultData);
            Assert.Equal(DPCommonMessages.ImportValidatedWithErrors, result.StatusMessage);
            Assert.Equal(3, check.ErrorRows);
            Assert.Contains(check.Messages, message => message.RowNumber == 2 && message.Message == InstitutionMessages.FirstNameRequired);
            Assert.Contains(check.Messages, message => message.RowNumber == 3 && message.Message == InstitutionMessages.EmailInvalid);
            Assert.Contains(check.Messages, message => message.RowNumber == 3 && message.Message == StaffMessages.ImportRoleRequired);
            Assert.Contains(check.Messages, message => message.RowNumber == 3 && message.Message == DPCommonMessages.ImportDateInvalid);
            Assert.Contains(check.Messages, message => message.RowNumber == 3 && message.Message == StaffMessages.ImportCanSignInInvalid);
            Assert.Contains(check.Messages, message => message.RowNumber == 4 && message.Message == StaffMessages.EmailMissing);
            Assert.Empty(_repository.LastRows);
        }

        /// <summary>A phone with letters or with fewer than 10 digits marks its row with the phone message of Add Staff; the rows are not sent to the database.</summary>
        [Fact]
        public async Task ValidateImport_PhoneNotValid_MarksTheRow()
        {
            var result = await Service().ValidateImportAsync(Upload(["Ada", "Lee", null, "call me", "Teacher", "2026-09-01", null], ["Bo", "Ray", null, "555-1234", "Nurse", "2026-09-02", null]));

            var check = Assert.IsType<StaffImportValidationResult>(result.ResultData);
            Assert.Equal(2, check.ErrorRows);
            Assert.Contains(check.Messages, message => message.RowNumber == 2 && message.Message == InstitutionProfileMessages.PhoneInvalid);
            Assert.Contains(check.Messages, message => message.RowNumber == 3 && message.Message == InstitutionProfileMessages.PhoneInvalid);
            Assert.Empty(_repository.LastRows);
        }

        [Theory]
        [InlineData(-4, StaffMessages.ImportRoleUnknown)]
        [InlineData(-7, StaffMessages.Duplicate)]
        [InlineData(-22, StaffMessages.ImportHeadRoleTaken)]
        [InlineData(-1, StaffMessages.AdminOnly)]
        public async Task ValidateImport_DatabaseFinding_MarksTheRow(int code, string message)
        {
            _repository.Findings = [new StaffImportFindingResult { RowNumber = 2, ResultCode = code, Severity = 1 }];

            var result = await Service().ValidateImportAsync(Upload(["Ada", "Lee", "ada@example.org", null, "Teacher", "2026-09-01", "Yes"]));

            var check = Assert.IsType<StaffImportValidationResult>(result.ResultData);
            Assert.Equal(1, check.ErrorRows);
            Assert.Equal(message, Assert.Single(check.Messages).Message);
            Assert.False(Assert.Single(check.Rows).IsValid);
        }

        [Fact]
        public async Task CommitImport_Saved_InvitesTheCanSignInRows()
        {
            _repository.Commit = new StaffImportOutcomeResult { ImportedRows = 2, SignInStaffIds = [31] };

            var result = await Service().CommitImportAsync(Upload(["Ada", "Lee", "ada@example.org", null, "Teacher", "2026-09-01", "Yes"], ["Bo", "Ray", null, null, "Nurse", "2026-09-02", null]));

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(DPCommonMessages.ImportSaved, result.StatusMessage);
            var saved = Assert.IsType<StaffImportCommitResult>(result.ResultData);
            Assert.Equal(2, saved.ImportedRows);
            Assert.Equal(0, saved.SkippedRows);
            Assert.Equal(1, saved.InvitedRows);
            Assert.Equal([31], _invitation.Invited);
        }

        [Fact]
        public async Task CommitImport_NothingValid_AnswersUnprocessableWithTheCheck()
        {
            var result = await Service().CommitImportAsync(Upload([null, null, null, null, "Teacher", "2026-09-01", null]));

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(DPCommonMessages.ImportNothingToSave, result.StatusMessage);
            Assert.IsType<StaffImportValidationResult>(result.ResultData);
            Assert.Empty(_invitation.Invited);
        }

        [Fact]
        public async Task CommitImport_UniqueViolationWhileSaving_AnswersConflictAndInvitesNobody()
        {
            _repository.Commit = new StaffImportOutcomeResult { ImportedRows = StaffImportLimits.CommitConflict };

            var result = await Service().CommitImportAsync(Upload(["Ada", "Lee", "ada@example.org", null, "Teacher", "2026-09-01", "Yes"]));

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(StaffMessages.ImportConflict, result.StatusMessage);
            Assert.Empty(_invitation.Invited);
        }

        [Fact]
        public async Task ValidateImport_MoreCanSignInRowsThanTheLimit_AnswersUnprocessable()
        {
            var rows = Enumerable.Range(1, StaffImportLimits.MaxSignInRows + 1)
                .Select(index => (IReadOnlyList<string?>)["Ada" + index, "Lee", "ada" + index + "@example.org", null, "Teacher", "2026-09-01", "Yes"]).ToArray();

            var result = await Service().ValidateImportAsync(Upload(rows));

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(StaffMessages.ImportTooManySignIns, result.StatusMessage);
        }

        [Fact]
        public async Task ValidateImport_ExactlyTheCanSignInLimit_IsChecked()
        {
            var rows = Enumerable.Range(1, StaffImportLimits.MaxSignInRows)
                .Select(index => (IReadOnlyList<string?>)["Ada" + index, "Lee", "ada" + index + "@example.org", null, "Teacher", "2026-09-01", "Yes"]).ToArray();

            var result = await Service().ValidateImportAsync(Upload(rows));

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
        }

        [Fact]
        public async Task EveryMethod_RepositoryThrows_AnswersInternalServerError()
        {
            _repository.Throws = true;

            var check = await Service().ValidateImportAsync(Upload(["Ada", "Lee", null, null, "Teacher", "2026-09-01", null]));
            var commit = await Service().CommitImportAsync(Upload(["Ada", "Lee", null, null, "Teacher", "2026-09-01", null]));

            Assert.Equal(ErrorCodes.InternalServerError, check.StatusCode);
            Assert.Equal(ErrorCodes.InternalServerError, commit.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, commit.StatusMessage);
        }
    }
}
