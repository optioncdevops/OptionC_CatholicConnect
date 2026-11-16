namespace CatholicConnect.Parish.Application.Tests.Services.StaffImport
{
    /// <summary>
    /// Tests for <see cref="StaffImportService"/>: the template, the summary, the rows with their messages, every refusal of an upload (no file, not a workbook,
    /// not the template, no row, too many rows, the parish gone), the staged rows, every confirm outcome, the discard, the unauthenticated refusal and the
    /// exception path.
    /// </summary>
    public class StaffImportServiceTests
    {
        private readonly FakeStaffImportRepository _repository = new();

        private StaffImportService Service(UserContextData? user = null)
        {
            return new StaffImportService(_repository, user ?? TestUsers.SignedIn(), NullLogger<StaffImportService>.Instance);
        }

        private static byte[] Template()
        {
            return ExcelWorkbookHelper.BuildTemplate(StaffImportTemplate.Sheets());
        }

        private static int Column(string header)
        {
            return ImportWorkbooks.Column(StaffImportTemplate.Sheets()[0], header);
        }

        [Fact]
        public async Task GetTemplateAsync_Options_ReturnsTheWorkbookWithTheParishLists()
        {
            _repository.Options = new ImportOptionsResult { Countries = [new LookupResult { Id = 1, Name = "United States" }], BloodGroups = [new LookupResult { Id = 1, Name = "A Positive" }] };

            var result = await Service().GetTemplateAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal(ExcelWorkbookHelper.ContentType, file.ContentType);
            using var workbook = Workbook.Open(new MemoryStream(file.Content));
            Assert.Equal(StaffImportTemplate.FirstName, workbook.Worksheets[StaffImportTemplate.SheetName].Cells[1, Column(StaffImportTemplate.FirstName)].Value);
            Assert.Equal(StaffImportTemplate.Password, workbook.Worksheets[StaffImportTemplate.SheetName].Cells[1, Column(StaffImportTemplate.Password)].Value);
            Assert.Equal(1, _repository.Calls);
        }

        [Fact]
        public async Task GetTemplateAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetTemplateAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetTemplateAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetTemplateAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetSummaryAsync_Pending_ReturnsTheSummary()
        {
            var result = await Service().GetSummaryAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Summary, result.ResultData);
        }

        [Fact]
        public async Task GetSummaryAsync_NothingPending_ReturnsSuccessWithoutData()
        {
            _repository.Summary = null;

            var result = await Service().GetSummaryAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task GetSummaryAsync_NoUserOrThrows_IsRefused()
        {
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).GetSummaryAsync()).StatusCode);
            _repository.Throws = true;
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().GetSummaryAsync()).StatusCode);
        }

        [Fact]
        public async Task GetRowsAsync_Rows_DescribeEveryErrorBit()
        {
            var failing = new StaffImportRowResult { RowNo = 3, ErrorFlags = (long)(StaffImportErrors.FirstNameRequired | StaffImportErrors.PasswordInvalid) };
            var clean = new StaffImportRowResult { RowNo = 2 };
            _repository.Page = new PagedResult<StaffImportRowResult> { Items = [clean, failing], TotalCount = 2 };
            var query = new ImportRowQueryDTO { HasErrors = true };

            var result = await Service().GetRowsAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(query, _repository.ReceivedQuery);
            Assert.Empty(clean.Errors);
            Assert.Equal([ParishMessages.FirstNameRequired, ParishMessages.PasswordInvalid], failing.Errors);
        }

        [Fact]
        public async Task GetRowsAsync_NullQuery_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetRowsAsync(null!));
        }

        [Fact]
        public async Task GetRowsAsync_NoUserOrThrows_IsRefused()
        {
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).GetRowsAsync(new ImportRowQueryDTO())).StatusCode);
            _repository.Throws = true;
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().GetRowsAsync(new ImportRowQueryDTO())).StatusCode);
        }

        [Fact]
        public async Task UploadAsync_FilledTemplate_StagesEveryFilledRowAsText()
        {
            byte[] file = ImportWorkbooks.Fill(Template(), StaffImportTemplate.SheetName,
            [
                (2, Column(StaffImportTemplate.FirstName), "  Anna "),
                (2, Column(StaffImportTemplate.Gender), "Female"),
                (2, Column(StaffImportTemplate.DateOfBirth), new DateTime(1990, 5, 17, 0, 0, 0, DateTimeKind.Unspecified)),
                (2, Column(StaffImportTemplate.Mobile), 5551234567d),
                (2, Column(StaffImportTemplate.Password), " Pass#2026 "),
                (4, Column(StaffImportTemplate.LastName), "Second")
            ]);

            var result = await Service().UploadAsync(ImportWorkbooks.Upload(file, "staff.xlsx"));

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ParishMessages.ImportUploaded, result.StatusMessage);
            Assert.Same(_repository.Summary, result.ResultData);
            Assert.Equal("staff.xlsx", _repository.StagedFileName);
            Assert.Equal(2, _repository.StagedRows.Count);
            var first = _repository.StagedRows[0];
            Assert.Equal(2, first.RowNo);
            Assert.Equal("Anna", first.FirstName);
            Assert.Equal("Female", first.Gender);
            Assert.Equal("1990-05-17", first.DateOfBirth);
            Assert.Equal("5551234567", first.Mobile);
            Assert.Equal(" Pass#2026 ", first.Password);
            Assert.Null(first.LastName);
            Assert.Equal(4, _repository.StagedRows[1].RowNo);
            Assert.Equal("Second", _repository.StagedRows[1].LastName);
        }

        [Fact]
        public async Task UploadAsync_PathInTheFileName_KeepsTheNameOnly()
        {
            byte[] file = ImportWorkbooks.Fill(Template(), StaffImportTemplate.SheetName, [(2, Column(StaffImportTemplate.FirstName), "Anna")]);

            await Service().UploadAsync(ImportWorkbooks.Upload(file, @"C:\Users\someone\staff.xlsx"));

            Assert.Equal("staff.xlsx", _repository.StagedFileName);
        }

        [Fact]
        public async Task UploadAsync_NoFile_ReturnsBadRequest()
        {
            var result = await Service().UploadAsync(new ImportFileDTO());

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(ParishMessages.ImportFileRequired, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task UploadAsync_NotAWorkbook_ReturnsUnprocessableEntity()
        {
            var result = await Service().UploadAsync(ImportWorkbooks.Upload(Encoding.UTF8.GetBytes("First Name,Last Name"), "staff.xlsx"));

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(ParishMessages.ImportFileUnreadable, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task UploadAsync_OtherTemplate_ReturnsTemplateMismatch()
        {
            byte[] file = ExcelWorkbookHelper.BuildTemplate(FamilyImportTemplate.Sheets());

            var result = await Service().UploadAsync(ImportWorkbooks.Upload(file, "families.xlsx"));

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(ParishMessages.ImportTemplateMismatch, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task UploadAsync_HeaderChanged_ReturnsTemplateMismatch()
        {
            byte[] file = ImportWorkbooks.Fill(Template(), StaffImportTemplate.SheetName, [(1, Column(StaffImportTemplate.Gender), "Sex"), (2, 1, "x")]);

            var result = await Service().UploadAsync(ImportWorkbooks.Upload(file, "staff.xlsx"));

            Assert.Equal(ParishMessages.ImportTemplateMismatch, result.StatusMessage);
        }

        [Fact]
        public async Task UploadAsync_EmptyTemplate_ReturnsNoRows()
        {
            var result = await Service().UploadAsync(ImportWorkbooks.Upload(Template(), "staff.xlsx"));

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(ParishMessages.ImportNoRows, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task UploadAsync_MoreRowsThanTheLimit_ReturnsTooManyRows()
        {
            int column = Column(StaffImportTemplate.FirstName);
            byte[] file = ImportWorkbooks.Fill(Template(), StaffImportTemplate.SheetName, Enumerable.Range(2, ImportLimits.StaffMaxRows + 1).Select(row => (row, column, (object)"Name")));

            var result = await Service().UploadAsync(ImportWorkbooks.Upload(file, "staff.xlsx"));

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(ParishMessages.ImportTooManyStaffRows, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task UploadAsync_ParishGone_ReturnsNotFound()
        {
            _repository.Summary = new StaffImportSummaryResult();
            byte[] file = ImportWorkbooks.Fill(Template(), StaffImportTemplate.SheetName, [(2, Column(StaffImportTemplate.FirstName), "Anna")]);

            var result = await Service().UploadAsync(ImportWorkbooks.Upload(file, "staff.xlsx"));

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task UploadAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).UploadAsync(ImportWorkbooks.Upload(Template(), "staff.xlsx"));

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task UploadAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;
            byte[] file = ImportWorkbooks.Fill(Template(), StaffImportTemplate.SheetName, [(2, Column(StaffImportTemplate.FirstName), "Anna")]);

            var result = await Service().UploadAsync(ImportWorkbooks.Upload(file, "staff.xlsx"));

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task UploadAsync_NullInput_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().UploadAsync(null!));
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, ParishMessages.ImportConfirmed)]
        [InlineData(0, ErrorCodes.Conflict, ParishMessages.ImportNotPending)]
        [InlineData(-1, ErrorCodes.UnprocessableEntity, ParishMessages.ImportNothingValid)]
        [InlineData(-50, ErrorCodes.InternalServerError, ErrorMessages.InternalServerError)]
        public async Task ConfirmAsync_Outcome_MapsToStatusAndMessage(int outcome, int statusCode, string message)
        {
            _repository.Commit = new StaffImportCommitResult { Result = outcome, Imported = 2, Skipped = 1 };

            var result = await Service().ConfirmAsync(new ImportConfirmDTO { BatchId = 7 });

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Same(_repository.Commit, result.ResultData);
            Assert.Equal(7, _repository.ConfirmedBatchId);
        }

        [Fact]
        public async Task ConfirmAsync_NoUserOrThrows_IsRefused()
        {
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).ConfirmAsync(new ImportConfirmDTO { BatchId = 7 })).StatusCode);
            Assert.Equal(0, _repository.Calls);
            _repository.Throws = true;
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().ConfirmAsync(new ImportConfirmDTO { BatchId = 7 })).StatusCode);
        }

        [Fact]
        public async Task ConfirmAsync_NullInput_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().ConfirmAsync(null!));
        }

        [Fact]
        public async Task DiscardAsync_Pending_ReturnsDeleted()
        {
            var result = await Service().DiscardAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
        }

        [Fact]
        public async Task DiscardAsync_NothingPending_ReturnsNotFound()
        {
            _repository.Discarded = 0;

            var result = await Service().DiscardAsync();

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task DiscardAsync_NoUserOrThrows_IsRefused()
        {
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).DiscardAsync()).StatusCode);
            _repository.Throws = true;
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().DiscardAsync()).StatusCode);
        }
    }
}
