namespace CatholicConnect.Donor.Application.Tests.Services.DonorImport
{
    /// <summary>
    /// Tests for <see cref="DonorImportService"/> with real .xlsx workbooks (BSoft.XlsxForge through ExcelWorkbookService): the template, the
    /// header match, real Excel dates and MM/dd/yyyy text, the gender forms, phone digits, an unknown state, an e-mail repeated in the file,
    /// the 2,000-row and 2 MB limits, empty rows skipped, the e-mail statuses, Commit validating again (422 and nothing saved), the revert.
    /// </summary>
    public class DonorImportServiceTests
    {
        private readonly FakeDonorImportRepository _repository = new();
        private readonly FakeLookupRepository _lookup = new() { Rows = [new LookupResult { Id = 33, Name = "New York", Code = "NY" }, new LookupResult { Id = 5, Name = "California", Code = "CA" }] };

        private DonorImportService Service()
        {
            return new DonorImportService(_repository, _lookup, new ExcelWorkbookService(), new UserContextData { UserId = 7, OrganizationId = 1047, RoleId = (int)DonorRole.Admin }, NullLogger<DonorImportService>.Instance);
        }

        private async Task<ResultArgs> Validate(params object?[][] rows)
        {
            return await Service().ValidateAsync(new DonorImportFileDTO { File = ImportWorkbooks.File(ImportWorkbooks.Build(rows)) });
        }

        private static DonorImportValidationResult Preview(ResultArgs result)
        {
            return Assert.IsType<DonorImportValidationResult>(result.ResultData);
        }

        private static DonorImportRowDTO TextRow(string email = "jane.doe@e2e.catholicconnect.local")
        {
            return new DonorImportRowDTO { FirstName = "Jane", LastName = "Doe", Gender = "F", Email = email, DateOfBirth = "01/02/1990", PhoneNumber = "5551234567" };
        }

        [Fact]
        public async Task GetTemplateAsync_ReturnsAWorkbookWithThe20HeadersAndTheCountries()
        {
            var result = await Service().GetTemplateAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal("DonorImport.xlsx", file.FileName);
            Assert.Equal(DonorImportLimits.ContentType, file.ContentType);
            var sheet = new ExcelWorkbookService().ReadFirstSheet(new MemoryStream(file.Content), 2, 20);
            Assert.Equal(DonorImportLimits.Headers, sheet.Rows[0]);
            Assert.Equal(20, DonorImportLimits.Headers.Count);
            Assert.Equal("Physical Country (see Countries sheet)", DonorImportLimits.Headers[12]);
            using var workbook = BSoft.XlsxForge.WorkbookObjectModel.Workbook.Open(new MemoryStream(file.Content));
            var countries = workbook.Worksheets[2];
            Assert.Equal(DonorImportLimits.CountriesSheetName, countries.Name);
            Assert.Equal(DonorImportLimits.CountriesHeader, countries.Cells[1, 1].Value?.ToString());
            Assert.Equal("New York", countries.Cells[2, 1].Value?.ToString());
            Assert.Equal("California", countries.Cells[3, 1].Value?.ToString());
        }

        [Fact]
        public async Task GetTemplateAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _lookup.Throws = true;

            var result = await Service().GetTemplateAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Theory]
        [InlineData("new york", "New York")]
        [InlineData("CA", "California")]
        public async Task Validate_CountryByNameOrCode_IsNormalisedAndSaved(string text, string expected)
        {
            object?[] row = ImportWorkbooks.Row();
            row[12] = text;

            var result = await Validate(ImportWorkbooks.Header, row);

            var preview = Assert.Single(Preview(result).Rows);
            Assert.Empty(preview.Errors);
            Assert.Equal(expected, preview.PhysicalCountry);
        }

        [Fact]
        public async Task Validate_UnknownCountry_IsARowError()
        {
            object?[] row = ImportWorkbooks.Row();
            row[12] = "Atlantis";

            var result = await Validate(ImportWorkbooks.Header, row);

            var error = Assert.Single(Assert.Single(Preview(result).Rows).Errors);
            Assert.Equal("physicalCountry", error.Field);
            Assert.Equal(DonorMessages.ImportCountryInvalid, error.Message);
        }

