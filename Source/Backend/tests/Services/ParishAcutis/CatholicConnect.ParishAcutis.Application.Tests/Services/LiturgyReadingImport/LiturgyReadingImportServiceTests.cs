namespace CatholicConnect.ParishAcutis.Application.Tests.Services.LiturgyReadingImport
{
    /// <summary>
    /// Tests for <see cref="LiturgyReadingImportService"/>: the template, every problem with the file itself, every kind of row error, the counts, the existing-date check, the all-or-nothing
    /// commit with its exact status codes and messages, the unauthenticated refusal and the exception path.
    /// </summary>
    public class LiturgyReadingImportServiceTests
    {
        // The smallest valid zip package: an end-of-central-directory record with no entry (the service opens the package to count its parts before it reads the workbook).
        private static readonly byte[] _zip = [0x50, 0x4B, 0x05, 0x06, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0];

        private readonly FakeLiturgyReadingImportRepository _repository = new();
        private readonly FakeExcelWorkbookService _excel = new();

        private LiturgyReadingImportService Service(UserContextData? user = null)
        {
            return new LiturgyReadingImportService(_repository, _excel, user ?? TestUsers.SignedIn(), NullLogger<LiturgyReadingImportService>.Instance);
        }

        private static LiturgyReadingImportDTO Upload(string fileName = "readings.xlsx", byte[]? bytes = null)
        {
            byte[] content = bytes ?? _zip;
            return new LiturgyReadingImportDTO { File = new FormFile(new MemoryStream(content), 0, content.Length, "file", fileName) };
        }

        private static string?[] Header()
        {
            return [.. LiturgyReadingImportLimits.Headings];
        }

        private static string?[] Row(string? date, string? title = "Title", string? first = "First", string? psalm = null, string? second = null, string? alleluia = "Alleluia", string? gospel = "Gospel", string? special = null, string? notes = null)
        {
            return [date, title, first, psalm, second, alleluia, gospel, special, notes];
        }

        private void Sheet(params string?[][] rows)
        {
            _excel.Content = new ExcelSheetContent { Name = "Reading", Rows = [Header(), .. rows] };
        }

        #region Template

        [Fact]
        public void GetImportTemplate_SignedIn_ReturnsTheWorkbookFileWithItsNameAndType()
        {
            var result = Service().GetImportTemplate();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal([1, 2, 3], file.Content);
            Assert.Equal("LiturgyReadingTemplate.xlsx", file.FileName);
            Assert.Equal("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", file.ContentType);
        }

        [Fact]
        public void GetImportTemplate_SignedIn_BuildsTheReadingSheetAndTheInstructionsSheet()
        {
            Service().GetImportTemplate();

            Assert.Equal(["Reading", "Instructions"], _excel.CreatedSheets.Select(sheet => sheet.Name));
            var reading = _excel.CreatedSheets[0];
            Assert.Equal(["Date *", "Title *", "First Reading *", "Psalm", "Second Reading", "Alleluia *", "Gospel *", "Day Of Special", "Notes"], reading.Rows.Single());
            Assert.True(reading.BoldFirstRow);
            Assert.Equal([1], reading.DateColumns);
            Assert.Equal(1000, reading.DateRows);
            Assert.Equal("yyyy-mm-dd", reading.DateFormat);
            Assert.Equal(9, reading.ColumnWidths.Count);
            Assert.NotEmpty(_excel.CreatedSheets[1].Rows);
        }

        [Fact]
        public void GetImportTemplate_NoUser_ReturnsUnAuthorizedWithoutBuildingAnything()
        {
            var result = Service(TestUsers.Anonymous()).GetImportTemplate();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Empty(_excel.CreatedSheets);
        }

        [Fact]
        public void GetImportTemplate_BuilderThrows_ReturnsInternalServerError()
        {
            _excel.Throws = true;

            var result = Service().GetImportTemplate();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        #endregion

        #region Problems with the file itself

        [Fact]
        public async Task ValidateImportAsync_NoUser_ReturnsUnAuthorizedWithoutReadingTheFile()
        {
            var result = await Service(TestUsers.Anonymous()).ValidateImportAsync(Upload());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _excel.ReadMaxRows);
            Assert.Equal(0, _repository.ExistingCalls);
        }

        [Fact]
        public async Task ValidateImportAsync_NoFile_ReturnsBadRequestFileRequired()
        {
            var result = await Service().ValidateImportAsync(new LiturgyReadingImportDTO());

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal("File Is Required.", result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task ValidateImportAsync_EmptyFile_ReturnsBadRequestFileEmpty()
        {
            var input = new LiturgyReadingImportDTO { File = new FormFile(new MemoryStream(), 0, 0, "file", "readings.xlsx") };

            var result = await Service().ValidateImportAsync(input);

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal("File Is Empty.", result.StatusMessage);
        }

        [Fact]
        public async Task ValidateImportAsync_FileOverTwoMegabytes_ReturnsBadRequestFileTooLarge()
        {
            var input = new LiturgyReadingImportDTO { File = new FormFile(new MemoryStream(_zip), 0, LiturgyReadingImportLimits.MaxFileBytes + 1, "file", "readings.xlsx") };

            var result = await Service().ValidateImportAsync(input);

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal("File Must Be At Most 2 MB.", result.StatusMessage);
        }

        [Theory]
        [InlineData("readings.xls")]
        [InlineData("readings.csv")]
        [InlineData("readings")]
        public async Task ValidateImportAsync_WrongExtension_ReturnsBadRequestFileType(string fileName)
        {
            var result = await Service().ValidateImportAsync(Upload(fileName));

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal("File Must Be An Excel Workbook (.xlsx).", result.StatusMessage);
        }

        [Fact]
        public async Task ValidateImportAsync_UpperCaseExtension_IsAccepted()
        {
            Sheet(Row("2027-12-25"));

            var result = await Service().ValidateImportAsync(Upload("READINGS.XLSX"));

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
        }

        [Fact]
        public async Task ValidateImportAsync_NotAZipPackage_ReturnsUnprocessableFileType()
        {
            var result = await Service().ValidateImportAsync(Upload(bytes: [0x4D, 0x5A, 0x90, 0x00]));

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal("File Must Be An Excel Workbook (.xlsx).", result.StatusMessage);
            Assert.Equal(0, _excel.ReadMaxRows);
        }

        private static byte[] Package(int entries, int bytesPerEntry)
        {
            using var stream = new MemoryStream();
            using (var archive = new System.IO.Compression.ZipArchive(stream, System.IO.Compression.ZipArchiveMode.Create, leaveOpen: true))
            {
                for (int index = 0; index < entries; index++)
                {
                    using var part = archive.CreateEntry($"part{index}.xml", System.IO.Compression.CompressionLevel.SmallestSize).Open();
                    part.Write(new byte[bytesPerEntry]);
                }
            }

            return stream.ToArray();
        }

        [Fact]
        public async Task ValidateImportAsync_PackageThatUnpacksTooLarge_IsRefusedBeforeTheWorkbookIsOpened()
        {
            byte[] bomb = Package(2, (int)(LiturgyReadingImportLimits.MaxUncompressedBytes / 2) + 1024);
            Assert.True(bomb.Length < LiturgyReadingImportLimits.MaxFileBytes);

            var result = await Service().ValidateImportAsync(Upload(bytes: bomb));

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(ParishAcutisMessages.LiturgyImportArchiveTooLarge, result.StatusMessage);
            Assert.Equal(0, _excel.ReadMaxRows);
        }

        [Fact]
        public async Task ValidateImportAsync_PackageWithTooManyParts_IsRefusedBeforeTheWorkbookIsOpened()
        {
            var result = await Service().ValidateImportAsync(Upload(bytes: Package(LiturgyReadingImportLimits.MaxArchiveEntries + 1, 1)));

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(ParishAcutisMessages.LiturgyImportArchiveTooLarge, result.StatusMessage);
            Assert.Equal(0, _excel.ReadMaxRows);
        }

        [Fact]
        public async Task ValidateImportAsync_PackageAtTheLimit_IsOpened()
        {
            Sheet(Row("2027-12-25"));

            await Service().ValidateImportAsync(Upload(bytes: Package(3, 1024)));

            Assert.Equal(LiturgyReadingImportLimits.MaxSheetRows, _excel.ReadMaxRows);
        }

        [Fact]
        public async Task ValidateImportAsync_ZipThatIsNotAWorkbook_ReturnsUnprocessableFileInvalid()
        {
            _excel.UnreadableWorkbook = true;

            var result = await Service().ValidateImportAsync(Upload());

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal("File Is Not A Valid Excel Workbook.", result.StatusMessage);
        }

        [Fact]
        public async Task ValidateImportAsync_ReadsWithTheSheetAndColumnLimits()
        {
            Sheet(Row("2027-12-25"));

            await Service().ValidateImportAsync(Upload());

            Assert.Equal(LiturgyReadingImportLimits.MaxSheetRows, _excel.ReadMaxRows);
            Assert.Equal(LiturgyReadingImportLimits.ColumnCount, _excel.ReadMaxColumns);
        }

        [Theory]
        [InlineData(0, "Heading Of Column A Must Be Date *.")]
        [InlineData(1, "Heading Of Column B Must Be Title *.")]
        [InlineData(2, "Heading Of Column C Must Be First Reading *.")]
        [InlineData(5, "Heading Of Column F Must Be Alleluia *.")]
        [InlineData(8, "Heading Of Column I Must Be Notes.")]
        public async Task ValidateImportAsync_WrongHeading_NamesTheFirstWrongColumn(int column, string message)
        {
            string?[] header = Header();
            header[column] = "Something Else";
            _excel.Content = new ExcelSheetContent { Rows = [header, Row("2027-12-25")] };

            var result = await Service().ValidateImportAsync(Upload());

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task ValidateImportAsync_TwoWrongHeadings_NamesOnlyTheFirst()
        {
            string?[] header = Header();
            header[3] = "X";
            header[1] = "Y";
            _excel.Content = new ExcelSheetContent { Rows = [header, Row("2027-12-25")] };

            var result = await Service().ValidateImportAsync(Upload());

            Assert.Equal("Heading Of Column B Must Be Title *.", result.StatusMessage);
        }

        [Fact]
        public async Task ValidateImportAsync_HeadingsInOtherCaseWithSpacesAndTheLegacySpelling_AreAccepted()
        {
            string?[] header = ["  date *  ", "TITLE *", "first reading *", "psalm", "second reading", "alleluia *", "gospel *", "Day of Special", "notes"];
            _excel.Content = new ExcelSheetContent { Rows = [header, Row("2027-12-25")] };

            var result = await Service().ValidateImportAsync(Upload());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
        }

        [Fact]
        public async Task ValidateImportAsync_EmptyWorksheet_ReturnsTheHeadingOfColumnA()
        {
            _excel.Content = new ExcelSheetContent();

            var result = await Service().ValidateImportAsync(Upload());

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal("Heading Of Column A Must Be Date *.", result.StatusMessage);
        }

        [Fact]
        public async Task ValidateImportAsync_NarrowWorksheet_ReportsTheMissingHeading()
        {
            _excel.Content = new ExcelSheetContent { Rows = [["Date *", "Title *"]] };

            var result = await Service().ValidateImportAsync(Upload());

            Assert.Equal("Heading Of Column C Must Be First Reading *.", result.StatusMessage);
        }

        [Fact]
        public async Task ValidateImportAsync_OnlyAHeading_ReturnsUnprocessableNoDataRows()
        {
            Sheet();

            var result = await Service().ValidateImportAsync(Upload());

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal("The File Has No Data Rows.", result.StatusMessage);
        }

        [Fact]
        public async Task ValidateImportAsync_OnlyBlankRows_ReturnsUnprocessableNoDataRows()
        {
            Sheet([null, null, null, null, null, null, null, null, null], ["  ", "", null, null, null, null, null, null, null]);

            var result = await Service().ValidateImportAsync(Upload());

            Assert.Equal("The File Has No Data Rows.", result.StatusMessage);
        }

        [Fact]
        public async Task ValidateImportAsync_WorksheetLongerThanTheReadLimit_ReturnsUnprocessableTooManyRows()
        {
            Sheet(Row("2027-12-25"));
            _excel.Content.HasMoreRows = true;

            var result = await Service().ValidateImportAsync(Upload());

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal("The File Has More Than 1,000 Rows.", result.StatusMessage);
        }

        [Fact]
        public async Task ValidateImportAsync_ThousandAndOneRows_ReturnsUnprocessableTooManyRows()
        {
            Sheet([.. Enumerable.Range(0, 1001).Select(index => Row(new DateOnly(2030, 1, 1).AddDays(index).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)))]);

            var result = await Service().ValidateImportAsync(Upload());

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal("The File Has More Than 1,000 Rows.", result.StatusMessage);
            Assert.Equal(0, _repository.ExistingCalls);
        }

        [Fact]
        public async Task ValidateImportAsync_ExactlyAThousandRows_IsAccepted()
        {
            Sheet([.. Enumerable.Range(0, 1000).Select(index => Row(new DateOnly(2030, 1, 1).AddDays(index).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)))]);

            var result = await Service().ValidateImportAsync(Upload());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(1000, Assert.IsType<LiturgyImportValidationResult>(result.ResultData).TotalRows);
        }

        #endregion

        #region Rows

        [Fact]
        public async Task ValidateImportAsync_CleanFile_ReturnsSuccessWithCountsAndRows()
        {
            Sheet(Row("2027-12-25", "Christmas Day"), Row("2027-12-26", "Saint Stephen"));

            var result = await Service().ValidateImportAsync(Upload());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal("Data Validated Successfully.", result.StatusMessage);
            var data = Assert.IsType<LiturgyImportValidationResult>(result.ResultData);
            Assert.Equal(2, data.TotalRows);
            Assert.Equal(2, data.ValidRows);
            Assert.Equal(0, data.ErrorRows);
            Assert.Empty(data.Errors);
            Assert.Equal([2, 3], data.Rows.Select(row => row.RowNumber));
            Assert.Equal([new DateOnly(2027, 12, 25), new DateOnly(2027, 12, 26)], data.Rows.Select(row => row.LiturgyDate!.Value));
            Assert.Equal(["Christmas Day", "Saint Stephen"], data.Rows.Select(row => row.LiturgyTitle));
            Assert.All(data.Rows, row => Assert.True(row.IsValid));
        }

        [Fact]
        public async Task ValidateImportAsync_CleanFile_AsksOnceWhichDatesAreTaken()
        {
            Sheet(Row("2027-12-25"), Row("2027-12-26"));

            await Service().ValidateImportAsync(Upload());

            Assert.Equal(1, _repository.ExistingCalls);
            Assert.Equal([2, 3], _repository.ExistingRows.Select(row => row.RowNumber));
            Assert.Equal(0, _repository.ImportCalls);
        }

        [Fact]
        public async Task ValidateImportAsync_BlankRowsBetweenReadings_AreSkippedAndKeepTheirWorksheetRowNumbers()
        {
            Sheet(Row("2027-12-25"), [null, null, null, null, null, null, null, null, null], Row("2027-12-27"));

            var result = await Service().ValidateImportAsync(Upload());

            var data = Assert.IsType<LiturgyImportValidationResult>(result.ResultData);
            Assert.Equal(2, data.TotalRows);
            Assert.Equal([2, 4], data.Rows.Select(row => row.RowNumber));
        }

        [Fact]
        public async Task AnalyzeImportAsync_Cells_AreTrimmedAndEmptyOptionalTextsBecomeNull()
        {
            Sheet(Row(" 2027-12-25 ", "  Christmas Day  ", " Isaiah ", psalm: "  ", second: null, special: "Day", notes: ""));

            var analysis = await Service().AnalyzeImportAsync(Upload());

            var row = Assert.Single(analysis.Rows);
            Assert.Equal(2, row.RowNumber);
            Assert.Equal(new DateOnly(2027, 12, 25), row.LiturgyDate);
            Assert.Equal("Christmas Day", row.LiturgyTitle);
            Assert.Equal("Isaiah", row.FirstReading);
            Assert.Null(row.Psalms);
            Assert.Null(row.SecondReading);
            Assert.Equal("Alleluia", row.Alleluia);
            Assert.Equal("Gospel", row.Gospel);
            Assert.Equal("Day", row.DayOfSpecial);
            Assert.Null(row.Notes);
        }

        [Fact]
        public async Task AnalyzeImportAsync_LineBreaksInsideACell_AreKept()
        {
            Sheet(Row("2027-12-25", first: "Line one\nLine two\r\nLine three"));

            var analysis = await Service().AnalyzeImportAsync(Upload());

            Assert.Equal("Line one\nLine two\r\nLine three", analysis.Rows.Single().FirstReading);
        }

        [Fact]
        public async Task ValidateImportAsync_EmptyDate_ReportsDateIsRequired()
        {
            Sheet(Row(null));

            var data = Assert.IsType<LiturgyImportValidationResult>((await Service().ValidateImportAsync(Upload())).ResultData);

            var error = Assert.Single(data.Errors);
            Assert.Equal(2, error.RowNumber);
            Assert.Equal("Date", error.Column);
            Assert.Equal("Date Is Required.", error.Message);
            Assert.Null(data.Rows.Single().LiturgyDate);
            Assert.False(data.Rows.Single().IsValid);
        }

        [Theory]
        [InlineData("25/12/2027")]
        [InlineData("12/25/2027")]
        [InlineData("2027-13-45")]
        [InlineData("2027-12-25 10:00")]
        [InlineData("45000")]
        [InlineData("Christmas")]
        public async Task ValidateImportAsync_DateThatIsNotYyyyMmDd_ReportsTheFormatMessage(string date)
        {
            Sheet(Row(date));

            var result = await Service().ValidateImportAsync(Upload());

            Assert.Equal("Data Validated With Errors.", result.StatusMessage);
            var error = Assert.Single(Assert.IsType<LiturgyImportValidationResult>(result.ResultData).Errors);
            Assert.Equal("Date", error.Column);
            Assert.Equal("Date Must Be A Valid Date In The Format yyyy-MM-dd.", error.Message);
        }

        [Theory]
        [InlineData("1899-12-31")]
        [InlineData("2101-01-01")]
        [InlineData("0001-01-01")]
        [InlineData("2999-01-01")]
        public async Task ValidateImportAsync_YearOutsideTheAcceptedYears_ReportsTheRangeMessage(string date)
        {
            Sheet(Row(date));

            var data = Assert.IsType<LiturgyImportValidationResult>((await Service().ValidateImportAsync(Upload())).ResultData);

            Assert.Equal("Date Must Be Between The Years 1900 And 2100.", Assert.Single(data.Errors).Message);
        }

        [Theory]
        [InlineData("1900-01-01")]
        [InlineData("2100-12-31")]
        public async Task ValidateImportAsync_FirstAndLastAcceptedDate_AreAccepted(string date)
        {
            Sheet(Row(date));

            var data = Assert.IsType<LiturgyImportValidationResult>((await Service().ValidateImportAsync(Upload())).ResultData);

            Assert.Empty(data.Errors);
        }

        public static TheoryData<int, string, string> RequiredTexts { get; } = new()
        {
            { 1, "Title", "Title Is Required." },
            { 2, "First Reading", "First Reading Is Required." },
            { 5, "Alleluia", "Alleluia Is Required." },
            { 6, "Gospel", "Gospel Is Required." }
        };

        [Theory]
        [MemberData(nameof(RequiredTexts))]
        public async Task ValidateImportAsync_EmptyRequiredText_ReportsItsRequiredMessage(int column, string name, string message)
        {
            string?[] row = Row("2027-12-25");
            row[column] = "   ";
            Sheet(row);

            var data = Assert.IsType<LiturgyImportValidationResult>((await Service().ValidateImportAsync(Upload())).ResultData);

            var error = Assert.Single(data.Errors);
            Assert.Equal(2, error.RowNumber);
            Assert.Equal(name, error.Column);
            Assert.Equal(message, error.Message);
        }

        public static TheoryData<int, string, string> LongTexts { get; } = new()
        {
            { 1, "Title", "Title Must Be At Most 500 Characters." },
            { 2, "First Reading", "First Reading Must Be At Most 20,000 Characters." },
            { 3, "Psalm", "Psalms Must Be At Most 20,000 Characters." },
            { 4, "Second Reading", "Second Reading Must Be At Most 20,000 Characters." },
            { 5, "Alleluia", "Alleluia Must Be At Most 20,000 Characters." },
            { 6, "Gospel", "Gospel Must Be At Most 20,000 Characters." },
            { 7, "Day Of Special", "Day Of Special Must Be At Most 20,000 Characters." },
            { 8, "Notes", "Notes Must Be At Most 20,000 Characters." }
        };

        [Theory]
        [MemberData(nameof(LongTexts))]
        public async Task ValidateImportAsync_TextOverTheLimit_ReportsItsTooLongMessage(int column, string name, string message)
        {
            int limit = column == 1 ? LiturgyReadingLimits.TitleMaxLength : LiturgyReadingLimits.TextMaxLength;
            string?[] row = Row("2027-12-25");
            row[column] = new string('a', limit + 1);
            Sheet(row);

            var data = Assert.IsType<LiturgyImportValidationResult>((await Service().ValidateImportAsync(Upload())).ResultData);

            var error = Assert.Single(data.Errors);
            Assert.Equal(name, error.Column);
            Assert.Equal(message, error.Message);
        }

        [Theory]
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(3)]
        [InlineData(8)]
        public async Task ValidateImportAsync_TextExactlyAtTheLimit_IsAccepted(int column)
        {
            int limit = column == 1 ? LiturgyReadingLimits.TitleMaxLength : LiturgyReadingLimits.TextMaxLength;
            string?[] row = Row("2027-12-25");
            row[column] = new string('a', limit);
            Sheet(row);

            var data = Assert.IsType<LiturgyImportValidationResult>((await Service().ValidateImportAsync(Upload())).ResultData);

            Assert.Empty(data.Errors);
        }

        [Fact]
        public async Task ValidateImportAsync_RowWithSeveralProblems_ListsEveryErrorOfTheRowOnce()
        {
            Sheet(Row("bad", null, null, alleluia: null, gospel: null));

            var data = Assert.IsType<LiturgyImportValidationResult>((await Service().ValidateImportAsync(Upload())).ResultData);

            Assert.Equal(["Date", "Title", "First Reading", "Alleluia", "Gospel"], data.Errors.Select(error => error.Column));
            Assert.Equal(1, data.TotalRows);
            Assert.Equal(1, data.ErrorRows);
            Assert.Equal(0, data.ValidRows);
        }

        [Fact]
        public async Task ValidateImportAsync_MixedRows_CountsEachRowOnce()
        {
            Sheet(Row("2027-12-25"), Row("bad", null), Row("2027-12-27"));

            var data = Assert.IsType<LiturgyImportValidationResult>((await Service().ValidateImportAsync(Upload())).ResultData);

            Assert.Equal(3, data.TotalRows);
            Assert.Equal(2, data.ValidRows);
            Assert.Equal(1, data.ErrorRows);
            Assert.Equal([true, false, true], data.Rows.Select(row => row.IsValid));
            Assert.All(data.Errors, error => Assert.Equal(3, error.RowNumber));
        }

        [Fact]
        public async Task ValidateImportAsync_DateRepeatedInTheFile_FlagsTheLaterRowsAndNamesTheFirstRow()
        {
            Sheet(Row("2027-12-25"), Row("2027-12-26"), Row("2027-12-25"), Row("2027-12-25"));

            var data = Assert.IsType<LiturgyImportValidationResult>((await Service().ValidateImportAsync(Upload())).ResultData);

            Assert.Equal([4, 5], data.Errors.Select(error => error.RowNumber));
            Assert.All(data.Errors, error => Assert.Equal("Date Is Already Used In Row 2 Of This File.", error.Message));
            Assert.Equal([true, true, false, false], data.Rows.Select(row => row.IsValid));
            Assert.Equal([2, 3], _repository.ExistingRows.Select(row => row.RowNumber));
        }

        [Fact]
        public async Task ValidateImportAsync_DateAlreadyHasAReading_FlagsThatRow()
        {
            Sheet(Row("2027-12-25"), Row("2027-12-26"));
            _repository.TakenRowNumbers.Add(3);

            var result = await Service().ValidateImportAsync(Upload());

            Assert.Equal("Data Validated With Errors.", result.StatusMessage);
            var data = Assert.IsType<LiturgyImportValidationResult>(result.ResultData);
            var error = Assert.Single(data.Errors);
            Assert.Equal(3, error.RowNumber);
            Assert.Equal("Date", error.Column);
            Assert.Equal("A Reading Already Exists For This Date.", error.Message);
            Assert.Equal([true, false], data.Rows.Select(row => row.IsValid));
        }

        [Fact]
        public async Task ValidateImportAsync_RowsWithoutAUsableDate_AreNotSentToTheExistingDateCheck()
        {
            Sheet(Row("bad"), Row(null), Row("1800-01-01"), Row("2027-12-25"));

            await Service().ValidateImportAsync(Upload());

            Assert.Equal([5], _repository.ExistingRows.Select(row => row.RowNumber));
        }

        [Fact]
        public async Task ValidateImportAsync_NoRowHasAUsableDate_DoesNotCallTheRepository()
        {
            Sheet(Row("bad"), Row(null));

            await Service().ValidateImportAsync(Upload());

            Assert.Equal(0, _repository.ExistingCalls);
        }

        [Fact]
        public async Task ValidateImportAsync_ErrorsOfSeveralKinds_AreOrderedByRow()
        {
            Sheet(Row("2027-12-25"), Row("2027-12-25", null), Row("2027-12-27"), Row("bad"));
            _repository.TakenRowNumbers.Add(2);

            var data = Assert.IsType<LiturgyImportValidationResult>((await Service().ValidateImportAsync(Upload())).ResultData);

            Assert.Equal([2, 3, 3, 5], data.Errors.Select(error => error.RowNumber));
        }

        [Fact]
        public async Task ValidateImportAsync_MoreThanTwoHundredErrors_ListsTwoHundredAndAClosingNote()
        {
            Sheet([.. Enumerable.Range(0, 150).Select(index => Row(new DateOnly(2030, 1, 1).AddDays(index).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), null, null))]);

            var data = Assert.IsType<LiturgyImportValidationResult>((await Service().ValidateImportAsync(Upload())).ResultData);

            Assert.Equal(201, data.Errors.Count);
            var note = data.Errors[^1];
            Assert.Equal(0, note.RowNumber);
            Assert.Equal(string.Empty, note.Column);
            Assert.Equal("Only The First 200 Errors Are Listed.", note.Message);
            Assert.Equal(150, data.ErrorRows);
            Assert.Equal(150, data.TotalRows);
            Assert.Equal(0, data.ValidRows);
        }

        [Fact]
        public async Task ValidateImportAsync_ExactlyTwoHundredErrors_HasNoClosingNote()
        {
            Sheet([.. Enumerable.Range(0, 100).Select(index => Row(new DateOnly(2030, 1, 1).AddDays(index).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), null, null))]);

            var data = Assert.IsType<LiturgyImportValidationResult>((await Service().ValidateImportAsync(Upload())).ResultData);

            Assert.Equal(200, data.Errors.Count);
            Assert.DoesNotContain(data.Errors, error => error.RowNumber == 0);
        }

        [Fact]
        public async Task ValidateImportAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            Sheet(Row("2027-12-25"));
            _repository.Throws = true;

            var result = await Service().ValidateImportAsync(Upload());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        #endregion

        #region Commit

        [Fact]
        public async Task CommitImportAsync_CleanFile_SavesAllRowsAndReturnsCreated()
        {
            Sheet(Row("2027-12-25"), Row("2027-12-26"));
            _repository.Outcome = new LiturgyImportSaveResult { Result = 2 };

            var result = await Service().CommitImportAsync(Upload());

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal("Imported Successfully.", result.StatusMessage);
            Assert.Equal(2, Assert.IsType<LiturgyImportCommitResult>(result.ResultData).ImportedRows);
            Assert.Equal(1, _repository.ImportCalls);
            Assert.Equal([2, 3], _repository.ImportedRows.Select(row => row.RowNumber));
            Assert.Equal([new DateOnly(2027, 12, 25), new DateOnly(2027, 12, 26)], _repository.ImportedRows.Select(row => row.LiturgyDate!.Value));
        }

        [Fact]
        public async Task CommitImportAsync_CleanFile_ChecksTheFileAgainBeforeSaving()
        {
            Sheet(Row("2027-12-25"));

            await Service().CommitImportAsync(Upload());

            Assert.Equal(1, _repository.ExistingCalls);
            Assert.Equal(LiturgyReadingImportLimits.MaxSheetRows, _excel.ReadMaxRows);
        }

        [Fact]
        public async Task CommitImportAsync_FileWithAnError_SavesNothingAndReturnsUnprocessableWithTheErrors()
        {
            Sheet(Row("2027-12-25"), Row("bad"));

            var result = await Service().CommitImportAsync(Upload());

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal("The File Has Errors. Nothing Was Saved.", result.StatusMessage);
            var data = Assert.IsType<LiturgyImportValidationResult>(result.ResultData);
            Assert.Equal(1, data.ErrorRows);
            Assert.Equal(1, data.ValidRows);
            Assert.Equal(3, Assert.Single(data.Errors).RowNumber);
            Assert.Equal(0, _repository.ImportCalls);
        }

        [Fact]
        public async Task CommitImportAsync_DateTakenBeforeTheCommit_ReturnsUnprocessableAndSavesNothing()
        {
            Sheet(Row("2027-12-25"));
            _repository.TakenRowNumbers.Add(2);

            var result = await Service().CommitImportAsync(Upload());

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(0, _repository.ImportCalls);
        }

        [Fact]
        public async Task CommitImportAsync_ProcedureAnswersDateExists_ReturnsConflict()
        {
            Sheet(Row("2027-12-25"));
            _repository.Outcome = new LiturgyImportSaveResult { Result = (int)LiturgyReadingSaveStatus.DateExists };

            var result = await Service().CommitImportAsync(Upload());

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal("A Reading Already Exists For This Date.", result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task CommitImportAsync_ProcedureInsertsNothing_ReturnsSaveFailed()
        {
            Sheet(Row("2027-12-25"));
            _repository.Outcome = new LiturgyImportSaveResult { Result = 0 };

            var result = await Service().CommitImportAsync(Upload());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.SaveFailed, result.StatusMessage);
        }

        [Fact]
        public async Task CommitImportAsync_ProblemWithTheFile_ReturnsThatProblemAndSavesNothing()
        {
            _excel.UnreadableWorkbook = true;

            var result = await Service().CommitImportAsync(Upload());

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal("File Is Not A Valid Excel Workbook.", result.StatusMessage);
            Assert.Equal(0, _repository.ImportCalls);
        }

        [Fact]
        public async Task CommitImportAsync_NoFile_ReturnsBadRequest()
        {
            var result = await Service().CommitImportAsync(new LiturgyReadingImportDTO());

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal("File Is Required.", result.StatusMessage);
        }

        [Fact]
        public async Task CommitImportAsync_NoUser_ReturnsUnAuthorizedAndSavesNothing()
        {
            Sheet(Row("2027-12-25"));

            var result = await Service(TestUsers.Anonymous()).CommitImportAsync(Upload());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.ImportCalls);
            Assert.Equal(0, _repository.ExistingCalls);
        }

        [Fact]
        public async Task CommitImportAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            Sheet(Row("2027-12-25"));
            _repository.Throws = true;

            var result = await Service().CommitImportAsync(Upload());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public void LiturgyReadingImportDTO_DoesNotCarryAnAuditOrUserValue()
        {
            string[] names = [.. typeof(LiturgyReadingImportDTO).GetProperties().Select(property => property.Name), .. typeof(LiturgyReadingImportRowDTO).GetProperties().Select(property => property.Name)];

            Assert.DoesNotContain("CreatedBy", names);
            Assert.DoesNotContain("UpdatedBy", names);
            Assert.DoesNotContain("UserId", names);
            Assert.DoesNotContain("IsDeleted", names);
        }

        #endregion

        [Fact]
        public async Task Methods_NullInput_ThrowArgumentNullException()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().AnalyzeImportAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().ValidateImportAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().CommitImportAsync(null!));
            Assert.Equal(0, _repository.ImportCalls);
        }

        [Fact]
        public async Task CommitImportAsync_ProcedureAnswersNotFound_ReturnsSaveFailedNotNotFound()
        {
            Sheet(Row("2027-12-25"));
            _repository.Outcome = new LiturgyImportSaveResult { Result = (int)LiturgyReadingSaveStatus.NotFound };

            var result = await Service().CommitImportAsync(Upload());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.SaveFailed, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task CommitImportAsync_ProcedureAnswersDone_IsTreatedAsOneImportedRow()
        {
            Sheet(Row("2027-12-25"));
            _repository.Outcome = new LiturgyImportSaveResult { Result = (int)LiturgyReadingSaveStatus.Done };

            var result = await Service().CommitImportAsync(Upload());

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ParishAcutisMessages.ImportSaved, result.StatusMessage);
            Assert.Equal(1, Assert.IsType<LiturgyImportCommitResult>(result.ResultData).ImportedRows);
        }
    }
}
