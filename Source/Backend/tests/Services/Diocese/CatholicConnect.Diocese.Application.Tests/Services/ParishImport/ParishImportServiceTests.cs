namespace CatholicConnect.Diocese.Application.Tests.Services.ParishImport
{
    /// <summary>
    /// Tests for <see cref="ParishImportService"/>: the template, every problem with the file itself, every kind of row error (including the administrator login and the lists of
    /// the form), the counts, the checks against the database, that no password is ever returned, the all-or-nothing commit with its exact status codes and messages, the
    /// unauthenticated refusal and the exception path.
    /// </summary>
    public class ParishImportServiceTests
    {
        private const string Password = "Passw0rd!x";

        private static readonly byte[] _zip = [0x50, 0x4B, 0x03, 0x04];

        private readonly FakeParishImportRepository _repository = new();
        private readonly FakeParishRepository _parishes = new();
        private readonly FakeExcelWorkbookService _excel = new();
        private readonly FakeLegacySyncQueueService _sync = new();

        public ParishImportServiceTests()
        {
            _parishes.Options = new ParishOptionsResult
            {
                IsAutoCode = false,
                Vicariates = [new LookupResult { Id = 4, Name = "North Vicariate" }, new LookupResult { Id = 5, Name = "South Vicariate" }],
                FreePastors = [new LookupResult { Id = 12, Name = "Mary Smith" }, new LookupResult { Id = 13, Name = "John Doe" }],
                Countries = [new LookupResult { Id = 1, Name = "United States" }, new LookupResult { Id = 2, Name = "India" }],
                States =
                [
                    new StateLookupResult { Id = 1, CountryId = 1, Name = "Alabama" },
                    new StateLookupResult { Id = 2, CountryId = 1, Name = "Alaska" },
                    new StateLookupResult { Id = 3, CountryId = 2, Name = "Kerala" },
                    new StateLookupResult { Id = 4, CountryId = 2, Name = "Alabama" }
                ]
            };
        }

        private ParishImportService Service(UserContextData? user = null)
        {
            return new ParishImportService(_repository, _parishes, _excel, user ?? TestUsers.SignedIn(), _sync, NullLogger<ParishImportService>.Instance);
        }

        private static ParishImportDTO Upload(string fileName = "parishes.xlsx", byte[]? bytes = null)
        {
            byte[] content = bytes ?? _zip;
            return new ParishImportDTO { File = new FormFile(new MemoryStream(content), 0, content.Length, "file", fileName) };
        }

        private static string?[] Header()
        {
            return [.. ParishImportLimits.Headings];
        }

        private static string?[] Empty()
        {
            return new string?[ParishImportLimits.ColumnCount];
        }

        private static string?[] Row(string? code = "P-1", string? name = "St Mary Parish", string? patron = "St Mary", string? vicariate = "4: North Vicariate", string? established = "2001-02-03", string? pastor = "12: Mary Smith", string? address1 = "1 Main Road", string? address2 = null, string? city = "Springfield", string? state = "Alabama", string? country = "United States", string? zip = "12345", string? mobile = "(555) 111-2222", string? email = "stmary@example.org", string? adminFirst = "Anna", string? adminLast = "Lee", string? adminEmail = "anna@example.org", string? adminPassword = Password)
        {
            return [code, name, patron, vicariate, established, pastor, address1, address2, city, state, country, zip, mobile, email, adminFirst, adminLast, adminEmail, adminPassword];
        }

        private void Sheet(params string?[][] rows)
        {
            _excel.Content = new ExcelSheetContent { Name = "Parish", Rows = [Header(), .. rows] };
        }

        private async Task<ParishImportValidationResult> Validate()
        {
            var result = await Service().ValidateImportAsync(Upload());
            return Assert.IsType<ParishImportValidationResult>(result.ResultData);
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
            Assert.Equal("ParishTemplate.xlsx", file.FileName);
            Assert.Equal("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", file.ContentType);
        }

        [Fact]
        public async Task GetImportTemplateAsync_SignedIn_BuildsTheSixWorksheetsWithTheListsFilled()
        {
            await Service().GetImportTemplateAsync();

            Assert.Equal(["Parish", "Vicariate List", "Pastor List", "Country List", "State List", "Instructions"], _excel.CreatedSheets.Select(sheet => sheet.Name));
            Assert.Equal(ParishImportLimits.Headings, _excel.CreatedSheets[0].Rows[0]);
            Assert.Equal(["Vicariate"], _excel.CreatedSheets[1].Rows[0]);
            Assert.Equal(["4: North Vicariate"], _excel.CreatedSheets[1].Rows[1]);
            Assert.Equal(["12: Mary Smith"], _excel.CreatedSheets[2].Rows[1]);
            Assert.Equal(["13: John Doe"], _excel.CreatedSheets[2].Rows[2]);
            Assert.Equal(["Country"], _excel.CreatedSheets[3].Rows[0]);
            Assert.Equal(["India"], _excel.CreatedSheets[3].Rows[2]);
            Assert.Equal(["Country", "State"], _excel.CreatedSheets[4].Rows[0]);
            Assert.Equal(["India", "Kerala"], _excel.CreatedSheets[4].Rows[3]);
            Assert.Equal(ParishImportContent.Instructions, _excel.CreatedSheets[5].Rows);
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
            _parishes.Throws = true;

            var result = await Service().GetImportTemplateAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        #endregion Template

        #region The file itself

        [Fact]
        public async Task ValidateImportAsync_NoFile_ReturnsBadRequestFileRequired()
        {
            var result = await Service().ValidateImportAsync(new ParishImportDTO());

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
            var result = await Service().ValidateImportAsync(Upload(bytes: new byte[ParishImportLimits.MaxFileBytes + 1]));

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(DioceseMessages.ImportFileTooLarge, result.StatusMessage);
        }

        [Theory]
        [InlineData("parishes.xls")]
        [InlineData("parishes.csv")]
        [InlineData("parishes")]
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
            Assert.Equal("Heading Of Column B Must Be Parish Name *.", result.StatusMessage);
        }

        [Fact]
        public async Task ValidateImportAsync_TheLegacyFileWithoutTheAdministratorColumns_NamesColumnOAsTheFirstMissingHeading()
        {
            string?[] legacy = [.. Header().Take(14), null, null, null, null];
            _excel.Content = new ExcelSheetContent { Rows = [legacy, Row()] };

            var result = await Service().ValidateImportAsync(Upload());

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal("Heading Of Column O Must Be Administrator First Name *.", result.StatusMessage);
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
            Assert.Equal(ParishImportLimits.MaxSheetRows, _excel.ReadMaxRows);
            Assert.Equal(ParishImportLimits.ColumnCount, _excel.ReadMaxColumns);
        }

        [Fact]
        public async Task ValidateImportAsync_MoreThanAThousandDataRows_ReturnsUnprocessableTooManyRows()
        {
            string?[][] rows = [.. Enumerable.Range(1, ParishImportLimits.MaxDataRows + 1).Select(number => Row(code: $"P{number}", email: $"p{number}@example.org", adminEmail: $"a{number}@example.org", pastor: null))];
            Sheet(rows);

            var result = await Service().ValidateImportAsync(Upload());

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(DioceseMessages.ImportTooManyRows, result.StatusMessage);
        }

        [Fact]
        public async Task ValidateImportAsync_HeadingsOnlyOrBlankRows_ReturnsUnprocessableNoRows()
        {
            string?[] spaces = Empty();
            spaces[0] = "  ";
            spaces[1] = "";
            Sheet(Empty(), spaces);

            var result = await Service().ValidateImportAsync(Upload());

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(DioceseMessages.ImportNoRows, result.StatusMessage);
        }

        #endregion The file itself

        #region Rows

        [Fact]
        public async Task ValidateImportAsync_ValidRows_AnswersValidatedSuccessfullyWithTheCounts()
        {
            Sheet(Row(), Row(code: "P-2", name: "Second Parish", vicariate: null, pastor: null, email: "second@example.org", adminEmail: "second.admin@example.org"));

            var result = await Service().ValidateImportAsync(Upload());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(DioceseMessages.ImportValidated, result.StatusMessage);
            var validation = Assert.IsType<ParishImportValidationResult>(result.ResultData);
            Assert.Equal((2, 2, 0), (validation.TotalRows, validation.ValidRows, validation.ErrorRows));
            Assert.Empty(validation.Errors);
            Assert.Equal([2, 3], validation.Rows.Select(row => row.RowNumber));
            Assert.Equal(["P-1", "P-2"], validation.Rows.Select(row => row.Code));
            Assert.Equal(2, _repository.ReceivedRows.Count);
        }

        [Fact]
        public async Task ValidateImportAsync_Row_ValuesAreTrimmedResolvedAndTheListsAreMappedToIds()
        {
            Sheet(Row(code: "  P-1 ", name: "  St Mary  ", vicariate: " 5 : South Vicariate ", pastor: " 13 : John Doe ", address2: " Flat 2 ", state: "alaska", country: "UNITED STATES", established: "2001-02-03"));

            await Service().ValidateImportAsync(Upload());

            var row = Assert.Single(_repository.ReceivedRows);
            Assert.Equal("P-1", row.Code);
            Assert.Equal("St Mary", row.Name);
            Assert.Equal(5, row.VicariateId);
            Assert.Equal(13, row.PastorId);
            Assert.Equal("Flat 2", row.AddressLine2);
            Assert.Equal((2, 1), (row.StateId, row.CountryId));
            Assert.Equal(new DateTime(2001, 2, 3), row.EstablishedOn);
            Assert.Equal((Password, "Anna", "Lee", "anna@example.org"), (row.AdminPassword, row.AdminFirstName, row.AdminLastName, row.AdminEmail));
        }

        [Fact]
        public async Task ValidateImportAsync_VicariateAndPastorEmpty_AreSentAsNull()
        {
            Sheet(Row(vicariate: null, pastor: null));

            await Service().ValidateImportAsync(Upload());

            var row = Assert.Single(_repository.ReceivedRows);
            Assert.Null(row.VicariateId);
            Assert.Null(row.PastorId);
            Assert.Null(row.AddressLine2);
        }

        [Fact]
        public async Task ValidateImportAsync_BlankRowsInTheMiddle_AreSkippedAndRowNumbersAreWorksheetRows()
        {
            Sheet(Row(), Empty(), Row(code: "P-2", email: "second@example.org", adminEmail: "second.admin@example.org", pastor: null));

            var validation = await Validate();

            Assert.Equal(2, validation.TotalRows);
            Assert.Equal([2, 4], validation.Rows.Select(row => row.RowNumber));
        }

        [Fact]
        public async Task ValidateImportAsync_AutomaticIds_TheIdColumnIsIgnoredAndNotRequired()
        {
            _parishes.Options.IsAutoCode = true;
            Sheet(Row(code: null), Row(code: "TYPED", email: "other@example.org", adminEmail: "other.admin@example.org", pastor: null));

            var validation = await Validate();

            Assert.Equal(0, validation.ErrorRows);
            Assert.All(_repository.ReceivedRows, row => Assert.Null(row.Code));
        }

        [Fact]
        public async Task ValidateImportAsync_TypedIdsWithoutAnId_FailsWithIdRequired()
        {
            Sheet(Row(code: null));

            var error = Assert.Single((await Validate()).Errors);

            Assert.Equal((2, "Parish Id", DioceseMessages.ParishCodeRequired), (error.RowNumber, error.Column, error.Message));
        }

        [Fact]
        public async Task ValidateImportAsync_IdLongerThanTheColumn_FailsWithIdTooLong()
        {
            Sheet(Row(code: new string('a', ParishLimits.CodeMaxLength + 1)));

            Assert.Equal(DioceseMessages.CodeTooLong, Assert.Single((await Validate()).Errors).Message);
        }

        [Fact]
        public async Task ValidateImportAsync_IdRepeatedInTheFile_NamesTheFirstRow()
        {
            Sheet(Row(), Row(code: "p-1", email: "second@example.org", adminEmail: "second.admin@example.org", pastor: null));

            var error = Assert.Single((await Validate()).Errors);

            Assert.Equal((3, "Parish Id", "Id Is Already Used In Row 2 Of This File."), (error.RowNumber, error.Column, error.Message));
        }

        [Fact]
        public async Task ValidateImportAsync_NameAndPatronMissingOrTooLong_FailWithTheMatchingMessage()
        {
            Sheet(Row(name: null, patron: null), Row(code: "P-2", name: new string('n', ParishLimits.NameMaxLength + 1), patron: new string('p', ParishLimits.NameMaxLength + 1), email: "b@example.org", adminEmail: "b.admin@example.org", pastor: null));

            var messages = (await Validate()).Errors.Select(error => (error.RowNumber, error.Column, error.Message)).ToArray();

            Assert.Equal([(2, "Parish Name", DioceseMessages.NameRequired), (2, "Patron", DioceseMessages.PatronRequired), (3, "Parish Name", DioceseMessages.NameTooLong), (3, "Patron", DioceseMessages.PatronTooLong)], messages);
        }

        [Fact]
        public async Task ValidateImportAsync_TwoParishesWithTheSameName_AreAllowed()
        {
            Sheet(Row(), Row(code: "P-2", email: "second@example.org", adminEmail: "second.admin@example.org", pastor: null));

            Assert.Equal(0, (await Validate()).ErrorRows);
        }

        [Theory]
        [InlineData("99: Nobody")]
        [InlineData("Central")]
        [InlineData("0")]
        public async Task ValidateImportAsync_VicariateNotInTheList_FailsOnTheVicariateColumn(string vicariate)
        {
            Sheet(Row(vicariate: vicariate));

            var error = Assert.Single((await Validate()).Errors);

            Assert.Equal(("Vicariate Name", DioceseMessages.ImportParishVicariateUnknown), (error.Column, error.Message));
        }

        [Theory]
        [InlineData("4", 4)]
        [InlineData("4: North Vicariate", 4)]
        [InlineData("5:South Vicariate", 5)]
        [InlineData("north vicariate", 4)]
        public async Task ValidateImportAsync_VicariateAsIdIdAndNameOrName_IsAccepted(string vicariate, int expectedId)
        {
            Sheet(Row(vicariate: vicariate));

            await Service().ValidateImportAsync(Upload());

            Assert.Equal(expectedId, Assert.Single(_repository.ReceivedRows).VicariateId);
        }

        [Theory]
        [InlineData("99: Nobody")]
        [InlineData("Mary Smith")]
        [InlineData("0")]
        public async Task ValidateImportAsync_PastorNotInTheList_FailsOnThePastorColumn(string pastor)
        {
            Sheet(Row(pastor: pastor));

            var error = Assert.Single((await Validate()).Errors);

            Assert.Equal(("Pastor", DioceseMessages.ImportParishPastorUnknown), (error.Column, error.Message));
        }

        [Fact]
        public async Task ValidateImportAsync_SamePastorInTwoRows_NamesTheFirstRow()
        {
            Sheet(Row(), Row(code: "P-2", email: "second@example.org", adminEmail: "second.admin@example.org", pastor: "12"));

            var error = Assert.Single((await Validate()).Errors);

            Assert.Equal((3, "Pastor", "Pastor Is Already Used In Row 2 Of This File."), (error.RowNumber, error.Column, error.Message));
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
        public async Task ValidateImportAsync_AddressAndCityMissingOrTooLong_FailWithTheMatchingMessage()
        {
            Sheet(Row(address1: null, city: null), Row(code: "P-2", address1: new string('a', ParishLimits.TextMaxLength + 1), address2: new string('b', ParishLimits.TextMaxLength + 1), city: new string('c', ParishLimits.CityMaxLength + 1), email: "b@example.org", adminEmail: "b.admin@example.org", pastor: null));

            var messages = (await Validate()).Errors.Select(error => (error.RowNumber, error.Column, error.Message)).ToArray();

            Assert.Equal(
                [(2, "Address Line 1", DioceseMessages.AddressLine1Required), (2, "City", DioceseMessages.CityRequired), (3, "Address Line 1", DioceseMessages.AddressTooLong), (3, "Address Line 2", DioceseMessages.AddressTooLong), (3, "City", DioceseMessages.CityTooLong)],
                messages);
        }

        [Theory]
        [InlineData(null, "Country", "Country Is Required.")]
        [InlineData("Atlantis", "Country", "Country Must Be One Of The Country List Worksheet.")]
        public async Task ValidateImportAsync_CountryMissingOrUnknown_Fails(string? country, string column, string message)
        {
            Sheet(Row(country: country));

            var error = Assert.Single((await Validate()).Errors);

            Assert.Equal((column, message), (error.Column, error.Message));
        }

        [Fact]
        public async Task ValidateImportAsync_StateNotOfTheCountry_Fails()
        {
            Sheet(Row(state: "Kerala", country: "United States"));

            var error = Assert.Single((await Validate()).Errors);

            Assert.Equal(("State", DioceseMessages.ImportParishStateUnknown), (error.Column, error.Message));
        }

        [Fact]
        public async Task ValidateImportAsync_StateNameSharedByTwoCountries_IsMatchedInsideTheChosenCountry()
        {
            Sheet(Row(state: "Alabama", country: "India"));

            await Service().ValidateImportAsync(Upload());

            Assert.Equal((4, 2), (Assert.Single(_repository.ReceivedRows).StateId, Assert.Single(_repository.ReceivedRows).CountryId));
        }

        [Fact]
        public async Task ValidateImportAsync_StateMissing_FailsWithStateRequired()
        {
            Sheet(Row(state: null));

            var error = Assert.Single((await Validate()).Errors);

            Assert.Equal(("State", DioceseMessages.StateRequired), (error.Column, error.Message));
        }

        [Fact]
        public async Task ValidateImportAsync_CountryUnknown_DoesNotAlsoReportTheState()
        {
            Sheet(Row(state: "Alabama", country: "Atlantis"));

            Assert.Equal(["Country"], (await Validate()).Errors.Select(error => error.Column));
        }

        [Theory]
        [InlineData(null, "Zip Code Is Required.")]
        [InlineData("1234", "Enter A Valid Zip Code.")]
        [InlineData("12345-12", "Enter A Valid Zip Code.")]
        [InlineData("ABCDE", "Enter A Valid Zip Code.")]
        public async Task ValidateImportAsync_ZipCodeMissingOrWrongFormat_Fails(string? zip, string message)
        {
            Sheet(Row(zip: zip));

            var error = Assert.Single((await Validate()).Errors);

            Assert.Equal(("Zip Code", message), (error.Column, error.Message));
        }

        [Theory]
        [InlineData("12345")]
        [InlineData("12345-6789")]
        public async Task ValidateImportAsync_ZipCodeFiveDigitsOrZipPlusFour_IsAccepted(string zip)
        {
            Sheet(Row(zip: zip));

            Assert.Equal(0, (await Validate()).ErrorRows);
        }

        [Theory]
        [InlineData(null, "Mobile Number Is Required.")]
        [InlineData("555111", "Please Enter Minimum 10 Digits.")]
        public async Task ValidateImportAsync_MobileMissingOrTooShort_Fails(string? mobile, string message)
        {
            Sheet(Row(mobile: mobile));

            var error = Assert.Single((await Validate()).Errors);

            Assert.Equal(("Mobile Number", message), (error.Column, error.Message));
        }

        [Theory]
        [InlineData("5551112222")]
        [InlineData("(555) 111-2222")]
        [InlineData("+1 555 111 2222")]
        public async Task ValidateImportAsync_MobileWithTenOrMoreDigits_IsAccepted(string mobile)
        {
            Sheet(Row(mobile: mobile));

            Assert.Equal(0, (await Validate()).ErrorRows);
        }

        [Fact]
        public async Task ValidateImportAsync_EmailMissingInvalidTooLongOrRepeated_FailsWithTheMatchingMessage()
        {
            Sheet(
                Row(email: null),
                Row(code: "P-2", email: "not-an-email", adminEmail: "b@example.org", pastor: null),
                Row(code: "P-3", email: new string('a', ParishLimits.TextMaxLength) + "@example.org", adminEmail: "c@example.org", pastor: null),
                Row(code: "P-4", email: "dup@example.org", adminEmail: "d@example.org", pastor: null),
                Row(code: "P-5", email: "DUP@example.org", adminEmail: "e@example.org", pastor: null));

            var messages = (await Validate()).Errors.Select(error => (error.RowNumber, error.Message)).ToArray();

            Assert.Equal([(2, DioceseMessages.EmailRequired), (3, DioceseMessages.EmailInvalid), (4, DioceseMessages.EmailTooLong), (6, "Email Is Already Used In Row 5 Of This File.")], messages);
        }

        [Fact]
        public async Task ValidateImportAsync_AdministratorNamesMissingOrInvalid_Fail()
        {
            Sheet(Row(adminFirst: null, adminLast: null), Row(code: "P-2", adminFirst: "Anna123", adminLast: new string('x', ParishLimits.PersonNameMaxLength + 1), email: "b@example.org", adminEmail: "b.admin@example.org", pastor: null));

            var messages = (await Validate()).Errors.Select(error => (error.RowNumber, error.Column, error.Message)).ToArray();

            Assert.Equal(
                [(2, "Administrator First Name", DioceseMessages.FirstNameRequired), (2, "Administrator Last Name", DioceseMessages.LastNameRequired), (3, "Administrator First Name", DioceseMessages.PersonNameInvalid), (3, "Administrator Last Name", DioceseMessages.PersonNameInvalid)],
                messages);
        }

        [Fact]
        public async Task ValidateImportAsync_AdministratorEmailMissingInvalidTooLongOrRepeated_Fails()
        {
            Sheet(
                Row(adminEmail: null),
                Row(code: "P-2", email: "b@example.org", adminEmail: "bad", pastor: null),
                Row(code: "P-3", email: "c@example.org", adminEmail: new string('a', AuthenticationLimits.EmailMaxLength) + "@example.org", pastor: null),
                Row(code: "P-4", email: "d@example.org", adminEmail: "same@example.org", pastor: null),
                Row(code: "P-5", email: "e@example.org", adminEmail: "SAME@example.org", pastor: null));

            var messages = (await Validate()).Errors.Select(error => (error.RowNumber, error.Column, error.Message)).ToArray();

            Assert.Equal(
                [(2, "Administrator Email", DioceseMessages.EmailRequired), (3, "Administrator Email", DioceseMessages.EmailInvalid), (4, "Administrator Email", DioceseMessages.EmailTooLong), (6, "Administrator Email", "Administrator Email Is Already Used In Row 5 Of This File.")],
                messages);
        }

        [Theory]
        [InlineData(null, "Password Is Required.")]
        [InlineData("Ab1!", "New Password Must Be At Least 8 Characters.")]
        [InlineData("password1!", "New Password Must Contain An Upper-Case Letter, A Lower-Case Letter, A Digit And A Special Character.")]
        [InlineData("PASSWORD1!", "New Password Must Contain An Upper-Case Letter, A Lower-Case Letter, A Digit And A Special Character.")]
        [InlineData("Password!!", "New Password Must Contain An Upper-Case Letter, A Lower-Case Letter, A Digit And A Special Character.")]
        [InlineData("Password11", "New Password Must Contain An Upper-Case Letter, A Lower-Case Letter, A Digit And A Special Character.")]
        public async Task ValidateImportAsync_AdministratorPasswordMissingShortOrWeak_Fails(string? password, string message)
        {
            Sheet(Row(adminPassword: password));

            var error = Assert.Single((await Validate()).Errors);

            Assert.Equal(("Administrator Password", message), (error.Column, error.Message));
        }

        [Fact]
        public async Task ValidateImportAsync_AdministratorPasswordLongerThanTheLimit_Fails()
        {
            Sheet(Row(adminPassword: "Aa1!" + new string('x', AuthenticationLimits.PasswordMaxLength)));

            Assert.Equal(DioceseMessages.PasswordTooLong, Assert.Single((await Validate()).Errors).Message);
        }

        [Fact]
        public async Task ValidateImportAsync_ARowWithSeveralErrors_IsOneErrorRowAndEveryErrorIsListed()
        {
            Sheet(Row(name: null, mobile: null, email: null), Row(code: "P-2", email: "fine@example.org", adminEmail: "fine.admin@example.org", pastor: null));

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
            string?[][] rows = [.. Enumerable.Range(1, 250).Select(number => Row(code: $"P{number}", name: null, email: $"p{number}@example.org", adminEmail: $"a{number}@example.org", pastor: null))];
            Sheet(rows);

            var validation = await Validate();

            Assert.Equal(250, validation.ErrorRows);
            Assert.Equal(ParishImportLimits.MaxListedErrors + 1, validation.Errors.Count);
            var note = validation.Errors[^1];
            Assert.Equal((0, string.Empty, DioceseMessages.ImportErrorsCapped), (note.RowNumber, note.Column, note.Message));
        }

        [Fact]
        public async Task ValidateImportAsync_WeakPasswordRow_NeverReturnsAPasswordInTheAnswer()
        {
            Sheet(Row(adminPassword: "Secret-ShortPw", name: null), Row(code: "P-2", adminPassword: "abc", email: "b@example.org", adminEmail: "b.admin@example.org", pastor: null));

            var result = await Service().ValidateImportAsync(Upload());

            string json = CommonMethods.SerializeObject(result);
            Assert.DoesNotContain("Secret-ShortPw", json, StringComparison.Ordinal);
            Assert.DoesNotContain("abc\"", json, StringComparison.Ordinal);
            Assert.DoesNotContain(Password, json, StringComparison.Ordinal);
        }

        #endregion Rows

        #region Checks against the database

        [Fact]
        public async Task ValidateImportAsync_DatabaseReportsUsedValues_AreMappedToTheirColumnsAndMessages()
        {
            Sheet(
                Row(),
                Row(code: "P-2", email: "b@example.org", adminEmail: "b.admin@example.org", pastor: null),
                Row(code: "P-3", email: "c@example.org", adminEmail: "c.admin@example.org", pastor: null),
                Row(code: "P-4", email: "d@example.org", adminEmail: "d.admin@example.org", pastor: null),
                Row(code: "P-5", email: "e@example.org", adminEmail: "e.admin@example.org", pastor: null),
                Row(code: "P-6", email: "f@example.org", adminEmail: "f.admin@example.org", pastor: null));
            _repository.CheckErrors =
            [
                new ParishImportCheckResult { RowNumber = 2, ErrorCode = (int)ParishImportErrorCode.CodeExists },
                new ParishImportCheckResult { RowNumber = 3, ErrorCode = (int)ParishImportErrorCode.EmailExists },
                new ParishImportCheckResult { RowNumber = 4, ErrorCode = (int)ParishImportErrorCode.AdminEmailExists },
                new ParishImportCheckResult { RowNumber = 5, ErrorCode = (int)ParishImportErrorCode.StateNotInCountry },
                new ParishImportCheckResult { RowNumber = 6, ErrorCode = (int)ParishImportErrorCode.VicariateInvalid },
                new ParishImportCheckResult { RowNumber = 7, ErrorCode = (int)ParishImportErrorCode.PastorInvalid }
            ];

            var validation = await Validate();

            Assert.Equal(6, validation.ErrorRows);
            Assert.Equal(
                [
                    (2, "Parish Id", DioceseMessages.ParishCodeExists),
                    (3, "Email", DioceseMessages.ParishEmailExists),
                    (4, "Administrator Email", DioceseMessages.ParishAdminEmailExists),
                    (5, "State", DioceseMessages.StateNotInCountry),
                    (6, "Vicariate Name", DioceseMessages.ParishVicariateInvalid),
                    (7, "Pastor", DioceseMessages.ImportParishPastorInvalid)
                ],
                validation.Errors.Select(error => (error.RowNumber, error.Column, error.Message)).ToArray());
        }

        [Fact]
        public async Task ValidateImportAsync_RowsWithShapeErrors_AreNotSentToTheDatabaseCheck()
        {
            Sheet(Row(name: null), Row(code: "P-2", email: "fine@example.org", adminEmail: "fine.admin@example.org", pastor: null));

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
            Sheet(Row(), Row(code: "P-2", name: "Second", email: "second@example.org", adminEmail: "second.admin@example.org", pastor: null));
            _repository.Outcome = new ParishImportOutcomeResult { ImportedRows = 2 };

            var result = await Service().CommitImportAsync(Upload());

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(DioceseMessages.ImportSaved, result.StatusMessage);
            Assert.Equal(2, Assert.IsType<ParishImportCommitResult>(result.ResultData).ImportedRows);
            Assert.Equal(["St Mary Parish", "Second"], _repository.ReceivedRows.Select(row => row.Name));
        }

        [Fact]
        public async Task CommitImportAsync_ValidFile_TheAnswerDoesNotCarryAnyPassword()
        {
            Sheet(Row());

            var result = await Service().CommitImportAsync(Upload());

            Assert.DoesNotContain(Password, CommonMethods.SerializeObject(result), StringComparison.Ordinal);
        }

        [Fact]
        public async Task CommitImportAsync_FileWithErrors_ReturnsUnprocessableWithTheValidationAndSavesNothing()
        {
            Sheet(Row(), Row(code: "P-2", name: null, email: "b@example.org", adminEmail: "b.admin@example.org", pastor: null));

            var result = await Service().CommitImportAsync(Upload());

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(DioceseMessages.ImportHasErrors, result.StatusMessage);
            Assert.Equal(1, Assert.IsType<ParishImportValidationResult>(result.ResultData).ErrorRows);
            Assert.Equal(1, _repository.Calls);
        }

        [Fact]
        public async Task CommitImportAsync_DatabaseSaysUsedAtCheckTime_ReturnsUnprocessableAndDoesNotCommit()
        {
            Sheet(Row());
            _repository.CheckErrors = [new ParishImportCheckResult { RowNumber = 2, ErrorCode = (int)ParishImportErrorCode.AdminEmailExists }];

            var result = await Service().CommitImportAsync(Upload());

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(1, _repository.Calls);
        }

        [Fact]
        public async Task CommitImportAsync_AnotherUserAddedDataMeanwhile_ReturnsConflict()
        {
            Sheet(Row());
            _repository.Outcome = new ParishImportOutcomeResult { Errors = [new ParishImportCheckResult { RowNumber = 0, ErrorCode = (int)ParishImportErrorCode.CodeExists }] };

            var result = await Service().CommitImportAsync(Upload());

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(DioceseMessages.ImportConflict, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task CommitImportAsync_NothingSavedAndNoError_ReturnsSaveFailed()
        {
            Sheet(Row());
            _repository.Outcome = new ParishImportOutcomeResult { ImportedRows = 0 };

            var result = await Service().CommitImportAsync(Upload());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.SaveFailed, result.StatusMessage);
        }

        [Fact]
        public async Task CommitImportAsync_ProblemWithTheFile_PassesTheRefusalThrough()
        {
            var result = await Service().CommitImportAsync(Upload("parishes.csv"));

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

        [Fact]
        public async Task CommitImportAsync_ValidFile_CopiesThePendingParishesOfTheCallersDiocese()
        {
            Sheet(Row());
            _repository.Outcome = new ParishImportOutcomeResult { ImportedRows = 1 };

            var result = await Service().CommitImportAsync(Upload());

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal("EnqueuePendingParishesAsync:1", Assert.Single(_sync.Calls));
        }

        [Fact]
        public async Task CommitImportAsync_LegacyFailure_StillReturnsCreated()
        {
            Sheet(Row());
            _repository.Outcome = new ParishImportOutcomeResult { ImportedRows = 1 };
            _sync.Result = false;

            var result = await Service().CommitImportAsync(Upload());

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(DioceseMessages.ImportSaved, result.StatusMessage);
        }

        [Fact]
        public async Task CommitImportAsync_NothingSaved_DoesNotCallTheLegacySystem()
        {
            Sheet(Row());
            _repository.Outcome = new ParishImportOutcomeResult { ImportedRows = 0 };

            _ = await Service().CommitImportAsync(Upload());

            Assert.Empty(_sync.Calls);
        }

        #endregion Commit
    }
}