        [Fact]
        public async Task Validate_ValidRow_IsNormalisedAndNew()
        {
            var result = await Validate(ImportWorkbooks.Header, ImportWorkbooks.Row());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(DonorMessages.ImportValidated, result.StatusMessage);
            var row = Assert.Single(Preview(result).Rows);
            Assert.Empty(row.Errors);
            Assert.Equal(2, row.RowNumber);
            Assert.Equal("5551234567", row.PhoneNumber);
            Assert.Equal("NY", row.PhysicalState);
            Assert.Equal("01/02/1990", row.DateOfBirth);
            Assert.Equal("New", row.EmailStatus);
            Assert.Equal(1, Preview(result).ValidCount);
        }

        [Fact]
        public async Task Validate_HeadersInAnotherCaseAndSpacing_AreAccepted()
        {
            object?[] header = [.. DonorImportLimits.Headers.Select(text => "  " + text.ToUpperInvariant().Replace(" ", "  ", StringComparison.Ordinal))];

            var result = await Validate(header, ImportWorkbooks.Row());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
        }

        [Theory]
        [InlineData(0, "First Name")]
        [InlineData(2, "Gender * (M/F)")]
        [InlineData(18, "")]
        public async Task Validate_WrongHeader_IsBadRequest(int column, string text)
        {
            object?[] header = ImportWorkbooks.Header;
            header[column] = text;

            var result = await Validate(header, ImportWorkbooks.Row());

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(DonorMessages.ImportHeadersInvalid, result.StatusMessage);
        }

        [Fact]
        public async Task Validate_RealExcelDateAndTextDate_AreBothRead()
        {
            object?[] row = ImportWorkbooks.Row();
            row[4] = new DateTime(1985, 12, 31);
            row[6] = "3/4/2020";

            var result = await Validate(ImportWorkbooks.Header, row);

            var preview = Assert.Single(Preview(result).Rows);
            Assert.Empty(preview.Errors);
            Assert.Equal("12/31/1985", preview.DateOfBirth);
            Assert.Equal("03/04/2020", preview.JoinDate);
        }

        [Theory]
        [InlineData("31/12/1985")]
        [InlineData("1985.12.31")]
        [InlineData("01/01/1800")]
        public async Task Validate_UnreadableDate_IsARowError(string text)
        {
            object?[] row = ImportWorkbooks.Row();
            row[4] = text;

            var result = await Validate(ImportWorkbooks.Header, row);

            var error = Assert.Single(Assert.Single(Preview(result).Rows).Errors);
            Assert.Equal("dateOfBirth", error.Field);
            Assert.Equal(DonorMessages.ImportDateInvalid, error.Message);
        }

        [Fact]
        public async Task Validate_DateOfBirthInTheFuture_IsARowError()
        {
            object?[] row = ImportWorkbooks.Row();
            row[4] = DateTime.Today.AddDays(1).ToString("MM/dd/yyyy", CultureInfo.InvariantCulture);

            var result = await Validate(ImportWorkbooks.Header, row);

            Assert.Equal(DonorMessages.DateOfBirthInFuture, Assert.Single(Assert.Single(Preview(result).Rows).Errors).Message);
        }

        [Theory]
        [InlineData("M", "M")]
        [InlineData("male", "M")]
        [InlineData("1", "M")]
        [InlineData("F", "F")]
        [InlineData("Female", "F")]
        [InlineData("2", "F")]
        [InlineData("o", "O")]
        [InlineData("Other", "O")]
        [InlineData("Others", "O")]
        [InlineData("3", "O")]
        public async Task Validate_GenderForms_AreRead(string text, string expected)
        {
            object?[] row = ImportWorkbooks.Row();
            row[2] = text;

            var result = await Validate(ImportWorkbooks.Header, row);

            var preview = Assert.Single(Preview(result).Rows);
            Assert.Empty(preview.Errors);
            Assert.Equal(expected, preview.Gender);
        }

        [Theory]
        [InlineData("", "Gender Is Required.")]
        [InlineData("X", "Gender Must Be M, F Or O.")]
        public async Task Validate_GenderMissingOrUnknown_IsARowError(string text, string message)
        {
            object?[] row = ImportWorkbooks.Row();
            row[2] = text;

            var result = await Validate(ImportWorkbooks.Header, row);

            var error = Assert.Single(Assert.Single(Preview(result).Rows).Errors);
            Assert.Equal("gender", error.Field);
            Assert.Equal(message, error.Message);
        }

