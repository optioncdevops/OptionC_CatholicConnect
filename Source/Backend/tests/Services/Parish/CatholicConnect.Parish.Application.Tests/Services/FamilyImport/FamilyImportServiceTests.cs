namespace CatholicConnect.Parish.Application.Tests.Services.FamilyImport
{
    /// <summary>
    /// Tests for <see cref="FamilyImportService"/>: the two-sheet template, the summary, the family and member rows with their messages, every refusal of an
    /// upload, the staged rows of both sheets, every confirm outcome, the discard, the unauthenticated refusal and the exception path.
    /// </summary>
    public class FamilyImportServiceTests
    {
        private readonly FakeFamilyImportRepository _repository = new();

        private FamilyImportService Service(UserContextData? user = null)
        {
            return new FamilyImportService(_repository, user ?? TestUsers.SignedIn(), NullLogger<FamilyImportService>.Instance);
        }

        private static byte[] Template()
        {
            return ExcelWorkbookHelper.BuildTemplate(FamilyImportTemplate.Sheets());
        }

        private static int FamilyColumn(string header)
        {
            return ImportWorkbooks.Column(FamilyImportTemplate.Sheets()[0], header);
        }

        private static int MemberColumn(string header)
        {
            return ImportWorkbooks.Column(FamilyImportTemplate.Sheets()[1], header);
        }

        private static byte[] OneFamily()
        {
            byte[] file = ImportWorkbooks.Fill(Template(), FamilyImportTemplate.FamilySheetName, [(2, FamilyColumn(FamilyImportTemplate.FamilyRef), "F1"), (2, FamilyColumn(FamilyImportTemplate.FamilyName), "Good")]);
            return ImportWorkbooks.Fill(file, FamilyImportTemplate.MemberSheetName,
            [
                (2, MemberColumn(FamilyImportTemplate.FamilyRef), "F1"),
                (2, MemberColumn(FamilyImportTemplate.IsHead), "Yes"),
                (2, MemberColumn(FamilyImportTemplate.DateOfBirth), new DateTime(1970, 3, 4, 0, 0, 0, DateTimeKind.Unspecified)),
                (2, MemberColumn(FamilyImportTemplate.Password), " Secret#1 "),
                (3, MemberColumn(FamilyImportTemplate.FamilyRef), "F1"),
                (3, MemberColumn(FamilyImportTemplate.FirstName), "Gus")
            ]);
        }

        [Fact]
        public async Task GetTemplateAsync_Options_ReturnsTheTwoSheets()
        {
            _repository.Options = new FamilyImportOptionsResult { Ethnicities = [new LookupResult { Id = 1, Name = "Caucasian" }] };

            var result = await Service().GetTemplateAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            using var workbook = Workbook.Open(new MemoryStream(file.Content));
            Assert.Equal(FamilyImportTemplate.FamilyRef, workbook.Worksheets[FamilyImportTemplate.FamilySheetName].Cells[1, 1].Value);
            Assert.Equal(FamilyImportTemplate.FamilyRef, workbook.Worksheets[FamilyImportTemplate.MemberSheetName].Cells[1, 1].Value);
        }

        [Fact]
        public async Task GetTemplateAsync_NoUserOrThrows_IsRefused()
        {
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).GetTemplateAsync()).StatusCode);
            Assert.Equal(0, _repository.Calls);
            _repository.Throws = true;
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().GetTemplateAsync()).StatusCode);
        }

        [Fact]
        public async Task GetSummaryAsync_PendingOrNot_ReturnsSuccess()
        {
            Assert.Same(_repository.Summary, (await Service().GetSummaryAsync()).ResultData);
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
        public async Task GetFamilyRowsAsync_Rows_DescribeEveryErrorBit()
        {
            var family = new FamilyImportFamilyRowResult { RowNo = 2, ErrorFlags = (long)(FamilyImportErrors.FamilyRefRepeated | FamilyImportErrors.MemberHasError) };
            _repository.Families = new PagedResult<FamilyImportFamilyRowResult> { Items = [family], TotalCount = 1 };

            var result = await Service().GetFamilyRowsAsync(new ImportRowQueryDTO());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal([ParishMessages.ImportFamilyRefRepeated, ParishMessages.ImportMemberHasError], family.Errors);
        }

        [Fact]
        public async Task GetMemberRowsAsync_Rows_DescribeEveryErrorBit()
        {
            var member = new FamilyImportMemberRowResult { RowNo = 3, ErrorFlags = (long)(MemberImportErrors.FamilyRefUnknown | MemberImportErrors.YesNoInvalid | MemberImportErrors.FamilyHasError) };
            _repository.Members = new PagedResult<FamilyImportMemberRowResult> { Items = [member], TotalCount = 1 };

            var result = await Service().GetMemberRowsAsync(new ImportRowQueryDTO());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal([ParishMessages.ImportFamilyRefUnknown, ParishMessages.ImportYesNoInvalid, ParishMessages.ImportFamilyHasError], member.Errors);
        }

        [Fact]
        public async Task GetRowsAsync_NullQuery_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetFamilyRowsAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetMemberRowsAsync(null!));
        }

        [Fact]
        public async Task GetRowsAsync_NoUserOrThrows_IsRefused()
        {
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).GetFamilyRowsAsync(new ImportRowQueryDTO())).StatusCode);
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).GetMemberRowsAsync(new ImportRowQueryDTO())).StatusCode);
            _repository.Throws = true;
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().GetFamilyRowsAsync(new ImportRowQueryDTO())).StatusCode);
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().GetMemberRowsAsync(new ImportRowQueryDTO())).StatusCode);
        }

        [Fact]
        public async Task UploadAsync_FilledTemplate_StagesBothSheets()
        {
            var result = await Service().UploadAsync(ImportWorkbooks.Upload(OneFamily(), "families.xlsx"));

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ParishMessages.ImportUploaded, result.StatusMessage);
            Assert.Equal("families.xlsx", _repository.StagedFileName);
            var family = Assert.Single(_repository.StagedFamilies);
            Assert.Equal("F1", family.FamilyRef);
            Assert.Equal("Good", family.Name);
            Assert.Equal(2, _repository.StagedMembers.Count);
            Assert.Equal("Yes", _repository.StagedMembers[0].IsHead);
            Assert.Equal("1970-03-04", _repository.StagedMembers[0].DateOfBirth);
            Assert.Equal(" Secret#1 ", _repository.StagedMembers[0].Password);
            Assert.Equal(3, _repository.StagedMembers[1].RowNo);
            Assert.Equal("Gus", _repository.StagedMembers[1].FirstName);
        }

        [Fact]
        public async Task UploadAsync_NoFamilyRow_ReturnsNoRows()
        {
            byte[] file = ImportWorkbooks.Fill(Template(), FamilyImportTemplate.MemberSheetName, [(2, MemberColumn(FamilyImportTemplate.FirstName), "Only")]);

            var result = await Service().UploadAsync(ImportWorkbooks.Upload(file, "families.xlsx"));

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(ParishMessages.ImportNoRows, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task UploadAsync_MoreFamiliesThanTheLimit_ReturnsTooManyFamilies()
        {
            int column = FamilyColumn(FamilyImportTemplate.FamilyRef);
            byte[] file = ImportWorkbooks.Fill(Template(), FamilyImportTemplate.FamilySheetName, Enumerable.Range(2, ImportLimits.FamilyMaxRows + 1).Select(row => (row, column, (object)"F")));

            var result = await Service().UploadAsync(ImportWorkbooks.Upload(file, "families.xlsx"));

            Assert.Equal(ParishMessages.ImportTooManyFamilyRows, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task UploadAsync_MoreMembersThanTheLimit_ReturnsTooManyMembers()
        {
            int column = MemberColumn(FamilyImportTemplate.FamilyRef);
            byte[] file = ImportWorkbooks.Fill(Template(), FamilyImportTemplate.FamilySheetName, [(2, FamilyColumn(FamilyImportTemplate.FamilyRef), "F1")]);
            file = ImportWorkbooks.Fill(file, FamilyImportTemplate.MemberSheetName, Enumerable.Range(2, ImportLimits.MemberMaxRows + 1).Select(row => (row, column, (object)"F1")));

            var result = await Service().UploadAsync(ImportWorkbooks.Upload(file, "families.xlsx"));

            Assert.Equal(ParishMessages.ImportTooManyMemberRows, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task UploadAsync_StaffTemplate_ReturnsTemplateMismatch()
        {
            var result = await Service().UploadAsync(ImportWorkbooks.Upload(ExcelWorkbookHelper.BuildTemplate(StaffImportTemplate.Sheets()), "staff.xlsx"));

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(ParishMessages.ImportTemplateMismatch, result.StatusMessage);
        }

        [Fact]
        public async Task UploadAsync_NotAWorkbookOrNoFile_IsRefused()
        {
            Assert.Equal(ParishMessages.ImportFileUnreadable, (await Service().UploadAsync(ImportWorkbooks.Upload([1, 2, 3], "families.xlsx"))).StatusMessage);
            Assert.Equal(ErrorCodes.BadRequest, (await Service().UploadAsync(new ImportFileDTO())).StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task UploadAsync_ParishGone_ReturnsNotFound()
        {
            _repository.Summary = new FamilyImportSummaryResult();

            var result = await Service().UploadAsync(ImportWorkbooks.Upload(OneFamily(), "families.xlsx"));

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
        }

        [Fact]
        public async Task UploadAsync_NoUserOrThrows_IsRefused()
        {
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).UploadAsync(ImportWorkbooks.Upload(OneFamily(), "f.xlsx"))).StatusCode);
            _repository.Throws = true;
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().UploadAsync(ImportWorkbooks.Upload(OneFamily(), "f.xlsx"))).StatusCode);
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
        public async Task ConfirmAsync_Outcome_MapsToStatusAndMessage(int outcome, int statusCode, string message)
        {
            _repository.Commit = new FamilyImportCommitResult { Result = outcome };

            var result = await Service().ConfirmAsync(new ImportConfirmDTO { BatchId = 9 });

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal(9, _repository.ConfirmedBatchId);
        }

        [Fact]
        public async Task ConfirmAsync_NoUserOrThrows_IsRefused()
        {
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).ConfirmAsync(new ImportConfirmDTO { BatchId = 9 })).StatusCode);
            _repository.Throws = true;
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().ConfirmAsync(new ImportConfirmDTO { BatchId = 9 })).StatusCode);
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().ConfirmAsync(null!));
        }

        [Fact]
        public async Task DiscardAsync_Outcomes_MapToStatus()
        {
            Assert.Equal(ErrorCodes.Success, (await Service().DiscardAsync()).StatusCode);
            _repository.Discarded = 0;
            Assert.Equal(ErrorCodes.NotFound, (await Service().DiscardAsync()).StatusCode);
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).DiscardAsync()).StatusCode);
            _repository.Throws = true;
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().DiscardAsync()).StatusCode);
        }
    }
}
