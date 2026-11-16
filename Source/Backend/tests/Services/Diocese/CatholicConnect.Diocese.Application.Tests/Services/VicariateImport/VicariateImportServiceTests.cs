namespace CatholicConnect.Diocese.Application.Tests.Services.VicariateImport
{
    /// <summary>
    /// Tests for <see cref="VicariateImportService"/>: the template, every problem with the file itself, every kind of row error, the counts, the checks against the database,
    /// the all-or-nothing commit with its exact status codes and messages, the unauthenticated refusal and the exception path.
    /// </summary>
    public class VicariateImportServiceTests
    {
        private static readonly byte[] _zip = [0x50, 0x4B, 0x03, 0x04];

        private readonly FakeVicariateImportRepository _repository = new();
        private readonly FakeVicariateRepository _vicariates = new();
        private readonly FakeExcelWorkbookService _excel = new();

        public VicariateImportServiceTests()
        {
            _vicariates.Options = new VicariateOptionsResult { IsAutoCode = false, Vicars = [new LookupResult { Id = 12, Name = "Mary Smith" }, new LookupResult { Id = 13, Name = "John Doe" }] };
        }

        private VicariateImportService Service(UserContextData? user = null)
        {
            return new VicariateImportService(_repository, _vicariates, _excel, user ?? TestUsers.SignedIn(), NullLogger<VicariateImportService>.Instance);
        }

        private static VicariateImportDTO Upload(string fileName = "vicariates.xlsx", byte[]? bytes = null)
        {
            byte[] content = bytes ?? _zip;
            return new VicariateImportDTO { File = new FormFile(new MemoryStream(content), 0, content.Length, "file", fileName) };
        }

        private static string?[] Header()
        {
            return [.. VicariateImportLimits.Headings];
        }

        private static string?[] Row(string? code = "V-1", string? name = "North Vicariate", string? vicar = "12: Mary Smith", string? start = null, string? established = "2001-02-03", string? mobile = "(555) 111-2222", string? email = "north@example.org", string? notes = null)
        {
            return [code, name, vicar, start, established, mobile, email, notes];
        }

        private void Sheet(params string?[][] rows)
        {
            _excel.Content = new ExcelSheetContent { Name = "Vicariate", Rows = [Header(), .. rows] };
        }

        private async Task<VicariateImportValidationResult> Validate()
        {
            var result = await Service().ValidateImportAsync(Upload());
            return Assert.IsType<VicariateImportValidationResult>(result.ResultData);
        }

        #region Template

        [Fact]
        public async Task GetImportTemplateAsync_SignedIn_ReturnsTheWorkbookFileWithItsNameAndType()
        {
            var result = await Service().GetImportTemplateAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal([1, 2, 3], file.Content);
            Assert.Equal("VicariateTemplate.xlsx", file.FileName);
            Assert.Equal("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", file.ContentType);
        }

        [Fact]
        public async Task GetImportTemplateAsync_SignedIn_BuildsTheThreeWorksheetsWithTheVicarsListed()
        {
            await Service().GetImportTemplateAsync();

            Assert.Equal(["Vicariate", "Vicar General List", "Instructions"], _excel.CreatedSheets.Select(sheet => sheet.Name));
            Assert.Equal(VicariateImportLimits.Headings, _excel.CreatedSheets[0].Rows[0]);
            Assert.Equal(["Vicar General"], _excel.CreatedSheets[1].Rows[0]);
            Assert.Equal(["12: Mary Smith"], _excel.CreatedSheets[1].Rows[1]);
            Assert.Equal(["13: John Doe"], _excel.CreatedSheets[1].Rows[2]);
            Assert.Equal(VicariateImportContent.Instructions, _excel.CreatedSheets[2].Rows);
        }

        [Fact]
        public async Task GetImportTemplateAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetImportTemplateAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_excel.CreatedSheets);
        }

        [Fact]
        public async Task GetImportTemplateAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _vicariates.Throws = true;

            var result = await Service().GetImportTemplateAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        #endregion Template

        #region The file itself

        [Fact]
        public async Task ValidateImportAsync_NoFile_ReturnsBadRequestFileRequired()
        {
            var result = await Service().ValidateImportAsync(new VicariateImportDTO());

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(DioceseMessages.ImportFileRequired, result.StatusMessage);
        }

        [Fact]
        public async Task ValidateImportAsync_EmptyFile_ReturnsBadRequestFileEmpty()
        {
            var result = await Service().ValidateImportAsync(Upload(bytes: []));

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(DioceseMessages.ImportFileEmpty, result.StatusMessage);
        }

        [Fact]
        public async Task ValidateImportAsync_FileOverTwoMegabytes_ReturnsBadRequestFileTooLarge()
        {
            var result = await Service().ValidateImportAsync(Upload(bytes: new byte[VicariateImportLimits.MaxFileBytes + 1]));

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(DioceseMessages.ImportFileTooLarge, result.StatusMessage);
        }

        [Theory]
        [InlineData("vicariates.xls")]
        [InlineData("vicariates.csv")]
        [InlineData("vicariates")]
        public async Task ValidateImportAsync_NotAnXlsxName_ReturnsBadRequestFileType(string name)
        {
            var result = await Service().ValidateImportAsync(Upload(name));

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(DioceseMessages.ImportFileType, result.StatusMessage);
        }

        [Fact]
        public async Task ValidateImportAsync_XlsxNameButNotAZipPackage_ReturnsUnprocessableFileType()
        {
            var result = await Service().ValidateImportAsync(Upload(bytes: [0x3C, 0x68, 0x74, 0x6D, 0x6C]));

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(DioceseMessages.ImportFileType, result.StatusMessage);
        }

        [Fact]
        public async Task ValidateImportAsync_ZipThatExcelCannotOpen_ReturnsUnprocessableFileInvalid()
        {
            _excel.UnreadableWorkbook = true;

            var result = await Service().ValidateImportAsync(Upload());

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(DioceseMessages.ImportFileInvalid, result.StatusMessage);
        }

        [Fact]
        public async Task ValidateImportAsync_WrongHeading_NamesTheColumnAndTheExpectedHeading()
        {
            string?[] header = Header();
            header[1] = "Name";
            _excel.Content = new ExcelSheetContent { Rows = [header, Row()] };

            var result = await Service().ValidateImportAsync(Upload());

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal("Heading Of Column B Must Be Vicariate Name *.", result.StatusMessage);
        }

        [Fact]
        public async Task ValidateImportAsync_HeadingsInAnotherCase_AreAccepted()
        {
            string?[] header = [.. Header().Select(heading => heading?.ToUpperInvariant())];
            _excel.Content = new ExcelSheetContent { Rows = [header, Row()] };

            var result = await Service().ValidateImportAsync(Upload());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
        }

        [Fact]
        public async Task ValidateImportAsync_SheetHasMoreRowsThanRead_ReturnsUnprocessableTooManyRows()
        {
            _excel.Content = new ExcelSheetContent { Rows = [Header(), Row()], HasMoreRows = true };

            var result = await Service().ValidateImportAsync(Upload());

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(DioceseMessages.ImportTooManyRows, result.StatusMessage);
            Assert.Equal(VicariateImportLimits.MaxSheetRows, _excel.ReadMaxRows);
            Assert.Equal(VicariateImportLimits.ColumnCount, _excel.ReadMaxColumns);
        }

        [Fact]
        public async Task ValidateImportAsync_MoreThanAThousandDataRows_ReturnsUnprocessableTooManyRows()
        {
            string?[][] rows = [.. Enumerable.Range(1, VicariateImportLimits.MaxDataRows + 1).Select(number => Row(code: $"V{number}", name: $"Name {number}", email: $"n{number}@example.org"))];
            Sheet(rows);

            var result = await Service().ValidateImportAsync(Upload());

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(DioceseMessages.ImportTooManyRows, result.StatusMessage);
        }

        [Fact]
        public async Task ValidateImportAsync_HeadingsOnlyOrBlankRows_ReturnsUnprocessableNoRows()
        {
            Sheet([null, null, null, null, null, null, null, null], ["  ", "", null, null, null, null, null, null]);

            var result = await Service().ValidateImportAsync(Upload());

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(DioceseMessages.ImportNoRows, result.StatusMessage);
        }

        #endregion The file itself

        #region Rows

        [Fact]
        public async Task ValidateImportAsync_ValidRows_AnswersValidatedSuccessfullyWithTheCounts()
        {
            Sheet(Row(), Row(code: "V-2", name: "South Vicariate", vicar: "13", email: "south@example.org", start: "2000-01-01"));

            var result = await Service().ValidateImportAsync(Upload());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(DioceseMessages.ImportValidated, result.StatusMessage);
            var validation = Assert.IsType<VicariateImportValidationResult>(result.ResultData);
            Assert.Equal((2, 2, 0), (validation.TotalRows, validation.ValidRows, validation.ErrorRows));
            Assert.Empty(validation.Errors);
            Assert.Equal([2, 3], validation.Rows.Select(row => row.RowNumber));
            Assert.Equal(["V-1", "V-2"], validation.Rows.Select(row => row.Code));
            Assert.Equal(2, _repository.ReceivedRows.Count);
        }

        [Fact]
        public async Task ValidateImportAsync_Row_ValuesAreTrimmedConvertedAndTheStartDefaultsToTheEstablishmentDate()
        {
            Sheet(Row(code: "  V-1 ", name: "  North  ", vicar: " 13 : John Doe ", established: "2001-02-03", notes: " a note "));

            await Service().ValidateImportAsync(Upload());

            var row = Assert.Single(_repository.ReceivedRows);
            Assert.Equal("V-1", row.Code);
            Assert.Equal("North", row.Name);
            Assert.Equal(13, row.VicarId);
            Assert.Equal(new DateTime(2001, 2, 3), row.StartedOn);
            Assert.Equal(new DateTime(2001, 2, 3), row.EstablishedOn);
            Assert.Equal("a note", row.Notes);
        }

        [Fact]
        public async Task ValidateImportAsync_ExplicitStartDate_IsKept()
        {
            Sheet(Row(start: "1999-12-31", established: "2001-02-03"));

            await Service().ValidateImportAsync(Upload());

            Assert.Equal(new DateTime(1999, 12, 31), Assert.Single(_repository.ReceivedRows).StartedOn);
        }

        [Fact]
        public async Task ValidateImportAsync_BlankRowsInTheMiddle_AreSkippedAndRowNumbersAreWorksheetRows()
        {
            Sheet(Row(), [null, null, null, null, null, null, null, null], Row(code: "V-2", name: "Second", email: "second@example.org"));

            var validation = await Validate();

            Assert.Equal(2, validation.TotalRows);
            Assert.Equal([2, 4], validation.Rows.Select(row => row.RowNumber));
        }

        [Fact]
        public async Task ValidateImportAsync_AutomaticIds_TheIdColumnIsIgnoredAndNotRequired()
        {
            _vicariates.Options = new VicariateOptionsResult { IsAutoCode = true, Vicars = [new LookupResult { Id = 12, Name = "Mary Smith" }] };
            Sheet(Row(code: null), Row(code: "TYPED", name: "Other", email: "other@example.org"));

            var validation = await Validate();

            Assert.Equal(0, validation.ErrorRows);
            Assert.All(_repository.ReceivedRows, row => Assert.Null(row.Code));
        }

        [Fact]
        public async Task ValidateImportAsync_TypedIdsWithoutAnId_FailsWithIdRequired()
        {
            Sheet(Row(code: null));

            var validation = await Validate();

            var error = Assert.Single(validation.Errors);
            Assert.Equal((2, "Vicariate Id", DioceseMessages.VicariateCodeRequired), (error.RowNumber, error.Column, error.Message));
        }

        [Fact]
        public async Task ValidateImportAsync_IdLongerThanTheColumn_FailsWithIdTooLong()
        {
            Sheet(Row(code: new string('a', VicariateLimits.CodeMaxLength + 1)));

            Assert.Equal(DioceseMessages.VicariateCodeTooLong, Assert.Single((await Validate()).Errors).Message);
        }

        [Fact]
        public async Task ValidateImportAsync_IdRepeatedInTheFile_NamesTheFirstRow()
        {
            Sheet(Row(), Row(code: "v-1", name: "Second", email: "second@example.org"));

            var error = Assert.Single((await Validate()).Errors);

            Assert.Equal((3, "Vicariate Id", "Id Is Already Used In Row 2 Of This File."), (error.RowNumber, error.Column, error.Message));
        }

        [Fact]
        public async Task ValidateImportAsync_NameMissingTooLongOrRepeated_FailsWithTheMatchingMessage()
        {
            Sheet(Row(name: null), Row(code: "V-2", name: new string('n', VicariateLimits.NameMaxLength + 1), email: "b@example.org"), Row(code: "V-3", name: "Same", email: "c@example.org"), Row(code: "V-4", name: "SAME", email: "d@example.org"));

            var messages = (await Validate()).Errors.Select(error => (error.RowNumber, error.Message)).ToArray();

            Assert.Equal([(2, DioceseMessages.VicariateNameRequired), (3, DioceseMessages.VicariateNameTooLong), (5, "Name Is Already Used In Row 4 Of This File.")], messages);
        }

        [Theory]
        [InlineData(null, "Vicar General Is Required.")]
        [InlineData("99: Nobody", "Vicar General Must Be A Pastor Of The Vicar General List Worksheet.")]
        [InlineData("Mary Smith", "Vicar General Must Be A Pastor Of The Vicar General List Worksheet.")]
        [InlineData("0", "Vicar General Must Be A Pastor Of The Vicar General List Worksheet.")]
        public async Task ValidateImportAsync_VicarMissingOrUnknown_FailsOnTheVicarColumn(string? vicar, string message)
        {
            Sheet(Row(vicar: vicar));

            var error = Assert.Single((await Validate()).Errors);

            Assert.Equal(("Vicar General", message), (error.Column, error.Message));
        }

        [Theory]
        [InlineData("12", 12)]
        [InlineData("12: Mary Smith", 12)]
        [InlineData("13:John Doe", 13)]
        public async Task ValidateImportAsync_VicarAsIdOrIdAndName_IsAccepted(string vicar, int expectedId)
        {
            Sheet(Row(vicar: vicar));

            await Service().ValidateImportAsync(Upload());

            Assert.Equal(expectedId, Assert.Single(_repository.ReceivedRows).VicarId);
        }

        [Theory]
        [InlineData(null, "Establishment Date Is Required.")]
        [InlineData("03/02/2001", "Date Must Be A Valid Date In The Format yyyy-MM-dd.")]
        [InlineData("2001-13-45", "Date Must Be A Valid Date In The Format yyyy-MM-dd.")]
        public async Task ValidateImportAsync_EstablishmentDateMissingOrInvalid_Fails(string? established, string message)
        {
            Sheet(Row(established: established));

            var error = Assert.Single((await Validate()).Errors);

            Assert.Equal(("Establishment Date", message), (error.Column, error.Message));
        }

        [Fact]
        public async Task ValidateImportAsync_EstablishmentDateInTheFuture_Fails()
        {
            Sheet(Row(established: DateTime.UtcNow.AddDays(5).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)));

            Assert.Equal(DioceseMessages.EstablishmentDateInFuture, Assert.Single((await Validate()).Errors).Message);
        }

        [Fact]
        public async Task ValidateImportAsync_StartDateInTheFutureOrInvalid_Fails()
        {
            Sheet(Row(start: DateTime.UtcNow.AddDays(5).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), established: "2001-02-03"), Row(code: "V-2", name: "Second", email: "second@example.org", start: "yesterday"));

            var errors = (await Validate()).Errors;

            Assert.Equal([(2, "Start Date", DioceseMessages.StartDateInFuture), (3, "Start Date", DioceseMessages.ImportDateInvalid)], errors.Select(error => (error.RowNumber, error.Column, error.Message)).ToArray());
        }

        [Fact]
        public async Task ValidateImportAsync_EstablishedBeforeStart_Fails()
        {
            Sheet(Row(start: "2002-01-01", established: "2001-02-03"));

            var error = Assert.Single((await Validate()).Errors);

            Assert.Equal(("Establishment Date", DioceseMessages.EstablishmentDateBeforeStart), (error.Column, error.Message));
        }

        [Theory]
        [InlineData(null, "Mobile Number Is Required.")]
        [InlineData("5551112222", "Mobile Number Must Be In The Format (999) 999-9999.")]
        [InlineData("(555) 111-222", "Mobile Number Must Be In The Format (999) 999-9999.")]
        public async Task ValidateImportAsync_MobileMissingOrWrongFormat_Fails(string? mobile, string message)
        {
            Sheet(Row(mobile: mobile));

            var error = Assert.Single((await Validate()).Errors);

            Assert.Equal(("Mobile Number", message), (error.Column, error.Message));
        }

        [Fact]
        public async Task ValidateImportAsync_EmailMissingInvalidTooLongOrRepeated_FailsWithTheMatchingMessage()
        {
            Sheet(Row(email: null), Row(code: "V-2", name: "B", email: "not-an-email"), Row(code: "V-3", name: "C", email: new string('a', VicariateLimits.EmailMaxLength) + "@example.org"), Row(code: "V-4", name: "D", email: "dup@example.org"), Row(code: "V-5", name: "E", email: "DUP@example.org"));

            var messages = (await Validate()).Errors.Select(error => (error.RowNumber, error.Message)).ToArray();

            Assert.Equal([(2, DioceseMessages.EmailRequired), (3, DioceseMessages.EmailInvalid), (4, DioceseMessages.EmailTooLong), (6, "Email Is Already Used In Row 5 Of This File.")], messages);
        }

        [Fact]
        public async Task ValidateImportAsync_ARowWithSeveralErrors_IsOneErrorRowAndEveryErrorIsListed()
        {
            Sheet(Row(name: null, mobile: null, email: null), Row(code: "V-2", name: "Fine", email: "fine@example.org"));

            var validation = await Validate();

            Assert.Equal((2, 1, 1), (validation.TotalRows, validation.ValidRows, validation.ErrorRows));
            Assert.Equal(3, validation.Errors.Count);
            Assert.All(validation.Errors, error => Assert.Equal(2, error.RowNumber));
            Assert.False(validation.Rows[0].IsValid);
            Assert.True(validation.Rows[1].IsValid);
        }

        [Fact]
        public async Task ValidateImportAsync_MoreThanTwoHundredErrors_ListsTwoHundredAndAClosingNote()
        {
            string?[][] rows = [.. Enumerable.Range(1, 250).Select(number => Row(code: $"V{number}", name: null, email: $"n{number}@example.org"))];
            Sheet(rows);

            var validation = await Validate();

            Assert.Equal(250, validation.ErrorRows);
            Assert.Equal(VicariateImportLimits.MaxListedErrors + 1, validation.Errors.Count);
            var note = validation.Errors[^1];
            Assert.Equal((0, string.Empty, DioceseMessages.ImportErrorsCapped), (note.RowNumber, note.Column, note.Message));
        }

        #endregion Rows

        #region Checks against the database

        [Fact]
        public async Task ValidateImportAsync_DatabaseReportsUsedValues_AreMappedToTheirColumnsAndMessages()
        {
            Sheet(Row(), Row(code: "V-2", name: "B", email: "b@example.org"), Row(code: "V-3", name: "C", email: "c@example.org"), Row(code: "V-4", name: "D", email: "d@example.org"));
            _repository.CheckErrors =
            [
                new VicariateImportCheckResult { RowNumber = 2, ErrorCode = (int)VicariateImportErrorCode.CodeExists },
                new VicariateImportCheckResult { RowNumber = 3, ErrorCode = (int)VicariateImportErrorCode.NameExists },
                new VicariateImportCheckResult { RowNumber = 4, ErrorCode = (int)VicariateImportErrorCode.EmailExists },
                new VicariateImportCheckResult { RowNumber = 5, ErrorCode = (int)VicariateImportErrorCode.VicarInvalid }
            ];

            var validation = await Validate();

            Assert.Equal(4, validation.ErrorRows);
            Assert.Equal(
                [(2, "Vicariate Id", DioceseMessages.VicariateCodeExists), (3, "Vicariate Name", DioceseMessages.VicariateNameExists), (4, "Email", DioceseMessages.VicariateEmailExists), (5, "Vicar General", DioceseMessages.VicarInvalid)],
                validation.Errors.Select(error => (error.RowNumber, error.Column, error.Message)).ToArray());
        }

        [Fact]
        public async Task ValidateImportAsync_RowsWithShapeErrors_AreNotSentToTheDatabaseCheck()
        {
            Sheet(Row(name: null), Row(code: "V-2", name: "Fine", email: "fine@example.org"));

            await Service().ValidateImportAsync(Upload());

            Assert.Equal([3], _repository.ReceivedRows.Select(row => row.RowNumber));
        }

        [Fact]
        public async Task ValidateImportAsync_EveryRowHasAShapeError_DoesNotCallTheDatabaseCheck()
        {
            Sheet(Row(name: null));

            await Service().ValidateImportAsync(Upload());

            Assert.Equal(0, _repository.Calls);
        }

        #endregion Checks against the database

        #region Validate

        [Fact]
        public async Task ValidateImportAsync_RowErrors_AnswersSuccessWithValidatedWithErrors()
        {
            Sheet(Row(name: null));

            var result = await Service().ValidateImportAsync(Upload());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(DioceseMessages.ImportValidatedWithErrors, result.StatusMessage);
        }

        [Fact]
        public async Task ValidateImportAsync_NoUser_ReturnsUnAuthorizedWithoutReadingTheFile()
        {
            var result = await Service(TestUsers.Anonymous()).ValidateImportAsync(Upload());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _excel.ReadMaxRows);
        }

        [Fact]
        public async Task ValidateImportAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            Sheet(Row());
            _repository.Throws = true;

            var result = await Service().ValidateImportAsync(Upload());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        #endregion Validate

        #region Commit

        [Fact]
        public async Task CommitImportAsync_ValidFile_SavesAllRowsAndReturnsCreated()
        {
            Sheet(Row(), Row(code: "V-2", name: "Second", email: "second@example.org"));
            _repository.Outcome = new VicariateImportOutcomeResult { ImportedRows = 2 };

            var result = await Service().CommitImportAsync(Upload());

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(DioceseMessages.ImportSaved, result.StatusMessage);
            Assert.Equal(2, Assert.IsType<VicariateImportCommitResult>(result.ResultData).ImportedRows);
            Assert.Equal(["North Vicariate", "Second"], _repository.ReceivedRows.Select(row => row.Name));
        }

        [Fact]
        public async Task CommitImportAsync_FileWithErrors_ReturnsUnprocessableWithTheValidationAndSavesNothing()
        {
            Sheet(Row(), Row(code: "V-2", name: null));

            var result = await Service().CommitImportAsync(Upload());

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(DioceseMessages.ImportHasErrors, result.StatusMessage);
            Assert.Equal(1, Assert.IsType<VicariateImportValidationResult>(result.ResultData).ErrorRows);
            Assert.Equal(1, _repository.Calls);
        }

        [Fact]
        public async Task CommitImportAsync_DatabaseSaysUsedAtCheckTime_ReturnsUnprocessableAndDoesNotCommit()
        {
            Sheet(Row());
            _repository.CheckErrors = [new VicariateImportCheckResult { RowNumber = 2, ErrorCode = (int)VicariateImportErrorCode.NameExists }];

            var result = await Service().CommitImportAsync(Upload());

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(1, _repository.Calls);
        }

        [Fact]
        public async Task CommitImportAsync_AnotherUserAddedDataMeanwhile_ReturnsConflict()
        {
            Sheet(Row());
            _repository.Outcome = new VicariateImportOutcomeResult { Errors = [new VicariateImportCheckResult { RowNumber = 0, ErrorCode = (int)VicariateImportErrorCode.CodeExists }] };

            var result = await Service().CommitImportAsync(Upload());

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(DioceseMessages.ImportConflict, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task CommitImportAsync_NothingSavedAndNoError_ReturnsSaveFailed()
        {
            Sheet(Row());
            _repository.Outcome = new VicariateImportOutcomeResult { ImportedRows = 0 };

            var result = await Service().CommitImportAsync(Upload());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.SaveFailed, result.StatusMessage);
        }

        [Fact]
        public async Task CommitImportAsync_ProblemWithTheFile_PassesTheRefusalThrough()
        {
            var result = await Service().CommitImportAsync(Upload("vicariates.csv"));

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(DioceseMessages.ImportFileType, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task CommitImportAsync_NoUser_ReturnsUnAuthorizedWithoutSaving()
        {
            Sheet(Row());

            var result = await Service(TestUsers.Anonymous()).CommitImportAsync(Upload());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task CommitImportAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            Sheet(Row());
            _repository.Throws = true;

            var result = await Service().CommitImportAsync(Upload());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        #endregion Commit
    }
}