        [Fact]
        public async Task Validate_PhoneNumbers_AreReducedToDigits()
        {
            object?[] row = ImportWorkbooks.Row();
            row[5] = "555.123.4567";
            row[13] = "(555) 222-3333";
            row[14] = "555 444";

            var result = await Validate(ImportWorkbooks.Header, row);

            var preview = Assert.Single(Preview(result).Rows);
            Assert.Equal("5551234567", preview.PhoneNumber);
            Assert.Equal("5552223333", preview.HomeNumber);
            var error = Assert.Single(preview.Errors);
            Assert.Equal("workNumber", error.Field);
            Assert.Equal(DonorMessages.WorkNumberInvalid, error.Message);
        }

        [Fact]
        public async Task Validate_UnknownState_IsARowError()
        {
            object?[] row = ImportWorkbooks.Row();
            row[10] = "ZZ";

            var result = await Validate(ImportWorkbooks.Header, row);

            var error = Assert.Single(Assert.Single(Preview(result).Rows).Errors);
            Assert.Equal("physicalState", error.Field);
            Assert.Equal(DonorMessages.ImportStateInvalid, error.Message);
        }

        [Fact]
        public async Task Validate_RequiredFieldsMissing_AreRowErrors()
        {
            object?[] row = [.. Enumerable.Repeat<object?>("", 20)];
            row[7] = "1 Main St";

            var result = await Validate(ImportWorkbooks.Header, row);

            var fields = Assert.Single(Preview(result).Rows).Errors.Select(error => error.Field).ToList();
            Assert.Equal(["firstName", "lastName", "gender", "email", "dateOfBirth", "phoneNumber"], fields);
            Assert.Equal(DonorMessages.ImportValidatedWithErrors, result.StatusMessage);
        }

        [Fact]
        public async Task Validate_LongTextIsNotTruncatedButRefused()
        {
            object?[] row = ImportWorkbooks.Row();
            row[15] = new string('a', 201);

            var result = await Validate(ImportWorkbooks.Header, row);

            var preview = Assert.Single(Preview(result).Rows);
            Assert.Equal(201, preview.EducationLevel!.Length);
            Assert.Equal(DonorMessages.EducationLevelTooLong, Assert.Single(preview.Errors).Message);
        }

        [Fact]
        public async Task Validate_EmailRepeatedInTheFile_IsAnErrorOnTheLaterRow()
        {
            var result = await Validate(ImportWorkbooks.Header, ImportWorkbooks.Row("same@e2e.catholicconnect.local"), ImportWorkbooks.Row("SAME@e2e.catholicconnect.local"));

            var rows = Preview(result).Rows;
            Assert.Empty(rows[0].Errors);
            Assert.Equal("This Email Is Already In Row 2.", Assert.Single(rows[1].Errors).Message);
            Assert.Equal(["same@e2e.catholicconnect.local"], _repository.CheckedEmails);
        }

        [Fact]
        public async Task Validate_EmptyRows_AreSkipped()
        {
            object?[] empty = [.. Enumerable.Repeat<object?>("", 20)];
            object?[] spaces = [.. Enumerable.Repeat<object?>("   ", 20)];

            var result = await Validate(ImportWorkbooks.Header, empty, ImportWorkbooks.Row("a@e2e.catholicconnect.local"), spaces, ImportWorkbooks.Row("b@e2e.catholicconnect.local"));

            var rows = Preview(result).Rows;
            Assert.Equal([3, 5], rows.Select(row => row.RowNumber));
        }

        [Fact]
        public async Task Validate_OnlyAHeader_IsBadRequest()
        {
            var result = await Validate(ImportWorkbooks.Header);

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(DonorMessages.ImportNoRows, result.StatusMessage);
        }

        [Fact]
        public async Task Validate_2000Rows_AreAccepted_2001AreRefused()
        {
            var rows = new List<object?[]> { ImportWorkbooks.Header };
            rows.AddRange(Enumerable.Range(1, 2000).Select(index => ImportWorkbooks.Row($"d{index}@e2e.catholicconnect.local")));

            var accepted = await Validate([.. rows]);
            rows.Add(ImportWorkbooks.Row("d2001@e2e.catholicconnect.local"));
            var refused = await Validate([.. rows]);

            Assert.Equal(ErrorCodes.Success, accepted.StatusCode);
            Assert.Equal(2000, Preview(accepted).ValidCount);
            Assert.Equal(ErrorCodes.BadRequest, refused.StatusCode);
            Assert.Equal(DonorMessages.ImportTooManyRows, refused.StatusMessage);
        }

