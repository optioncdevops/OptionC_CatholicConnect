namespace CatholicConnect.Diocese.Application.Tests.Services.StaffImport
{
    /// <summary>
    /// Tests for <see cref="StaffImportService"/>: the template, every problem with the file itself, every kind of row error (including the lists of the form), the counts, the checks against the
    /// database, that no password is ever read from the file or returned, the all-or-nothing commit with the one default password, its exact status codes and messages, the unauthenticated refusal and
    /// the exception path.
    /// </summary>
    public class StaffImportServiceTests
    {
        private const string DefaultPassword = "Defaultp@ss1";

        private static readonly byte[] _zip = [0x50, 0x4B, 0x03, 0x04];

        private readonly FakeStaffImportRepository _repository = new();
        private readonly FakeStaffRepository _staff = new();
        private readonly FakeExcelWorkbookService _excel = new();

        public StaffImportServiceTests()
        {
            _staff.Options = new StaffOptionsResult
            {
                Roles = [new LookupResult { Id = 7, Name = "Staff" }, new LookupResult { Id = 20, Name = "Coordinator" }],
                BloodGroups = [new LookupResult { Id = 1, Name = "A+" }, new LookupResult { Id = 2, Name = "O-" }],
                Parishes = [new StaffParishOptionResult { Id = 7, Name = "Holy Cross", City = "Town" }, new StaffParishOptionResult { Id = 8, Name = "St Anne", City = "Village" }],
                MissionParishes = [new StaffMissionParishOptionResult { Id = 70, ParishId = 7, Name = "Hill Mission", City = "Hill" }, new StaffMissionParishOptionResult { Id = 71, ParishId = 8, Name = "River Mission", City = "River" }],
                Countries = [new LookupResult { Id = 1, Name = "United States" }, new LookupResult { Id = 2, Name = "India" }],
                States =
                [
                    new StateLookupResult { Id = 1, CountryId = 1, Name = "Alabama" },
                    new StateLookupResult { Id = 2, CountryId = 1, Name = "Alaska" },
                    new StateLookupResult { Id = 3, CountryId = 2, Name = "Kerala" },
                    new StateLookupResult { Id = 4, CountryId = 2, Name = "Alabama" }
                ],
                CodeSetting = new StaffCodeSettingResult { IsAutoCode = false }
            };
        }

        private StaffImportService Service(UserContextData? user = null)
        {
            return new StaffImportService(_repository, _staff, _excel, user ?? TestUsers.SignedIn(), NullLogger<StaffImportService>.Instance);
        }

        private static StaffImportDTO Upload(string fileName = "staff.xlsx", byte[]? bytes = null)
        {
            byte[] content = bytes ?? _zip;
            return new StaffImportDTO { File = new FormFile(new MemoryStream(content), 0, content.Length, "file", fileName) };
        }

        private static StaffImportCommitDTO CommitUpload(string fileName = "staff.xlsx", string? password = DefaultPassword)
        {
            byte[] content = _zip;
            return new StaffImportCommitDTO { File = new FormFile(new MemoryStream(content), 0, content.Length, "file", fileName), DefaultPassword = password, ConfirmPassword = password };
        }

        private static string?[] Header()
        {
            return [.. StaffImportLimits.Headings];
        }

        private static string?[] Empty()
        {
            return new string?[StaffImportLimits.ColumnCount];
        }

        private static string?[] Row(string? code = "S-1", string? first = "Pat", string? last = "Doe", string? gender = "Female", string? mobile = "(555) 111-2222", string? address1 = "1 Main Road", string? address2 = null, string? city = "Springfield", string? state = "Alabama", string? zip = "12345", string? country = "United States", string? userName = "pat@example.org", string? role = null, string? birthDate = null, string? contactEmail = null, string? bloodGroup = null, string? parish = null, string? mission = null)
        {
            return [code, first, last, gender, mobile, address1, address2, city, state, zip, country, userName, role, birthDate, contactEmail, bloodGroup, parish, mission];
        }

        private static string?[] Another(string number, string? userName = null, string? code = null)
        {
            return Row(code: code ?? $"S-{number}", userName: userName ?? $"user{number}@example.org");
        }

        private void Sheet(params string?[][] rows)
        {
            _excel.Content = new ExcelSheetContent { Name = "Staff", Rows = [Header(), .. rows] };
        }

        private async Task<StaffImportValidationResult> Validate()
        {
            var result = await Service().ValidateImportAsync(Upload());
            return Assert.IsType<StaffImportValidationResult>(result.ResultData);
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
            Assert.Equal("StaffTemplate.xlsx", file.FileName);
            Assert.Equal("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", file.ContentType);
        }

        [Fact]
        public async Task GetImportTemplateAsync_SignedIn_BuildsTheEightWorksheetsWithTheListsFilled()
        {
            await Service().GetImportTemplateAsync();

            Assert.Equal(["Staff", "Role List", "Blood Group List", "Parish List", "Cluster List", "Country List", "State List", "Instructions"], _excel.CreatedSheets.Select(sheet => sheet.Name));
            Assert.Equal(StaffImportLimits.Headings, _excel.CreatedSheets[0].Rows[0]);
            Assert.Equal(["Role"], _excel.CreatedSheets[1].Rows[0]);
            Assert.Equal(["Coordinator"], _excel.CreatedSheets[1].Rows[2]);
            Assert.Equal(["O-"], _excel.CreatedSheets[2].Rows[2]);
            Assert.Equal(["7: Holy Cross"], _excel.CreatedSheets[3].Rows[1]);
            Assert.Equal(["Parish", "Cluster"], _excel.CreatedSheets[4].Rows[0]);
            Assert.Equal(["St Anne", "71: River Mission"], _excel.CreatedSheets[4].Rows[2]);
            Assert.Equal(["India"], _excel.CreatedSheets[5].Rows[2]);
            Assert.Equal(["India", "Kerala"], _excel.CreatedSheets[6].Rows[3]);
            Assert.Equal(StaffImportContent.Instructions, _excel.CreatedSheets[7].Rows);
        }

        [Fact]
        public async Task GetImportTemplateAsync_SignedIn_TheBirthDateColumnIsFormattedAsADate()
        {
            await Service().GetImportTemplateAsync();

            Assert.Equal([13], _excel.CreatedSheets[0].DateColumns);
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
            _staff.Throws = true;

            var result = await Service().GetImportTemplateAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public void Headings_HaveNoPasswordColumn()
        {
            Assert.DoesNotContain(StaffImportLimits.Headings, heading => heading.Contains("Password", StringComparison.OrdinalIgnoreCase));
            Assert.Equal(StaffImportLimits.ColumnCount, StaffImportLimits.Headings.Count);
        }

        #endregion Template

        #region The file itself

        [Fact]
        public async Task ValidateImportAsync_NoFile_ReturnsBadRequestFileRequired()
        {
            var result = await Service().ValidateImportAsync(new StaffImportDTO());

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
            var result = await Service().ValidateImportAsync(Upload(bytes: new byte[StaffImportLimits.MaxFileBytes + 1]));

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(DioceseMessages.ImportFileTooLarge, result.StatusMessage);
        }

        [Theory]
        [InlineData("staff.xls")]
        [InlineData("staff.csv")]
        [InlineData("staff")]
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
            Assert.Equal("Heading Of Column B Must Be First Name *.", result.StatusMessage);
        }

        [Fact]
        public async Task ValidateImportAsync_TheLegacyFileWithAPasswordColumn_NamesColumnMAsTheFirstWrongHeading()
        {
            string?[] legacy = [.. Header().Take(12), "Password *", null, null, null, null, null];
            _excel.Content = new ExcelSheetContent { Rows = [legacy, Row()] };

            var result = await Service().ValidateImportAsync(Upload());

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal("Heading Of Column M Must Be Role.", result.StatusMessage);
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
        public async Task ValidateImportAsync_TheOldMissionParishHeading_IsStillAccepted()
        {
            string?[] header = [.. Header()];
            header[^1] = StaffImportLimits.LegacyMissionParishHeading;
            _excel.Content = new ExcelSheetContent { Rows = [header, Row()] };

            var result = await Service().ValidateImportAsync(Upload());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
        }

        [Fact]
        public void Headings_LastColumnIsNamedCluster()
        {
            Assert.Equal("Cluster", StaffImportLimits.Headings[^1]);
        }

        [Fact]
        public async Task ValidateImportAsync_SheetHasMoreRowsThanRead_ReturnsUnprocessableTooManyRows()
        {
            _excel.Content = new ExcelSheetContent { Rows = [Header(), Row()], HasMoreRows = true };

            var result = await Service().ValidateImportAsync(Upload());

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(DioceseMessages.ImportTooManyRows, result.StatusMessage);
            Assert.Equal(StaffImportLimits.MaxSheetRows, _excel.ReadMaxRows);
            Assert.Equal(StaffImportLimits.ColumnCount, _excel.ReadMaxColumns);
        }

        [Fact]
        public async Task ValidateImportAsync_MoreThanAThousandDataRows_ReturnsUnprocessableTooManyRows()
        {
            string?[][] rows = [.. Enumerable.Range(1, StaffImportLimits.MaxDataRows + 1).Select(number => Another(number.ToString(CultureInfo.InvariantCulture)))];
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
            Sheet(Row(), Another("2"));

            var result = await Service().ValidateImportAsync(Upload());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(DioceseMessages.ImportValidated, result.StatusMessage);
            var validation = Assert.IsType<StaffImportValidationResult>(result.ResultData);
            Assert.Equal((2, 2, 0), (validation.TotalRows, validation.ValidRows, validation.ErrorRows));
            Assert.Empty(validation.Errors);
            Assert.Equal([2, 3], validation.Rows.Select(row => row.RowNumber));
            Assert.Equal(["S-1", "S-2"], validation.Rows.Select(row => row.Code));
            Assert.Equal(["Pat Doe", "Pat Doe"], validation.Rows.Select(row => row.Name));
            Assert.Equal(2, _repository.ReceivedRows.Count);
        }

        [Fact]
        public async Task ValidateImportAsync_Row_ValuesAreTrimmedResolvedAndTheListsAreMappedToIds()
        {
            Sheet(Row(code: "  S-1 ", first: "  Pat  ", gender: "MALE", address2: " Flat 2 ", state: "alaska", country: "UNITED STATES", userName: " pat@example.org ", role: "coordinator", birthDate: "1985-04-23", contactEmail: "contact@example.org", bloodGroup: "o-", parish: " 7 : Holy Cross ", mission: "70"));

            await Service().ValidateImportAsync(Upload());

            var row = Assert.Single(_repository.ReceivedRows);
            Assert.Equal("S-1", row.Code);
            Assert.Equal("Pat", row.FirstName);
            Assert.Equal((byte)0, row.Gender);
            Assert.Equal("Flat 2", row.AddressLine2);
            Assert.Equal((2, 1), (row.StateId, row.CountryId));
            Assert.Equal("pat@example.org", row.LoginEmail);
            Assert.Equal(20, row.RoleId);
            Assert.Equal(new DateTime(1985, 4, 23), row.BirthDate);
            Assert.Equal("contact@example.org", row.ContactEmail);
            Assert.Equal(2, row.BloodGroupId);
            Assert.Equal((7, 70), (row.ParishId, row.MissionParishId));
        }

        [Fact]
        public async Task ValidateImportAsync_OptionalColumnsEmpty_AreSentAsNullAndTheStaffRoleIsUsed()
        {
            Sheet(Row());

            await Service().ValidateImportAsync(Upload());

            var row = Assert.Single(_repository.ReceivedRows);
            Assert.Equal(StaffLimits.StaffRoleId, row.RoleId);
            Assert.Null(row.AddressLine2);
            Assert.Null(row.BirthDate);
            Assert.Null(row.ContactEmail);
            Assert.Null(row.BloodGroupId);
            Assert.Null(row.ParishId);
            Assert.Null(row.MissionParishId);
        }

        [Fact]
        public async Task ValidateImportAsync_BlankRowsInTheMiddle_AreSkippedAndRowNumbersAreWorksheetRows()
        {
            Sheet(Row(), Empty(), Another("2"));

            var validation = await Validate();

            Assert.Equal(2, validation.TotalRows);
            Assert.Equal([2, 4], validation.Rows.Select(row => row.RowNumber));
        }

        [Fact]
        public async Task ValidateImportAsync_AutomaticIds_TheIdColumnIsIgnoredAndNotRequired()
        {
            _staff.Options.CodeSetting.IsAutoCode = true;
            Sheet(Row(code: null), Row(code: "TYPED", userName: "other@example.org"));

            var validation = await Validate();

            Assert.Equal(0, validation.ErrorRows);
            Assert.All(_repository.ReceivedRows, row => Assert.Null(row.Code));
        }

        [Fact]
        public async Task ValidateImportAsync_TypedIdsWithoutAnId_FailsWithIdRequired()
        {
            Sheet(Row(code: null));

            var error = Assert.Single((await Validate()).Errors);

            Assert.Equal((2, "Staff Id", DioceseMessages.StaffCodeRequired), (error.RowNumber, error.Column, error.Message));
        }

        [Fact]
        public async Task ValidateImportAsync_IdLongerThanTheColumn_FailsWithIdTooLong()
        {
            Sheet(Row(code: new string('a', StaffLimits.CodeMaxLength + 1)));

            Assert.Equal(DioceseMessages.StaffCodeTooLong, Assert.Single((await Validate()).Errors).Message);
        }

        [Fact]
        public async Task ValidateImportAsync_IdRepeatedInTheFile_NamesTheFirstRow()
        {
            Sheet(Row(), Row(code: "s-1", userName: "second@example.org"));

            var error = Assert.Single((await Validate()).Errors);

            Assert.Equal((3, "Staff Id", "Id Is Already Used In Row 2 Of This File."), (error.RowNumber, error.Column, error.Message));
        }

        [Fact]
        public async Task ValidateImportAsync_NamesMissingOrTooLong_FailWithTheMatchingMessage()
        {
            Sheet(Row(first: null, last: null), Row(code: "S-2", first: new string('f', StaffLimits.NameMaxLength + 1), last: new string('l', StaffLimits.NameMaxLength + 1), userName: "b@example.org"));

            var messages = (await Validate()).Errors.Select(error => (error.RowNumber, error.Column, error.Message)).ToArray();

            Assert.Equal([(2, "First Name", DioceseMessages.StaffFirstNameRequired), (2, "Last Name", DioceseMessages.StaffLastNameRequired), (3, "First Name", DioceseMessages.StaffFirstNameTooLong), (3, "Last Name", DioceseMessages.StaffLastNameTooLong)], messages);
        }

        [Theory]
        [InlineData("Male", 0)]
        [InlineData("female", 1)]
        [InlineData(" FEMALE ", 1)]
        public async Task ValidateImportAsync_GenderMaleOrFemaleInAnyCase_IsMapped(string gender, int expected)
        {
            Sheet(Row(gender: gender));

            await Service().ValidateImportAsync(Upload());

            Assert.Equal((byte)expected, Assert.Single(_repository.ReceivedRows).Gender);
        }

        [Theory]
        [InlineData(null, "Gender Is Required.")]
        [InlineData("M", "Gender Must Be Male Or Female.")]
        [InlineData("Other", "Gender Must Be Male Or Female.")]
        public async Task ValidateImportAsync_GenderMissingOrUnknown_Fails(string? gender, string message)
        {
            Sheet(Row(gender: gender));

            var error = Assert.Single((await Validate()).Errors);

            Assert.Equal(("Gender", message), (error.Column, error.Message));
        }

        [Theory]
        [InlineData(null, "Mobile Number Is Required.")]
        [InlineData("5551112222", "Mobile Number Must Be In The Format (999) 999-9999.")]
        [InlineData("555-111-2222", "Mobile Number Must Be In The Format (999) 999-9999.")]
        public async Task ValidateImportAsync_MobileMissingOrNotInTheFormat_Fails(string? mobile, string message)
        {
            Sheet(Row(mobile: mobile));

            var error = Assert.Single((await Validate()).Errors);

            Assert.Equal(("Mobile Number", message), (error.Column, error.Message));
        }

        [Fact]
        public async Task ValidateImportAsync_MobileInTheFormat_IsAccepted()
        {
            Sheet(Row(mobile: "(555) 111-2222"));

            Assert.Equal(0, (await Validate()).ErrorRows);
        }

        [Fact]
        public async Task ValidateImportAsync_AddressAndCityMissingOrTooLong_FailWithTheMatchingMessage()
        {
            Sheet(Row(address1: null, city: null), Row(code: "S-2", address1: new string('a', StaffLimits.AddressMaxLength + 1), address2: new string('b', StaffLimits.AddressMaxLength + 1), city: new string('c', StaffLimits.CityMaxLength + 1), userName: "b@example.org"));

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

            var row = Assert.Single(_repository.ReceivedRows);
            Assert.Equal((4, 2), (row.StateId, row.CountryId));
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

        [Fact]
        public async Task ValidateImportAsync_UserNameMissingInvalidTooLongOrRepeated_FailsWithTheMatchingMessage()
        {
            Sheet(
                Row(userName: null),
                Row(code: "S-2", userName: "not-an-email"),
                Row(code: "S-3", userName: new string('a', StaffLimits.EmailMaxLength) + "@example.org"),
                Row(code: "S-4", userName: "dup@example.org"),
                Row(code: "S-5", userName: "DUP@example.org"));

            var messages = (await Validate()).Errors.Select(error => (error.RowNumber, error.Column, error.Message)).ToArray();

            Assert.Equal(
                [(2, "User Name", DioceseMessages.StaffLoginEmailRequired), (3, "User Name", DioceseMessages.EmailInvalid), (4, "User Name", DioceseMessages.EmailTooLong), (6, "User Name", "User Name Is Already Used In Row 5 Of This File.")],
                messages);
        }

        [Theory]
        [InlineData("Staff", 7)]
        [InlineData("coordinator", 20)]
        public async Task ValidateImportAsync_RoleByName_IsMappedToTheRoleId(string role, int expectedId)
        {
            Sheet(Row(role: role));

            await Service().ValidateImportAsync(Upload());

            Assert.Equal(expectedId, Assert.Single(_repository.ReceivedRows).RoleId);
        }

        [Theory]
        [InlineData("Admin")]
        [InlineData("Bishop")]
        [InlineData("20")]
        public async Task ValidateImportAsync_RoleNotInTheList_FailsOnTheRoleColumn(string role)
        {
            Sheet(Row(role: role));

            var error = Assert.Single((await Validate()).Errors);

            Assert.Equal(("Role", DioceseMessages.ImportStaffRoleUnknown), (error.Column, error.Message));
        }

        [Theory]
        [InlineData("2001-02-03", 0)]
        [InlineData(null, 0)]
        public async Task ValidateImportAsync_BirthDateValidOrEmpty_IsAccepted(string? birthDate, int errors)
        {
            Sheet(Row(birthDate: birthDate));

            Assert.Equal(errors, (await Validate()).ErrorRows);
        }

        [Theory]
        [InlineData("03/02/2001")]
        [InlineData("2001-13-45")]
        public async Task ValidateImportAsync_BirthDateNotInTheFormat_Fails(string birthDate)
        {
            Sheet(Row(birthDate: birthDate));

            var error = Assert.Single((await Validate()).Errors);

            Assert.Equal(("Birth Date", DioceseMessages.ImportDateInvalid), (error.Column, error.Message));
        }

        [Fact]
        public async Task ValidateImportAsync_BirthDateInTheFuture_Fails()
        {
            Sheet(Row(birthDate: DateTime.UtcNow.AddDays(5).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)));

            Assert.Equal(DioceseMessages.StaffBirthDateInFuture, Assert.Single((await Validate()).Errors).Message);
        }

        [Fact]
        public async Task ValidateImportAsync_ContactEmailInvalidTooLongOrRepeated_FailsWithTheMatchingMessage()
        {
            Sheet(
                Row(contactEmail: "bad"),
                Row(code: "S-2", userName: "b@example.org", contactEmail: new string('a', StaffLimits.EmailMaxLength) + "@example.org"),
                Row(code: "S-3", userName: "c@example.org", contactEmail: "same@example.org"),
                Row(code: "S-4", userName: "d@example.org", contactEmail: "SAME@example.org"));

            var messages = (await Validate()).Errors.Select(error => (error.RowNumber, error.Column, error.Message)).ToArray();

            Assert.Equal(
                [(2, "Contact Email", DioceseMessages.EmailInvalid), (3, "Contact Email", DioceseMessages.EmailTooLong), (5, "Contact Email", "Email Is Already Used In Row 4 Of This File.")],
                messages);
        }

        [Fact]
        public async Task ValidateImportAsync_BloodGroupNotInTheList_Fails()
        {
            Sheet(Row(bloodGroup: "Z+"));

            var error = Assert.Single((await Validate()).Errors);

            Assert.Equal(("Blood Group", DioceseMessages.ImportStaffBloodGroupUnknown), (error.Column, error.Message));
        }

        [Theory]
        [InlineData("7", 7)]
        [InlineData("8: St Anne", 8)]
        [InlineData("holy cross", 7)]
        public async Task ValidateImportAsync_ParishAsIdIdAndNameOrName_IsAccepted(string parish, int expectedId)
        {
            Sheet(Row(parish: parish));

            await Service().ValidateImportAsync(Upload());

            Assert.Equal(expectedId, Assert.Single(_repository.ReceivedRows).ParishId);
        }

        [Theory]
        [InlineData("99: Nobody")]
        [InlineData("Cathedral")]
        public async Task ValidateImportAsync_ParishNotInTheList_Fails(string parish)
        {
            Sheet(Row(parish: parish));

            var error = Assert.Single((await Validate()).Errors);

            Assert.Equal(("Parish", DioceseMessages.ImportStaffParishUnknown), (error.Column, error.Message));
        }

        [Fact]
        public async Task ValidateImportAsync_ParishNameSharedByTwoParishes_IsAmbiguousUnlessGivenAsAnId()
        {
            _staff.Options.Parishes.Add(new StaffParishOptionResult { Id = 9, Name = "Holy Cross", City = "Other Town" });
            Sheet(Row(parish: "Holy Cross"), Row(code: "S-2", userName: "b@example.org", parish: "9: Holy Cross"));

            var validation = await Validate();

            Assert.Equal([2], validation.Errors.Select(error => error.RowNumber));
            Assert.Equal(9, _repository.ReceivedRows.Single().ParishId);
        }

        [Fact]
        public async Task ValidateImportAsync_MissionParishOfTheChosenParish_IsAccepted()
        {
            Sheet(Row(parish: "8", mission: "71: River Mission"));

            await Service().ValidateImportAsync(Upload());

            var row = Assert.Single(_repository.ReceivedRows);
            Assert.Equal((8, 71), (row.ParishId, row.MissionParishId));
        }

        [Fact]
        public async Task ValidateImportAsync_MissionParishOfAnotherParish_Fails()
        {
            Sheet(Row(parish: "7", mission: "71"));

            var error = Assert.Single((await Validate()).Errors);

            Assert.Equal(("Cluster", DioceseMessages.ImportStaffMissionParishUnknown), (error.Column, error.Message));
        }

        [Fact]
        public async Task ValidateImportAsync_MissionParishNotInTheList_Fails()
        {
            Sheet(Row(mission: "99: Nobody"));

            var error = Assert.Single((await Validate()).Errors);

            Assert.Equal(("Cluster", DioceseMessages.ImportStaffMissionParishUnknown), (error.Column, error.Message));
        }

        [Fact]
        public async Task ValidateImportAsync_MissionParishWithoutAParish_IsAccepted()
        {
            Sheet(Row(mission: "Hill Mission"));

            await Service().ValidateImportAsync(Upload());

            Assert.Equal(70, Assert.Single(_repository.ReceivedRows).MissionParishId);
        }

        [Fact]
        public async Task ValidateImportAsync_ARowWithSeveralErrors_IsOneErrorRowAndEveryErrorIsListed()
        {
            Sheet(Row(first: null, mobile: null, userName: null), Another("2"));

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
            string?[][] rows = [.. Enumerable.Range(1, 250).Select(number => Row(code: $"S{number}", first: null, userName: $"u{number}@example.org"))];
            Sheet(rows);

            var validation = await Validate();

            Assert.Equal(250, validation.ErrorRows);
            Assert.Equal(StaffImportLimits.MaxListedErrors + 1, validation.Errors.Count);
            var note = validation.Errors[^1];
            Assert.Equal((0, string.Empty, DioceseMessages.ImportErrorsCapped), (note.RowNumber, note.Column, note.Message));
        }

        [Fact]
        public async Task ValidateImportAsync_AnyFile_NeverReadsOrReturnsAPassword()
        {
            Sheet(Row(), Row(code: "S-2", userName: "b@example.org", first: null));

            var result = await Service().ValidateImportAsync(Upload());

            string json = CommonMethods.SerializeObject(result);
            Assert.DoesNotContain("assword", json, StringComparison.Ordinal);
            Assert.Null(_repository.ReceivedPassword);
        }

        #endregion Rows

        #region Checks against the database

        [Fact]
        public async Task ValidateImportAsync_DatabaseReportsUsedValues_AreMappedToTheirColumnsAndMessages()
        {
            Sheet(Row(), Another("2"), Another("3"), Another("4"), Another("5"), Another("6"));
            _repository.CheckErrors =
            [
                new StaffImportCheckResult { RowNumber = 2, ErrorCode = (int)StaffImportErrorCode.LoginEmailExists },
                new StaffImportCheckResult { RowNumber = 3, ErrorCode = (int)StaffImportErrorCode.CodeExists },
                new StaffImportCheckResult { RowNumber = 4, ErrorCode = (int)StaffImportErrorCode.ContactEmailExists },
                new StaffImportCheckResult { RowNumber = 5, ErrorCode = (int)StaffImportErrorCode.StateNotInCountry },
                new StaffImportCheckResult { RowNumber = 6, ErrorCode = (int)StaffImportErrorCode.RoleInvalid },
                new StaffImportCheckResult { RowNumber = 7, ErrorCode = (int)StaffImportErrorCode.ParishInvalid }
            ];

            var validation = await Validate();

            Assert.Equal(6, validation.ErrorRows);
            Assert.Equal(
                [
                    (2, "User Name", DioceseMessages.StaffLoginEmailExists),
                    (3, "Staff Id", DioceseMessages.StaffCodeExists),
                    (4, "Contact Email", DioceseMessages.StaffContactEmailExists),
                    (5, "State", DioceseMessages.StaffStateCountryMismatch),
                    (6, "Role", DioceseMessages.StaffRoleInvalid),
                    (7, "Parish", DioceseMessages.StaffParishInvalid)
                ],
                validation.Errors.Select(error => (error.RowNumber, error.Column, error.Message)).ToArray());
        }

        [Fact]
        public async Task ValidateImportAsync_RowsWithShapeErrors_AreNotSentToTheDatabaseCheck()
        {
            Sheet(Row(first: null), Another("2"));

            await Service().ValidateImportAsync(Upload());

            Assert.Equal([3], _repository.ReceivedRows.Select(row => row.RowNumber));
        }

        [Fact]
        public async Task ValidateImportAsync_EveryRowHasAShapeError_DoesNotCallTheDatabaseCheck()
        {
            Sheet(Row(first: null));

            await Service().ValidateImportAsync(Upload());

            Assert.Equal(0, _repository.Calls);
        }

        #endregion Checks against the database

        #region Validate

        [Fact]
        public async Task ValidateImportAsync_RowErrors_AnswersSuccessWithValidatedWithErrors()
        {
            Sheet(Row(first: null));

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
        public async Task CommitImportAsync_ValidFile_SavesAllRowsWithTheDefaultPasswordAndReturnsCreated()
        {
            Sheet(Row(), Another("2"));
            _repository.Outcome = new StaffImportOutcomeResult { ImportedRows = 2 };

            var result = await Service().CommitImportAsync(CommitUpload());

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(DioceseMessages.ImportSaved, result.StatusMessage);
            Assert.Equal(2, Assert.IsType<StaffImportCommitResult>(result.ResultData).ImportedRows);
            Assert.Equal(["pat@example.org", "user2@example.org"], _repository.ReceivedRows.Select(row => row.LoginEmail));
            Assert.Equal(DefaultPassword, _repository.ReceivedPassword);
        }

        [Fact]
        public async Task CommitImportAsync_ValidFile_TheAnswerDoesNotCarryThePassword()
        {
            Sheet(Row());

            var result = await Service().CommitImportAsync(CommitUpload());

            Assert.DoesNotContain(DefaultPassword, CommonMethods.SerializeObject(result), StringComparison.Ordinal);
        }

        [Fact]
        public async Task CommitImportAsync_ThePasswordIsNeverPartOfTheRows()
        {
            Sheet(Row());

            await Service().CommitImportAsync(CommitUpload());

            Assert.DoesNotContain(DefaultPassword, CommonMethods.SerializeObject(_repository.ReceivedRows), StringComparison.Ordinal);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        public async Task CommitImportAsync_NoDefaultPassword_ReturnsBadRequestAndSavesNothing(string? password)
        {
            Sheet(Row());

            var result = await Service().CommitImportAsync(CommitUpload(password: password));

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(DioceseMessages.PasswordRequired, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task CommitImportAsync_FileWithErrors_ReturnsUnprocessableWithTheValidationAndSavesNothing()
        {
            Sheet(Row(), Row(code: "S-2", first: null, userName: "b@example.org"));

            var result = await Service().CommitImportAsync(CommitUpload());

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(DioceseMessages.ImportHasErrors, result.StatusMessage);
            Assert.Equal(1, Assert.IsType<StaffImportValidationResult>(result.ResultData).ErrorRows);
            Assert.Equal(1, _repository.Calls);
            Assert.Null(_repository.ReceivedPassword);
        }

        [Fact]
        public async Task CommitImportAsync_DatabaseSaysUsedAtCheckTime_ReturnsUnprocessableAndDoesNotCommit()
        {
            Sheet(Row());
            _repository.CheckErrors = [new StaffImportCheckResult { RowNumber = 2, ErrorCode = (int)StaffImportErrorCode.LoginEmailExists }];

            var result = await Service().CommitImportAsync(CommitUpload());

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(1, _repository.Calls);
        }

        [Fact]
        public async Task CommitImportAsync_AnotherUserAddedDataMeanwhile_ReturnsConflict()
        {
            Sheet(Row());
            _repository.Outcome = new StaffImportOutcomeResult { Errors = [new StaffImportCheckResult { RowNumber = 0, ErrorCode = (int)StaffImportErrorCode.LoginEmailExists }] };

            var result = await Service().CommitImportAsync(CommitUpload());

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(DioceseMessages.ImportConflict, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task CommitImportAsync_NothingSavedAndNoError_ReturnsSaveFailed()
        {
            Sheet(Row());
            _repository.Outcome = new StaffImportOutcomeResult { ImportedRows = 0 };

            var result = await Service().CommitImportAsync(CommitUpload());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.SaveFailed, result.StatusMessage);
        }

        [Fact]
        public async Task CommitImportAsync_ProblemWithTheFile_PassesTheRefusalThrough()
        {
            var result = await Service().CommitImportAsync(CommitUpload("staff.csv"));

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(DioceseMessages.ImportFileType, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task CommitImportAsync_NoUser_ReturnsUnAuthorizedWithoutSaving()
        {
            Sheet(Row());

            var result = await Service(TestUsers.Anonymous()).CommitImportAsync(CommitUpload());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task CommitImportAsync_RepositoryThrows_ReturnsInternalServerErrorWithoutThePassword()
        {
            Sheet(Row());
            _repository.Throws = true;

            var result = await Service().CommitImportAsync(CommitUpload());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.DoesNotContain(DefaultPassword, CommonMethods.SerializeObject(result), StringComparison.Ordinal);
        }

        #endregion Commit
    }
}
