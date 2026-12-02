namespace CatholicConnect.Donor.Application.Services.DonorImport
{
    /// <summary>
    /// Business-logic implementation of IDonorImportService for the Donor microservice (PHASE.md 2.4, D-A.20, D-A.40).
    /// Service Responsibility:
    /// - Builds the template and reads the upload through IExcelWorkbookService (in memory; nothing is stored), checks every row with the one
    ///   rule set of the import (shared by Validate and Commit, so a commit never trusts the preview), asks the repository for the e-mail
    ///   statuses, maps the outcomes to catalog messages and explicit status codes, and logs failures. The organisation and the user are the
    ///   token's (in the repository), never a value of the request.
    /// </summary>
    public class DonorImportService(IDonorImportRepository repository, ILookupRepository lookupRepository, IExcelWorkbookService excel, UserContextData userContext, ILogger<DonorImportService> logger): IDonorImportService
    {
        private const string FirstNameField = "firstName";
        private const string LastNameField = "lastName";
        private const string GenderField = "gender";
        private const string EmailField = "email";
        private const string DateOfBirthField = "dateOfBirth";
        private const string PhoneNumberField = "phoneNumber";
        private const string JoinDateField = "joinDate";
        private const string PhysicalAddress1Field = "physicalAddress1";
        private const string PhysicalAddress2Field = "physicalAddress2";
        private const string PhysicalCityField = "physicalCity";
        private const string PhysicalStateField = "physicalState";
        private const string PhysicalZipCodeField = "physicalZipCode";
        private const string PhysicalCountryField = "physicalCountry";
        private const string HomeNumberField = "homeNumber";
        private const string WorkNumberField = "workNumber";
        private const string EducationLevelField = "educationLevel";
        private const string CollegeAttendedField = "collegeAttended";
        private const string HighSchoolAttendedField = "highSchoolAttended";
        private const string OccupationField = "occupation";
        private const string InterestsField = "interests";

        private static readonly CompositeFormat _emailRepeatedFormat = CompositeFormat.Parse(DonorMessages.ImportEmailRepeated);

        #region GET Methods

        /// <summary>
        /// Builds the import template.
        /// </summary>
        /// <remarks>
        /// Purpose: The Download Template step (legacy export-donors served a stored file; now built in memory).
        /// Request Flow: DonorImportController.GetTemplate() -> DonorImportService.GetTemplateAsync() -> ILookupRepository.GetCountriesAsync(),
        /// IExcelWorkbookService.CreateWorkbook().
        /// Validation Details: None.
        /// Business Logic: Worksheet "Donors": the 20 headers of DonorImportLimits.Headers in bold, the Date of Birth and Join Date columns
        /// formatted mm/dd/yyyy for 2,000 rows, the column widths. Worksheet "Countries": the names the Physical Country column accepts (review
        /// 2026-12-01). The download name is chosen by the page (organisation name, id and time).
        /// Repository Interaction: Calls ILookupRepository.GetCountriesAsync() (Donor.usp_Lookup_Get).
        /// Response Details: Success with a FileDownloadResult (DonorImport.xlsx); InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs with the file.</returns>
        public async Task<ResultArgs> GetTemplateAsync()
        {
            var result = new ResultArgs();
            try
            {
                var countries = await lookupRepository.GetCountriesAsync();
                List<IReadOnlyList<string?>> countryRows = [[DonorImportLimits.CountriesHeader]];
                countryRows.AddRange(countries.Select(country => (IReadOnlyList<string?>)[country.Name]));
                byte[] content = excel.CreateWorkbook(
                [
                    new ExcelSheetData
                    {
                        Name = DonorImportLimits.SheetName,
                        Rows = [DonorImportLimits.Headers],
                        BoldFirstRow = true,
                        DateColumns = DonorImportLimits.DateColumns,
                        DateRows = DonorImportLimits.MaxDataRows,
                        DateFormat = DonorImportLimits.DateNumberFormat,
                        ColumnWidths = DonorImportLimits.ColumnWidths
                    },
                    new ExcelSheetData
                    {
                        Name = DonorImportLimits.CountriesSheetName,
                        Rows = countryRows,
                        BoldFirstRow = true,
                        ColumnWidths = DonorImportLimits.CountriesColumnWidths
                    }
                ]);
                result.ResultData = new FileDownloadResult { Content = content, ContentType = DonorImportLimits.ContentType, FileName = DonorImportLimits.TemplateFileName };
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.ImportFailed, userContext.OrganizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the revert list.
        /// </summary>
        /// <remarks>
        /// Purpose: The Revert Last Import dialog (legacy fetch-revert-donor-details, which took the organisation from the browser and deleted
        /// list rows on a read).
        /// Request Flow: DonorImportController.GetRevertList() -> DonorImportService.GetRevertListAsync() -> IDonorImportRepository.GetRevertListAsync().
        /// Validation Details: DonorImportQueryDTOValidator ran before the action.
        /// Business Logic: Passes the query as given; an empty page is a success (the page hides the button then).
        /// Repository Interaction: Calls IDonorImportRepository.GetRevertListAsync() (Donor.usp_DonorImport_Manage ActionId 3).
        /// Response Details: Success with "Data Retrieved Successfully." and a PagedResult; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">Paging, search and sort.</param>
        /// <returns>ResultArgs with the page.</returns>
        public async Task<ResultArgs> GetRevertListAsync(DonorImportQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                result.ResultData = await repository.GetRevertListAsync(query);
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.RevertFailed, userContext.OrganizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Reads an uploaded workbook and checks every row; nothing is saved.
        /// </summary>
        /// <remarks>
        /// Purpose: The Upload and Preview steps (legacy UploadDonorFiles + get-imported-user-details, which stored the file in a public folder,
        /// staged the rows in dbo.ImportedUserDetails and parsed dates with the server culture).
        /// Request Flow: DonorImportController.Validate() -> DonorImportService.ValidateAsync() -> IExcelWorkbookService.ReadFirstSheet(), AnalyzeAsync().
        /// Validation Details: DonorImportFileDTOValidator ran before the action (required, .xlsx, at most 2 MB). Here: the content must be a zip
        /// package Excel can open, the first row must hold the 20 headers of the template in order (case and spaces ignored), and there must be
        /// 1 to 2,000 data rows. Each row is checked by the import rules (CheckRow).
        /// Business Logic: Rows whose 20 cells are all empty are skipped; the row number is the worksheet row.
        /// Repository Interaction: Through AnalyzeAsync (the states and the countries once, the e-mail statuses once).
        /// Response Details: Success "Data Validated Successfully." or "Data Validated With Errors." with a DonorImportValidationResult; BadRequest
        /// with the file's message; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The workbook.</param>
        /// <returns>ResultArgs with the preview.</returns>
        public async Task<ResultArgs> ValidateAsync(DonorImportFileDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var (rows, fileMessage) = await ReadWorkbookAsync(input.File);
                if (fileMessage is not null)
                {
                    result.StatusCode = ErrorCodes.BadRequest;
                    result.StatusMessage = fileMessage;
                }
                else
                {
                    var validation = await AnalyzeAsync(rows);
                    result.ResultData = validation;
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = validation.ErrorCount == 0 ? DonorMessages.ImportValidated : DonorMessages.ImportValidatedWithErrors;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.ImportFailed, userContext.OrganizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Validates the edited rows again and imports them in one transaction.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save step (legacy user-details-import, which posted $-joined columns, the organisation and the creator from the browser,
        /// built the work number from the home number and mailed generated passwords).
        /// Request Flow: DonorImportController.Commit() -> DonorImportService.CommitAsync() -> AnalyzeAsync() -> IDonorImportRepository.CommitAsync().
        /// Validation Details: DonorImportCommitDTOValidator ran before the action (1 to 2,000 rows). Every row is checked again with the same
        /// rules as Validate, the e-mail statuses included; empty rows are skipped.
        /// Business Logic: A row with an error saves nothing and answers 422 with every row and its errors; otherwise the typed rows go to the
        /// procedure in one call (new accounts without a password, existing accounts join, deleted members restored, members skipped). No mail.
        /// Repository Interaction: Through AnalyzeAsync, then IDonorImportRepository.CommitAsync() (Donor.usp_DonorImport_Manage ActionId 2).
        /// Response Details: Success "Imported Successfully." with { createdCount, joinedCount, skippedCount }; UnprocessableEntity "Correct The
        /// Rows With Errors Before Saving." with a DonorImportValidationResult; BadRequest "The Workbook Has No Donors."; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The rows.</param>
        /// <returns>ResultArgs with the counts.</returns>
        public async Task<ResultArgs> CommitAsync(DonorImportCommitDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var rows = new List<DonorImportRowDTO>();
                for (int index = 0; index < input.Rows.Count; index++)
                {
                    var row = input.Rows[index];
                    if (row is null || IsEmpty(row))
                    {
                        continue;
                    }

                    if (row.RowNumber <= 0)
                    {
                        row.RowNumber = index + 2;
                    }

                    rows.Add(row);
                }

                if (rows.Count == 0)
                {
                    result.StatusCode = ErrorCodes.BadRequest;
                    result.StatusMessage = DonorMessages.ImportNoRows;
                    return result;
                }

                var records = new List<DonorImportRecord>();
                var validation = await AnalyzeAsync(rows, records);
                if (validation.ErrorCount > 0)
                {
                    result.ResultData = validation;
                    result.StatusCode = ErrorCodes.UnprocessableEntity;
                    result.StatusMessage = DonorMessages.ImportHasErrors;
                }
                else
                {
                    var saved = await repository.CommitAsync(records);
                    if ((DirectoryOutcome)saved.Outcome == DirectoryOutcome.Done)
                    {
                        result.ResultData = saved;
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = DonorMessages.ImportSaved;
                    }
                    else
                    {
                        result.StatusCode = ErrorCodes.InternalServerError;
                        result.StatusMessage = ErrorMessages.SaveFailed;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.ImportFailed, userContext.OrganizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Reverts the last import of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The Revert button (legacy revert-donor-details: a GET that hard-deleted accounts with a cursor and no transaction).
        /// Request Flow: DonorImportController.Revert() -> DonorImportService.RevertAsync() -> IDonorImportRepository.RevertAsync().
        /// Validation Details: None.
        /// Business Logic: Outcomes: Done Success; NotFound (nothing left to revert) NotFound; any other code InternalServerError.
        /// Repository Interaction: Calls IDonorImportRepository.RevertAsync() (Donor.usp_DonorImport_Manage ActionId 4).
        /// Response Details: Success "Reverted Successfully." with { outcome, revertedCount }; NotFound "No Record Found."; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> RevertAsync()
        {
            var result = new ResultArgs();
            try
            {
                var reverted = await repository.RevertAsync();
                var outcome = (DirectoryOutcome)reverted.Outcome;
                if (outcome == DirectoryOutcome.Done)
                {
                    result.ResultData = reverted;
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = DonorMessages.ImportReverted;
                }
                else if (outcome == DirectoryOutcome.NotFound)
                {
                    result.StatusCode = ErrorCodes.NotFound;
                    result.StatusMessage = ErrorMessages.NoRecordFound;
                }
                else
                {
                    result.StatusCode = ErrorCodes.InternalServerError;
                    result.StatusMessage = ErrorMessages.SaveFailed;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.RevertFailed, userContext.OrganizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region Helpers

        /// <summary>
        /// Reads the data rows of an uploaded workbook, or names what is wrong with the file.
        /// </summary>
        /// <param name="file">The upload.</param>
        /// <returns>The rows as text with their worksheet row number, or the message of the file problem.</returns>
        private async Task<(List<DonorImportRowDTO> Rows, string? FileMessage)> ReadWorkbookAsync(IFormFile? file)
        {
            if (file is null || file.Length == 0)
            {
                return ([], DonorMessages.ImportFileRequired);
            }

            if (file.Length > DonorImportLimits.MaxFileBytes)
            {
                return ([], DonorMessages.ImportFileTooLarge);
            }

            if (!string.Equals(Path.GetExtension(file.FileName), DonorImportLimits.FileExtension, StringComparison.OrdinalIgnoreCase))
            {
                return ([], DonorMessages.ImportFileType);
            }

            using var buffer = new MemoryStream();
            await using (var upload = file.OpenReadStream())
            {
                await upload.CopyToAsync(buffer);
            }

            byte[] bytes = buffer.ToArray();
            if (bytes is not [DonorImportLimits.ZipFirstByte, DonorImportLimits.ZipSecondByte, ..])
            {
                return ([], DonorMessages.ImportFileType);
            }

            buffer.Position = 0;
            ExcelSheetContent sheet;
            try
            {
                sheet = excel.ReadFirstSheet(buffer, DonorImportLimits.MaxSheetRows, DonorImportLimits.ColumnCount);
            }
            catch (InvalidDataException)
            {
                return ([], DonorMessages.ImportFileInvalid);
            }

            if (sheet.Rows.Count == 0 || !HeadersMatch(sheet.Rows[0]))
            {
                return ([], DonorMessages.ImportHeadersInvalid);
            }

            if (sheet.HasMoreRows)
            {
                return ([], DonorMessages.ImportTooManyRows);
            }

            var rows = new List<DonorImportRowDTO>();
            for (int rowIndex = 1; rowIndex < sheet.Rows.Count; rowIndex++)
            {
                var cells = sheet.Rows[rowIndex];
                string Cell(int column)
                {
                    return column < cells.Count ? cells[column]?.Trim() ?? string.Empty : string.Empty;
                }

                var row = new DonorImportRowDTO
                {
                    RowNumber = rowIndex + 1,
                    FirstName = Cell(0),
                    LastName = Cell(1),
                    Gender = Cell(2),
                    Email = Cell(3),
                    DateOfBirth = Cell(4),
                    PhoneNumber = Cell(5),
                    JoinDate = Cell(6),
                    PhysicalAddress1 = Cell(7),
                    PhysicalAddress2 = Cell(8),
                    PhysicalCity = Cell(9),
                    PhysicalState = Cell(10),
                    PhysicalZipCode = Cell(11),
                    PhysicalCountry = Cell(12),
                    HomeNumber = Cell(13),
                    WorkNumber = Cell(14),
                    EducationLevel = Cell(15),
                    CollegeAttended = Cell(16),
                    HighSchoolAttended = Cell(17),
                    Occupation = Cell(18),
                    Interests = Cell(19)
                };
                if (IsEmpty(row))
                {
                    continue;
                }

                if (rows.Count == DonorImportLimits.MaxDataRows)
                {
                    return ([], DonorMessages.ImportTooManyRows);
                }

                rows.Add(row);
            }

            return rows.Count == 0 ? ([], DonorMessages.ImportNoRows) : (rows, null);
        }

        /// <summary>
        /// Tells whether the first worksheet row holds the headers of the template, in order (case and every space ignored).
        /// </summary>
        /// <param name="header">The first row.</param>
        /// <returns>True when every header matches.</returns>
        internal static bool HeadersMatch(IReadOnlyList<string?> header)
        {
            if (header.Count < DonorImportLimits.ColumnCount)
            {
                return false;
            }

            for (int column = 0; column < DonorImportLimits.ColumnCount; column++)
            {
                if (!string.Equals(Squeeze(header[column]), Squeeze(DonorImportLimits.Headers[column]), StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Checks every row (the rules of PHASE.md 2.4), the e-mails unique in the rows and their status in the organisation.
        /// </summary>
        /// <param name="rows">The rows as text.</param>
        /// <param name="records">When given, receives the typed rows (filled only when no row has an error).</param>
        /// <returns>The rows with their normalised text, status and errors, and the counts.</returns>
        private async Task<DonorImportValidationResult> AnalyzeAsync(List<DonorImportRowDTO> rows, List<DonorImportRecord>? records = null)
        {
            var states = (await lookupRepository.GetStatesAsync()).Select(state => state.Code).Where(code => !string.IsNullOrWhiteSpace(code)).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var countries = new Dictionary<string, LookupResult>(StringComparer.OrdinalIgnoreCase);
            foreach (var country in await lookupRepository.GetCountriesAsync())
            {
                countries.TryAdd(country.Name.Trim(), country);
                if (!string.IsNullOrWhiteSpace(country.Code))
                {
                    countries.TryAdd(country.Code.Trim(), country);
                }
            }

            var today = DateOnly.FromDateTime(DateTime.Today);
            var checkedRows = new List<(DonorImportRowResult Row, DonorImportRecord? Record)>(rows.Count);
            var firstRowOfEmail = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (var row in rows)
            {
                var (preview, record) = CheckRow(row, states, countries, today);
                if (!preview.Errors.Exists(error => error.Field == EmailField))
                {
                    if (firstRowOfEmail.TryGetValue(preview.Email!, out int firstRow))
                    {
                        preview.Errors.Add(new ErrorDetail(EmailField, string.Format(CultureInfo.InvariantCulture, _emailRepeatedFormat, firstRow)));
                    }
                    else
                    {
                        firstRowOfEmail[preview.Email!] = preview.RowNumber;
                    }
                }

                checkedRows.Add((preview, record));
            }

            if (firstRowOfEmail.Count > 0)
            {
                var statuses = (await repository.GetEmailStatusesAsync([.. firstRowOfEmail.Keys])).ToDictionary(status => status.Email, status => (DonorImportEmailStatus)status.Status, StringComparer.OrdinalIgnoreCase);
                foreach (var (preview, _) in checkedRows)
                {
                    if (preview.Errors.Exists(error => error.Field == EmailField) || !statuses.TryGetValue(preview.Email!, out var status))
                    {
                        continue;
                    }

                    preview.EmailStatus = status.ToString();
                    if (status == DonorImportEmailStatus.Unavailable)
                    {
                        preview.Errors.Add(new ErrorDetail(EmailField, DonorMessages.AccountUnavailable));
                    }
                }
            }

            var validation = new DonorImportValidationResult { Rows = [.. checkedRows.Select(item => item.Row)] };
            validation.ErrorCount = validation.Rows.Count(row => row.Errors.Count > 0);
            validation.ValidCount = validation.Rows.Count - validation.ErrorCount;
            if (records is not null && validation.ErrorCount == 0)
            {
                records.AddRange(checkedRows.Select(item => item.Record!));
            }

            return validation;
        }

        /// <summary>
        /// Checks one row and normalises its text: names, gender, e-mail, dates, phone numbers, address, state, zip, country and the free texts.
        /// </summary>
        /// <param name="row">The row as text.</param>
        /// <param name="states">The known state abbreviations.</param>
        /// <param name="countries">The enabled countries by name and by code (case ignored).</param>
        /// <param name="today">Today (the date of birth must be before it).</param>
        /// <returns>The preview row with its errors, and the typed row when the row has no error.</returns>
        internal static (DonorImportRowResult Preview, DonorImportRecord? Record) CheckRow(DonorImportRowDTO row, IReadOnlySet<string> states, IReadOnlyDictionary<string, LookupResult> countries, DateOnly today)
        {
            var errors = new List<ErrorDetail>();
            string firstName = Text(row.FirstName);
            string lastName = Text(row.LastName);
            string email = Text(row.Email);
            Required(errors, firstName, AuthenticationLimits.NameMaxLength, FirstNameField, DonorMessages.FirstNameRequired, DonorMessages.FirstNameTooLong);
            Required(errors, lastName, AuthenticationLimits.NameMaxLength, LastNameField, DonorMessages.LastNameRequired, DonorMessages.LastNameTooLong);
            Letters(errors, firstName, FirstNameField, DonorMessages.FirstNameNoDigits);
            Letters(errors, lastName, LastNameField, DonorMessages.LastNameNoDigits);

            int gender = ReadGender(row.Gender);
            string genderText = Text(row.Gender);
            if (genderText.Length == 0)
            {
                errors.Add(new ErrorDetail(GenderField, DonorMessages.GenderRequired));
            }
            else if (gender == 0)
            {
                errors.Add(new ErrorDetail(GenderField, DonorMessages.ImportGenderInvalid));
            }
            else
            {
                genderText = gender switch
                {
                    (int)GenderValue.Male => DonorImportLimits.GenderMale,
                    (int)GenderValue.Female => DonorImportLimits.GenderFemale,
                    _ => DonorImportLimits.GenderOthers
                };
            }

            if (email.Length == 0)
            {
                errors.Add(new ErrorDetail(EmailField, DonorMessages.EmailRequired));
            }
            else if (email.Length > AuthenticationLimits.EmailMaxLength)
            {
                errors.Add(new ErrorDetail(EmailField, DonorMessages.EmailTooLong));
            }
            else if (!IsEmail(email))
            {
                errors.Add(new ErrorDetail(EmailField, DonorMessages.EmailInvalid));
            }

            string dateOfBirthText = Text(row.DateOfBirth);
            var dateOfBirth = ReadDate(dateOfBirthText);
            if (dateOfBirthText.Length == 0)
            {
                errors.Add(new ErrorDetail(DateOfBirthField, DonorMessages.DateOfBirthRequired));
            }
            else if (dateOfBirth is null)
            {
                errors.Add(new ErrorDetail(DateOfBirthField, DonorMessages.ImportDateInvalid));
            }
            else if (dateOfBirth.Value >= today)
            {
                errors.Add(new ErrorDetail(DateOfBirthField, DonorMessages.DateOfBirthInFuture));
            }

            string joinDateText = Text(row.JoinDate);
            var joinDate = ReadDate(joinDateText);
            if (joinDateText.Length > 0 && joinDate is null)
            {
                errors.Add(new ErrorDetail(JoinDateField, DonorMessages.ImportDateInvalid));
            }

            string phone = Digits(row.PhoneNumber);
            if (Text(row.PhoneNumber).Length == 0)
            {
                errors.Add(new ErrorDetail(PhoneNumberField, DonorMessages.PhoneNumberRequired));
            }
            else if (phone.Length != ProfileLimits.PhoneDigits)
            {
                errors.Add(new ErrorDetail(PhoneNumberField, DonorMessages.PhoneNumberInvalid));
            }

            string home = Digits(row.HomeNumber);
            if (Text(row.HomeNumber).Length > 0 && home.Length != ProfileLimits.PhoneDigits)
            {
                errors.Add(new ErrorDetail(HomeNumberField, DonorMessages.HomeNumberInvalid));
            }

            string work = Digits(row.WorkNumber);
            if (Text(row.WorkNumber).Length > 0 && work.Length != ProfileLimits.PhoneDigits)
            {
                errors.Add(new ErrorDetail(WorkNumberField, DonorMessages.WorkNumberInvalid));
            }

            string address1 = Text(row.PhysicalAddress1);
            string address2 = Text(row.PhysicalAddress2);
            string city = Text(row.PhysicalCity);
            string state = Text(row.PhysicalState).ToUpperInvariant();
            string zip = Text(row.PhysicalZipCode);
            Optional(errors, address1, ProfileLimits.AddressMaxLength, PhysicalAddress1Field, DonorMessages.AddressTooLong);
            Optional(errors, address2, ProfileLimits.AddressMaxLength, PhysicalAddress2Field, DonorMessages.AddressTooLong);
            Optional(errors, city, ProfileLimits.CityMaxLength, PhysicalCityField, DonorMessages.CityTooLong);
            Letters(errors, city, PhysicalCityField, DonorMessages.CityNoDigits);
            if (state.Length > 0 && !states.Contains(state))
            {
                errors.Add(new ErrorDetail(PhysicalStateField, DonorMessages.ImportStateInvalid));
            }

            if (zip.Length > 0 && !Regex.IsMatch(zip, ProfileLimits.ZipCodePattern, RegexOptions.None, TimeSpan.FromSeconds(1)))
            {
                errors.Add(new ErrorDetail(PhysicalZipCodeField, DonorMessages.ZipCodeInvalid));
            }

            string countryText = Text(row.PhysicalCountry);
            countries.TryGetValue(countryText, out var country);
            if (countryText.Length > 0 && country is null)
            {
                errors.Add(new ErrorDetail(PhysicalCountryField, DonorMessages.ImportCountryInvalid));
            }

            string education = Text(row.EducationLevel);
            string college = Text(row.CollegeAttended);
            string highSchool = Text(row.HighSchoolAttended);
            string occupation = Text(row.Occupation);
            string interests = Text(row.Interests);
            Optional(errors, education, ProfileLimits.EducationLevelMaxLength, EducationLevelField, DonorMessages.EducationLevelTooLong);
            Optional(errors, college, ProfileLimits.CollegeAttendedMaxLength, CollegeAttendedField, DonorMessages.CollegeAttendedTooLong);
            Optional(errors, highSchool, ProfileLimits.HighSchoolAttendedMaxLength, HighSchoolAttendedField, DonorMessages.HighSchoolAttendedTooLong);
            Optional(errors, occupation, ProfileLimits.OccupationMaxLength, OccupationField, DonorMessages.OccupationTooLong);
            Optional(errors, interests, ProfileLimits.InterestsMaxLength, InterestsField, DonorMessages.InterestsTooLong);

            var preview = new DonorImportRowResult
            {
                RowNumber = row.RowNumber,
                FirstName = firstName,
                LastName = lastName,
                Gender = genderText,
                Email = email,
                DateOfBirth = dateOfBirth?.ToString(DonorImportLimits.DateFormat, CultureInfo.InvariantCulture) ?? dateOfBirthText,
                PhoneNumber = phone.Length == ProfileLimits.PhoneDigits ? phone : Text(row.PhoneNumber),
                JoinDate = joinDate?.ToString(DonorImportLimits.DateFormat, CultureInfo.InvariantCulture) ?? joinDateText,
                PhysicalAddress1 = address1,
                PhysicalAddress2 = address2,
                PhysicalCity = city,
                PhysicalState = state,
                PhysicalZipCode = zip,
                PhysicalCountry = country?.Name ?? countryText,
                HomeNumber = home.Length == ProfileLimits.PhoneDigits ? home : Text(row.HomeNumber),
                WorkNumber = work.Length == ProfileLimits.PhoneDigits ? work : Text(row.WorkNumber),
                EducationLevel = education,
                CollegeAttended = college,
                HighSchoolAttended = highSchool,
                Occupation = occupation,
                Interests = interests,
                Errors = errors
            };

            if (errors.Count > 0)
            {
                return (preview, null);
            }

            var record = new DonorImportRecord
            {
                FirstName = firstName,
                LastName = lastName,
                Gender = gender,
                Email = email,
                DateOfBirth = dateOfBirth!.Value,
                PhoneNumber = phone,
                JoinDate = joinDate,
                PhysicalAddress1 = NullIfEmpty(address1),
                PhysicalAddress2 = NullIfEmpty(address2),
                PhysicalCity = NullIfEmpty(city),
                StateAbbr = NullIfEmpty(state),
                PhysicalZipCode = NullIfEmpty(zip),
                CountryId = country?.Id,
                HomeNumber = NullIfEmpty(home),
                WorkNumber = NullIfEmpty(work),
                EducationLevel = NullIfEmpty(education),
                CollegeAttended = NullIfEmpty(college),
                HighSchoolAttended = NullIfEmpty(highSchool),
                Occupation = NullIfEmpty(occupation),
                Interests = NullIfEmpty(interests)
            };
            return (preview, record);
        }

        /// <summary>
        /// Reads a gender: M / Male / 1 is 1, F / Female / 2 is 2, O / Other / Others / 3 is 3 (case ignored); anything else is 0.
        /// </summary>
        /// <param name="text">The cell text.</param>
        /// <returns>The gender, or 0.</returns>
        internal static int ReadGender(string? text)
        {
            return Text(text).ToUpperInvariant() switch
            {
                "M" or "MALE" or "1" => (int)GenderValue.Male,
                "F" or "FEMALE" or "2" => (int)GenderValue.Female,
                "O" or "OTHER" or "OTHERS" or "3" => (int)GenderValue.Others,
                _ => 0
            };
        }

        /// <summary>
        /// Reads a date in the invariant culture: yyyy-MM-dd (a real Excel date as the reader writes it), MM/dd/yyyy or M/d/yyyy text; a year
        /// before 1900 is refused (the columns are datetime).
        /// </summary>
        /// <param name="text">The cell text.</param>
        /// <returns>The date, or null.</returns>
        internal static DateOnly? ReadDate(string? text)
        {
            return DateOnly.TryParseExact(Text(text), DonorImportLimits.AcceptedDateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) && date.Year >= DonorImportLimits.MinYear ? date : null;
        }

        /// <summary>
        /// The digits of a phone number (the mask, spaces and signs removed).
        /// </summary>
        /// <param name="text">The cell text.</param>
        /// <returns>The digits.</returns>
        internal static string Digits(string? text)
        {
            return new string([.. Text(text).Where(char.IsAsciiDigit)]);
        }

        /// <summary>
        /// Tells whether a text is an e-mail address: the one e-mail format of every Donor form (AuthenticationLimits.EmailPattern, the rule the
        /// validators of the other forms apply).
        /// </summary>
        /// <param name="email">The text.</param>
        /// <returns>True for an e-mail address.</returns>
        private static bool IsEmail(string email)
        {
            return Regex.IsMatch(email, AuthenticationLimits.EmailPattern, RegexOptions.None, TimeSpan.FromSeconds(1));
        }

        /// <summary>
        /// Adds the error of a name or city that is given but contains a digit (AuthenticationLimits.NoDigitsPattern, the validators' rule), unless
        /// the field already has an error (one message per field, as the validators' cascade).
        /// </summary>
        private static void Letters(List<ErrorDetail> errors, string text, string field, string message)
        {
            if (text.Length > 0 && !errors.Exists(error => error.Field == field) && !Regex.IsMatch(text, AuthenticationLimits.NoDigitsPattern, RegexOptions.None, TimeSpan.FromSeconds(1)))
            {
                errors.Add(new ErrorDetail(field, message));
            }
        }

        /// <summary>Adds the error of a required text that is missing or too long.</summary>
        private static void Required(List<ErrorDetail> errors, string text, int maxLength, string field, string requiredMessage, string tooLongMessage)
        {
            if (text.Length == 0)
            {
                errors.Add(new ErrorDetail(field, requiredMessage));
            }
            else if (text.Length > maxLength)
            {
                errors.Add(new ErrorDetail(field, tooLongMessage));
            }
        }

        /// <summary>Adds the error of an optional text that is too long (the import never truncates).</summary>
        private static void Optional(List<ErrorDetail> errors, string text, int maxLength, string field, string tooLongMessage)
        {
            if (text.Length > maxLength)
            {
                errors.Add(new ErrorDetail(field, tooLongMessage));
            }
        }

        /// <summary>Tells whether every column of a row is empty.</summary>
        private static bool IsEmpty(DonorImportRowDTO row)
        {
            string?[] cells = [row.FirstName, row.LastName, row.Gender, row.Email, row.DateOfBirth, row.PhoneNumber, row.JoinDate, row.PhysicalAddress1, row.PhysicalAddress2, row.PhysicalCity, row.PhysicalState, row.PhysicalZipCode, row.PhysicalCountry, row.HomeNumber, row.WorkNumber, row.EducationLevel, row.CollegeAttended, row.HighSchoolAttended, row.Occupation, row.Interests];
            return cells.All(string.IsNullOrWhiteSpace);
        }

        /// <summary>The trimmed text, empty for null.</summary>
        private static string Text(string? text)
        {
            return text?.Trim() ?? string.Empty;
        }

        /// <summary>Null for an empty text.</summary>
        private static string? NullIfEmpty(string text)
        {
            return text.Length == 0 ? null : text;
        }

        /// <summary>A header without any white space, for the comparison.</summary>
        private static string Squeeze(string? text)
        {
            return new string([.. (text ?? string.Empty).Where(character => !char.IsWhiteSpace(character))]);
        }

        /// <summary>The gender values of dbo.UserDetails.Gender.</summary>
        private enum GenderValue
        {
            /// <summary>Male.</summary>
            Male = 1,

            /// <summary>Female.</summary>
            Female = 2,

            /// <summary>Others.</summary>
            Others = 3
        }

        #endregion Helpers
    }
}