        [Fact]
        public async Task Validate_FileOver2MB_IsBadRequest()
        {
            var file = ImportWorkbooks.File(new byte[DonorImportLimits.MaxFileBytes + 1]);

            var result = await Service().ValidateAsync(new DonorImportFileDTO { File = file });

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(DonorMessages.ImportFileTooLarge, result.StatusMessage);
        }

        [Theory]
        [InlineData("donors.csv", false, "Upload An Excel Workbook (.xlsx).")]
        [InlineData("donors.xlsx", false, "Upload An Excel Workbook (.xlsx).")]
        [InlineData("donors.xlsx", true, "The Workbook Cannot Be Read.")]
        public async Task Validate_NotAWorkbook_IsBadRequest(string name, bool zipSignature, string message)
        {
            byte[] content = zipSignature ? [0x50, 0x4B, 1, 2, 3, 4] : Encoding.UTF8.GetBytes("a,b,c");

            var result = await Service().ValidateAsync(new DonorImportFileDTO { File = ImportWorkbooks.File(content, name) });

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task Validate_NoFile_IsBadRequest()
        {
            var result = await Service().ValidateAsync(new DonorImportFileDTO());

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(DonorMessages.ImportFileRequired, result.StatusMessage);
        }

        [Theory]
        [InlineData(DonorImportEmailStatus.Member, "Member")]
        [InlineData(DonorImportEmailStatus.Existing, "Existing")]
        [InlineData(DonorImportEmailStatus.Deleted, "Deleted")]
        public async Task Validate_EmailStatus_IsShownWithoutError(DonorImportEmailStatus status, string expected)
        {
            _repository.Statuses["jane.doe@e2e.catholicconnect.local"] = (int)status;

            var result = await Validate(ImportWorkbooks.Header, ImportWorkbooks.Row());

            var row = Assert.Single(Preview(result).Rows);
            Assert.Equal(expected, row.EmailStatus);
            Assert.Empty(row.Errors);
        }

        [Fact]
        public async Task Validate_UnavailableAccount_IsARowError()
        {
            _repository.Statuses["jane.doe@e2e.catholicconnect.local"] = (int)DonorImportEmailStatus.Unavailable;

            var result = await Validate(ImportWorkbooks.Header, ImportWorkbooks.Row());

            Assert.Equal(DonorMessages.AccountUnavailable, Assert.Single(Assert.Single(Preview(result).Rows).Errors).Message);
        }

        [Fact]
        public async Task Validate_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Validate(ImportWorkbooks.Header, ImportWorkbooks.Row());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task Commit_ValidRows_AreSavedTyped()
        {
            var row = TextRow();
            row.JoinDate = "2020-03-04";
            row.PhysicalState = "ca";
            row.HomeNumber = "(555) 222-3333";
            row.PhysicalCountry = "California";

            var result = await Service().CommitAsync(new DonorImportCommitDTO { Rows = [row, new DonorImportRowDTO()] });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(DonorMessages.ImportSaved, result.StatusMessage);
            Assert.Equal(1, Assert.IsType<DonorImportCommitResult>(result.ResultData).CreatedCount);
            var record = Assert.Single(_repository.Committed!);
            Assert.Equal(2, record.Gender);
            Assert.Equal(new DateOnly(1990, 1, 2), record.DateOfBirth);
            Assert.Equal(new DateOnly(2020, 3, 4), record.JoinDate);
            Assert.Equal("CA", record.StateAbbr);
            Assert.Equal(5, record.CountryId);
            Assert.Equal("5552223333", record.HomeNumber);
            Assert.Null(record.WorkNumber);
        }

        [Fact]
        public async Task Commit_NamesCityAndEmailFormat_FailWithTheValidatorMessages()
        {
            var bad = TextRow("user@example");
            bad.FirstName = "Jane2";
            bad.LastName = "Doe4";
            bad.PhysicalCity = "Albany 12";

            var result = await Service().CommitAsync(new DonorImportCommitDTO { Rows = [bad] });

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            var errors = Assert.Single(Preview(result).Rows).Errors.Select(error => error.Message).ToList();
            Assert.Equal([DonorMessages.FirstNameNoDigits, DonorMessages.LastNameNoDigits, DonorMessages.EmailInvalid, DonorMessages.CityNoDigits], errors);
            Assert.Null(_repository.Committed);
        }

        [Fact]
        public async Task Commit_NoDigitEdgeNamesAndCity_AreSaved()
        {
            var row = TextRow("first.last+tag@mail.example.org");
            row.FirstName = "Mary-Ann";
            row.LastName = "O'Brien Jr.";
            row.PhysicalCity = "St. Louis";

            var result = await Service().CommitAsync(new DonorImportCommitDTO { Rows = [row] });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal("St. Louis", Assert.Single(_repository.Committed!).PhysicalCity);
        }

        [Fact]
        public async Task Commit_TooLongNameWithDigits_GivesOnlyTheLengthMessage()
        {
            var row = TextRow();
            row.FirstName = new string('1', AuthenticationLimits.NameMaxLength + 1);

            var result = await Service().CommitAsync(new DonorImportCommitDTO { Rows = [row] });

            Assert.Equal([DonorMessages.FirstNameTooLong], Assert.Single(Preview(result).Rows).Errors.Select(error => error.Message));
        }

        [Fact]
        public async Task Commit_EditedRowStillInvalid_Is422AndNothingIsSaved()
        {
            var bad = TextRow("b@e2e.catholicconnect.local");
            bad.PhoneNumber = "12345";

            var result = await Service().CommitAsync(new DonorImportCommitDTO { Rows = [TextRow(), bad] });

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(DonorMessages.ImportHasErrors, result.StatusMessage);
            var preview = Preview(result);
            Assert.Equal(1, preview.ErrorCount);
            Assert.Equal(3, preview.Rows[1].RowNumber);
            Assert.Null(_repository.Committed);
        }

        [Fact]
        public async Task Commit_AccountBecameUnavailable_Is422()
        {
            _repository.Statuses["jane.doe@e2e.catholicconnect.local"] = (int)DonorImportEmailStatus.Unavailable;

            var result = await Service().CommitAsync(new DonorImportCommitDTO { Rows = [TextRow()] });

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Null(_repository.Committed);
        }

        [Fact]
        public async Task Commit_DuplicateEmail_Is422()
        {
            var result = await Service().CommitAsync(new DonorImportCommitDTO { Rows = [TextRow(), TextRow()] });

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Null(_repository.Committed);
        }

        [Fact]
        public async Task Commit_OnlyEmptyRows_IsBadRequest()
        {
            var result = await Service().CommitAsync(new DonorImportCommitDTO { Rows = [new DonorImportRowDTO { FirstName = " " }] });

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(DonorMessages.ImportNoRows, result.StatusMessage);
        }

        [Fact]
        public async Task Commit_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().CommitAsync(new DonorImportCommitDTO { Rows = [TextRow()] });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task GetRevertList_ReturnsThePage()
        {
            var query = new DonorImportQueryDTO { Search = "Doe" };

            var result = await Service().GetRevertListAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Single(Assert.IsType<PagedResult<DonorImportRevertItemResult>>(result.ResultData).Items);
            Assert.Same(query, _repository.LastQuery);
        }

        [Fact]
        public async Task GetRevertList_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            Assert.Equal(ErrorCodes.InternalServerError, (await Service().GetRevertListAsync(new DonorImportQueryDTO())).StatusCode);
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, "Reverted Successfully.")]
        [InlineData(2, ErrorCodes.NotFound, "No record found.")]
        [InlineData(9, ErrorCodes.InternalServerError, null)]
        public async Task Revert_Outcomes_MapToTheirStatus(int outcome, long status, string? message)
        {
            _repository.RevertOutcome = outcome;

            var result = await Service().RevertAsync();

            Assert.Equal(status, result.StatusCode);
            if (message is not null)
            {
                Assert.Equal(message, result.StatusMessage);
            }
        }

        [Fact]
        public async Task Revert_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            Assert.Equal(ErrorCodes.InternalServerError, (await Service().RevertAsync()).StatusCode);
        }
    }
}
