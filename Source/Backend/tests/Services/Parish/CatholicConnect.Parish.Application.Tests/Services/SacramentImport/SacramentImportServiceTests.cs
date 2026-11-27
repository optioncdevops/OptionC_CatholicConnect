namespace CatholicConnect.Parish.Application.Tests.Services.SacramentImport
{
    /// <summary>
    /// Tests for <see cref="SacramentImportService"/> and <see cref="SacramentImportTemplates"/>: the template of each register, the summary, the rows with the
    /// register's messages, every refusal of an upload (no file, not a workbook, not the template, no row, too many rows, the parish gone), the staged rows of each
    /// register, every confirm outcome, the discard, the unauthenticated refusal and the exception path.
    /// </summary>
    public class SacramentImportServiceTests
    {
        private readonly FakeSacramentImportRepository _repository = new();

        private SacramentImportService Service(UserContextData? user = null)
        {
            return new SacramentImportService(_repository, user ?? TestUsers.SignedIn(), NullLogger<SacramentImportService>.Instance);
        }

        private static byte[] Template(SacramentImportDefinition definition)
        {
            return ExcelWorkbookHelper.BuildTemplate(SacramentImportTemplates.Sheets(definition));
        }

        private static int Column(SacramentImportDefinition definition, string header)
        {
            return ImportWorkbooks.Column(SacramentImportTemplates.Sheets(definition)[0], header);
        }

        [Theory]
        [InlineData(SacramentImportKind.Baptism, "Baptism", "Baptism Name *")]
        [InlineData(SacramentImportKind.Eucharist, "Holy Eucharist", "Date Of Reconciliation")]
        [InlineData(SacramentImportKind.Confirmation, "Confirmation", "Sponsor Name")]
        [InlineData(SacramentImportKind.Matrimony, "Matrimony", "Bride Member Id")]
        public async Task GetTemplateAsync_EachRegister_ReturnsItsSheet(SacramentImportKind kind, string sheetName, string header)
        {
            var definition = SacramentImportTemplates.For(kind);

            var result = await Service().GetTemplateAsync(kind);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal(ExcelWorkbookHelper.ContentType, file.ContentType);
            using var workbook = Workbook.Open(new MemoryStream(file.Content));
            Assert.Equal(header, workbook.Worksheets[sheetName].Cells[1, Column(definition, header)].Value);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetTemplateAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetTemplateAsync(SacramentImportKind.Baptism);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public void For_UnknownKind_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => SacramentImportTemplates.For((SacramentImportKind)9));
        }

        [Fact]
        public async Task GetSummaryAsync_Pending_ReturnsTheSummaryOfTheKind()
        {
            var result = await Service().GetSummaryAsync(SacramentImportKind.Confirmation);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Summary, result.ResultData);
            Assert.Equal(SacramentImportKind.Confirmation, _repository.Kind);
        }

        [Fact]
        public async Task GetSummaryAsync_NoUserOrThrows_IsRefused()
        {
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).GetSummaryAsync(SacramentImportKind.Baptism)).StatusCode);
            _repository.Throws = true;
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().GetSummaryAsync(SacramentImportKind.Baptism)).StatusCode);
        }

        [Theory]
        [InlineData(SacramentImportKind.Baptism, ParishMessages.BaptismCodeExists, ParishMessages.FirstNameRequired)]
        [InlineData(SacramentImportKind.Eucharist, ParishMessages.EucharistCodeExists, ParishMessages.FirstNameRequired)]
        [InlineData(SacramentImportKind.Confirmation, ParishMessages.ConfirmationCodeExists, ParishMessages.FirstNameRequired)]
        [InlineData(SacramentImportKind.Matrimony, ParishMessages.MatrimonyCodeExists, ParishMessages.GroomFirstNameRequired)]
        public async Task GetRowsAsync_Rows_UseTheRegisterMessages(SacramentImportKind kind, string codeExists, string firstNameRequired)
        {
            _repository.Page = new PagedResult<SacramentImportRowResult>
            {
                Items = [new SacramentImportRowResult { RowNo = 2, ErrorFlags = (long)(SacramentImportErrors.CodeExists | SacramentImportErrors.FirstNameRequired | SacramentImportErrors.TextTooLong) }],
                TotalCount = 1
            };

            var result = await Service().GetRowsAsync(kind, new ImportRowQueryDTO());

            var page = Assert.IsType<PagedResult<SacramentImportRowResult>>(result.ResultData);
            Assert.Equal([codeExists, firstNameRequired, ParishMessages.ImportTextTooLong], page.Items[0].Errors);
        }

        [Fact]
        public void Messages_EveryErrorBitHasAMessageInEveryRegister()
        {
            long[] bits = [.. Enum.GetValues<SacramentImportErrors>().Where(bit => bit != SacramentImportErrors.None).Select(bit => (long)bit)];
            foreach (var kind in Enum.GetValues<SacramentImportKind>())
            {
                var errors = SacramentImportTemplates.For(kind).Errors;
                Assert.Equal(bits, errors.Select(pair => (long)pair.Key));
                Assert.All(errors, pair => Assert.False(string.IsNullOrWhiteSpace(pair.Value)));
            }
        }

        [Theory]
        [InlineData(SacramentImportKind.Baptism)]
        [InlineData(SacramentImportKind.Eucharist)]
        [InlineData(SacramentImportKind.Confirmation)]
        [InlineData(SacramentImportKind.Matrimony)]
        public async Task GetSummaryAsync_Parishioner_ReturnsForbiddenWithoutReadingData(SacramentImportKind kind)
        {
            var user = TestUsers.SignedIn();
            user.RoleId = ParishRoleIds.Member;

            var result = await Service(user).GetSummaryAsync(kind);

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Null(result.ResultData);
            Assert.Equal(0, _repository.Calls);
        }

        [Theory]
        [InlineData(SacramentImportKind.Baptism)]
        [InlineData(SacramentImportKind.Eucharist)]
        [InlineData(SacramentImportKind.Confirmation)]
        [InlineData(SacramentImportKind.Matrimony)]
        public async Task GetRowsAsync_Parishioner_ReturnsForbiddenWithoutReadingData(SacramentImportKind kind)
        {
            var user = TestUsers.SignedIn();
            user.RoleId = ParishRoleIds.Member;

            var result = await Service(user).GetRowsAsync(kind, new ImportRowQueryDTO());

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Null(result.ResultData);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetTemplateAsync_Parishioner_StillDownloads()
        {
            var user = TestUsers.SignedIn();
            user.RoleId = ParishRoleIds.Member;

            var result = await Service(user).GetTemplateAsync(SacramentImportKind.Baptism);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
        }

        [Fact]
        public async Task GetRowsAsync_NullQuery_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetRowsAsync(SacramentImportKind.Baptism, null!));
        }

        [Fact]
        public async Task GetRowsAsync_NoUserOrThrows_IsRefused()
        {
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).GetRowsAsync(SacramentImportKind.Baptism, new ImportRowQueryDTO())).StatusCode);
            _repository.Throws = true;
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().GetRowsAsync(SacramentImportKind.Baptism, new ImportRowQueryDTO())).StatusCode);
        }

        [Fact]
        public async Task UploadAsync_FilledBaptismTemplate_StagesTheRowsAsText()
        {
            var definition = SacramentImportTemplates.Baptism;
            byte[] file = ImportWorkbooks.Fill(Template(definition), SacramentImportTemplates.BaptismSheet,
            [
                (2, Column(definition, SacramentImportTemplates.MemberCode), "M-7"),
                (2, Column(definition, SacramentImportTemplates.FirstName), "  Anna "),
                (2, Column(definition, "Gender *"), "Female"),
                (2, Column(definition, "Date Of Baptism *"), new DateTime(2010, 6, 1, 0, 0, 0, DateTimeKind.Unspecified)),
                (2, Column(definition, "God Mother Name"), "Mary"),
                (4, Column(definition, SacramentImportTemplates.LastName), "Second")
            ]);

            var result = await Service().UploadAsync(SacramentImportKind.Baptism, ImportWorkbooks.Upload(file, "baptism.xlsx"));

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ParishMessages.ImportUploaded, result.StatusMessage);
            Assert.Equal(SacramentImportKind.Baptism, _repository.Kind);
            Assert.Equal("baptism.xlsx", _repository.StagedFileName);
            Assert.Equal(2, _repository.StagedRows.Count);
            var first = _repository.StagedRows[0];
            Assert.Equal(2, first.RowNo);
            Assert.Equal("M-7", first.MemberCode);
            Assert.Equal("Anna", first.FirstName);
            Assert.Equal("Female", first.Gender);
            Assert.Equal("2010-06-01", first.SacramentDate);
            Assert.Equal("Mary", first.SecondPerson);
            Assert.Equal("Second", _repository.StagedRows[1].LastName);
        }

        [Fact]
        public async Task UploadAsync_FilledMatrimonyTemplate_PutsTheBrideInTheSpouseColumns()
        {
            var definition = SacramentImportTemplates.Matrimony;
            byte[] file = ImportWorkbooks.Fill(Template(definition), SacramentImportTemplates.MatrimonySheet,
            [
                (2, Column(definition, "Groom First Name *"), "Paul"),
                (2, Column(definition, "Bride Member Id"), "M-9"),
                (2, Column(definition, "Bride First Name *"), "Anna"),
                (2, Column(definition, "Witness 2 *"), "Tom")
            ]);

            await Service().UploadAsync(SacramentImportKind.Matrimony, ImportWorkbooks.Upload(file, "matrimony.xlsx"));

            var row = Assert.Single(_repository.StagedRows);
            Assert.Equal("Paul", row.FirstName);
            Assert.Equal("M-9", row.SpouseMemberCode);
            Assert.Equal("Anna", row.SpouseFirstName);
            Assert.Equal("Tom", row.SecondPerson);
        }

        [Fact]
        public async Task UploadAsync_FilledEucharistAndConfirmationTemplates_MapTheirOwnColumns()
        {
            var eucharist = SacramentImportTemplates.Eucharist;
            byte[] file = ImportWorkbooks.Fill(Template(eucharist), SacramentImportTemplates.EucharistSheet, [(2, Column(eucharist, "Date Of Reconciliation"), "2020-04-01")]);
            await Service().UploadAsync(SacramentImportKind.Eucharist, ImportWorkbooks.Upload(file, "e.xlsx"));
            Assert.Equal("2020-04-01", Assert.Single(_repository.StagedRows).OtherDate);

            var confirmation = SacramentImportTemplates.Confirmation;
            file = ImportWorkbooks.Fill(Template(confirmation), SacramentImportTemplates.ConfirmationSheet, [(2, Column(confirmation, "Confirmation Name"), "Teresa"), (2, Column(confirmation, "Sponsor Name"), "Ann")]);
            await Service().UploadAsync(SacramentImportKind.Confirmation, ImportWorkbooks.Upload(file, "c.xlsx"));
            var row = Assert.Single(_repository.StagedRows);
            Assert.Equal("Teresa", row.ChristianName);
            Assert.Equal("Ann", row.FirstPerson);
        }

        [Fact]
        public async Task UploadAsync_PathInTheFileName_KeepsTheNameOnly()
        {
            var definition = SacramentImportTemplates.Baptism;
            byte[] file = ImportWorkbooks.Fill(Template(definition), SacramentImportTemplates.BaptismSheet, [(2, Column(definition, SacramentImportTemplates.FirstName), "Anna")]);

            await Service().UploadAsync(SacramentImportKind.Baptism, ImportWorkbooks.Upload(file, @"C:\Users\someone\baptism.xlsx"));

            Assert.Equal("baptism.xlsx", _repository.StagedFileName);
        }

        [Fact]
        public async Task UploadAsync_NoFile_ReturnsBadRequest()
        {
            var result = await Service().UploadAsync(SacramentImportKind.Baptism, new ImportFileDTO());

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(ParishMessages.ImportFileRequired, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task UploadAsync_NotAWorkbook_ReturnsUnprocessableEntity()
        {
            var result = await Service().UploadAsync(SacramentImportKind.Baptism, ImportWorkbooks.Upload([1, 2, 3, 4], "baptism.xlsx"));

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(ParishMessages.ImportFileUnreadable, result.StatusMessage);
        }

        [Fact]
        public async Task UploadAsync_AnotherRegisterTemplate_ReturnsTemplateMismatch()
        {
            var result = await Service().UploadAsync(SacramentImportKind.Eucharist, ImportWorkbooks.Upload(Template(SacramentImportTemplates.Baptism), "baptism.xlsx"));

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(ParishMessages.ImportTemplateMismatch, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task UploadAsync_EmptyTemplate_ReturnsNoRows()
        {
            var result = await Service().UploadAsync(SacramentImportKind.Confirmation, ImportWorkbooks.Upload(Template(SacramentImportTemplates.Confirmation), "c.xlsx"));

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(ParishMessages.ImportNoRows, result.StatusMessage);
        }

        [Fact]
        public async Task UploadAsync_MoreRowsThanTheLimit_ReturnsTooManyRows()
        {
            var definition = SacramentImportTemplates.Matrimony;
            int column = Column(definition, "Groom First Name *");
            byte[] file = ImportWorkbooks.Fill(Template(definition), SacramentImportTemplates.MatrimonySheet, Enumerable.Range(2, ImportLimits.SacramentMaxRows + 1).Select(row => (row, column, (object)"Name")));

            var result = await Service().UploadAsync(SacramentImportKind.Matrimony, ImportWorkbooks.Upload(file, "m.xlsx"));

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(ParishMessages.ImportTooManySacramentRows, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task UploadAsync_ParishGone_ReturnsNotFound()
        {
            _repository.Summary = new SacramentImportSummaryResult();
            var definition = SacramentImportTemplates.Baptism;
            byte[] file = ImportWorkbooks.Fill(Template(definition), SacramentImportTemplates.BaptismSheet, [(2, Column(definition, SacramentImportTemplates.FirstName), "Anna")]);

            var result = await Service().UploadAsync(SacramentImportKind.Baptism, ImportWorkbooks.Upload(file, "b.xlsx"));

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task UploadAsync_NoUserOrThrows_IsRefused()
        {
            var definition = SacramentImportTemplates.Baptism;
            byte[] file = ImportWorkbooks.Fill(Template(definition), SacramentImportTemplates.BaptismSheet, [(2, Column(definition, SacramentImportTemplates.FirstName), "Anna")]);
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).UploadAsync(SacramentImportKind.Baptism, ImportWorkbooks.Upload(file, "b.xlsx"))).StatusCode);
            Assert.Equal(0, _repository.Calls);
            _repository.Throws = true;
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().UploadAsync(SacramentImportKind.Baptism, ImportWorkbooks.Upload(file, "b.xlsx"))).StatusCode);
        }

        [Fact]
        public async Task UploadAsync_NullInput_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().UploadAsync(SacramentImportKind.Baptism, null!));
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, ParishMessages.ImportConfirmed)]
        [InlineData(0, ErrorCodes.Conflict, ParishMessages.ImportNotPending)]
        [InlineData(-1, ErrorCodes.UnprocessableEntity, ParishMessages.ImportNothingValid)]
        [InlineData(-50, ErrorCodes.InternalServerError, ErrorMessages.InternalServerError)]
        public async Task ConfirmAsync_Outcome_MapsToStatusAndMessage(int outcome, int statusCode, string message)
        {
            _repository.Commit = new SacramentImportCommitResult { Result = outcome, Imported = 2, Skipped = 1 };

            var result = await Service().ConfirmAsync(SacramentImportKind.Matrimony, new ImportConfirmDTO { BatchId = 7 });

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Same(_repository.Commit, result.ResultData);
            Assert.Equal(7, _repository.ConfirmedBatchId);
            Assert.Equal(SacramentImportKind.Matrimony, _repository.Kind);
        }

        [Fact]
        public async Task ConfirmAsync_NoUserOrThrows_IsRefused()
        {
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).ConfirmAsync(SacramentImportKind.Baptism, new ImportConfirmDTO { BatchId = 7 })).StatusCode);
            Assert.Equal(0, _repository.Calls);
            _repository.Throws = true;
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().ConfirmAsync(SacramentImportKind.Baptism, new ImportConfirmDTO { BatchId = 7 })).StatusCode);
        }

        [Fact]
        public async Task ConfirmAsync_NullInput_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().ConfirmAsync(SacramentImportKind.Baptism, null!));
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, ErrorMessages.DeleteSuccess)]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        public async Task DiscardAsync_Outcome_MapsToStatusAndMessage(int discarded, int statusCode, string message)
        {
            _repository.Discarded = discarded;

            var result = await Service().DiscardAsync(SacramentImportKind.Eucharist);

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal(SacramentImportKind.Eucharist, _repository.Kind);
        }

        [Fact]
        public async Task DiscardAsync_NoUserOrThrows_IsRefused()
        {
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).DiscardAsync(SacramentImportKind.Baptism)).StatusCode);
            _repository.Throws = true;
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().DiscardAsync(SacramentImportKind.Baptism)).StatusCode);
        }
    }
}
