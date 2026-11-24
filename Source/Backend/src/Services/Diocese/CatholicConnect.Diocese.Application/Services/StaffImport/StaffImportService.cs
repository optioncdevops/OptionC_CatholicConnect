namespace CatholicConnect.Diocese.Application.Services.StaffImport
{
    /// <summary>
    /// Business-logic implementation of IStaffImportService for the Diocese microservice.
    /// Service Responsibility:
    /// - Builds the template, reads the uploaded workbook in memory, validates every row (shape in code; the role, blood group, parish, mission parish, country and state against the form lists; duplicates in the database),
    ///   saves all rows or none, and owns the ResultArgs responses and the logging; the diocese and the user are the signed-in user's. The default password of the commit is never returned or logged.
    /// </summary>
    public class StaffImportService(IStaffImportRepository repository, IStaffRepository staffRepository, IExcelWorkbookService excel, UserContextData userContext, ILogger<StaffImportService> logger): IStaffImportService
    {
        #region GET Methods

        /// <summary>
        /// Builds the Excel template of the import.
        /// </summary>
        /// <remarks>
        /// Purpose: The Download Template step of the import.
        /// Request Flow: StaffImportController.GetStaffTemplate() -> StaffImportService.GetImportTemplateAsync() -> IStaffRepository.GetStaffOptionsAsync() and IExcelWorkbookService.CreateWorkbook().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Builds the workbook in memory (nothing is stored): the Staff worksheet with the headings, the Role List, Blood Group List, Parish List, Mission Parish List, Country List and State List worksheets and the Instructions.
        /// Repository Interaction: Calls IStaffRepository.GetStaffOptionsAsync() for the lists.
        /// Response Details: Success with a FileDownloadResult (.xlsx); UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the workbook.</returns>
        public async Task<ResultArgs> GetImportTemplateAsync()
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var options = await staffRepository.GetStaffOptionsAsync();
                    List<IReadOnlyList<string?>> roleRows = [[StaffImportContent.RoleListHeading]];
                    roleRows.AddRange(options.Roles.Select(role => (IReadOnlyList<string?>)[role.Name]));
                    List<IReadOnlyList<string?>> bloodGroupRows = [[StaffImportContent.BloodGroupListHeading]];
                    bloodGroupRows.AddRange(options.BloodGroups.Select(group => (IReadOnlyList<string?>)[group.Name]));
                    List<IReadOnlyList<string?>> parishRows = [[StaffImportContent.ParishListHeading]];
                    parishRows.AddRange(options.Parishes.Select(parish => (IReadOnlyList<string?>)[$"{parish.Id}: {parish.Name}"]));
                    List<IReadOnlyList<string?>> missionRows = [[.. StaffImportContent.MissionParishListHeadings]];
                    missionRows.AddRange(options.MissionParishes.Select(mission => (IReadOnlyList<string?>)[options.Parishes.FirstOrDefault(parish => parish.Id == mission.ParishId)?.Name, $"{mission.Id}: {mission.Name}"]));
                    List<IReadOnlyList<string?>> countryRows = [[StaffImportContent.CountryListHeading]];
                    countryRows.AddRange(options.Countries.Select(country => (IReadOnlyList<string?>)[country.Name]));
                    List<IReadOnlyList<string?>> stateRows = [[.. StaffImportContent.StateListHeadings]];
                    stateRows.AddRange(options.States.Select(state => (IReadOnlyList<string?>)[options.Countries.FirstOrDefault(country => country.Id == state.CountryId)?.Name, state.Name]));
                    byte[] content = excel.CreateWorkbook(
                    [
                        new ExcelSheetData
                        {
                            Name = StaffImportLimits.StaffSheetName,
                            Rows = [StaffImportLimits.Headings],
                            BoldFirstRow = true,
                            DateColumns = [13],
                            DateRows = StaffImportLimits.MaxDataRows,
                            DateFormat = StaffImportLimits.DateNumberFormat,
                            ColumnWidths = StaffImportLimits.ColumnWidths
                        },
                        new ExcelSheetData { Name = StaffImportLimits.RolesSheetName, Rows = roleRows, BoldFirstRow = true, ColumnWidths = [36] },
                        new ExcelSheetData { Name = StaffImportLimits.BloodGroupsSheetName, Rows = bloodGroupRows, BoldFirstRow = true, ColumnWidths = [20] },
                        new ExcelSheetData { Name = StaffImportLimits.ParishesSheetName, Rows = parishRows, BoldFirstRow = true, ColumnWidths = [48] },
                        new ExcelSheetData { Name = StaffImportLimits.MissionParishesSheetName, Rows = missionRows, BoldFirstRow = true, ColumnWidths = [36, 48] },
                        new ExcelSheetData { Name = StaffImportLimits.CountriesSheetName, Rows = countryRows, BoldFirstRow = true, ColumnWidths = [36] },
                        new ExcelSheetData { Name = StaffImportLimits.StatesSheetName, Rows = stateRows, BoldFirstRow = true, ColumnWidths = [36, 36] },
                        new ExcelSheetData { Name = StaffImportLimits.InstructionsSheetName, Rows = StaffImportContent.Instructions, BoldFirstRow = true, ColumnWidths = [120] }
                    ]);
                    result.ResultData = new FileDownloadResult { Content = content, ContentType = StaffImportLimits.ContentType, FileName = StaffImportLimits.TemplateFileName };
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.StaffImportTemplateFailed, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Reads a workbook and checks every row, without saving anything.
        /// </summary>
        /// <remarks>
        /// Purpose: The shared first half of the validation and the commit.
        /// Request Flow: StaffImportService.ValidateImportAsync() / CommitImportAsync() -> StaffImportService.AnalyzeImportAsync() -> IExcelWorkbookService.ReadFirstSheet() and IStaffImportRepository.CheckRowsAsync().
        /// Validation Details: Refuses the file itself (size, extension, zip signature, headings, row count); checks every row for required values, lengths, dates, formats, repeats inside the file, the role, blood group, parish, mission parish, country and state and, in the database, a code, user name or contact e-mail already used.
        /// Business Logic: The rows keep their worksheet row numbers; blank rows are skipped; the file is read in memory and never stored.
        /// Repository Interaction: Calls IStaffRepository.GetStaffOptionsAsync() and IStaffImportRepository.CheckRowsAsync().
        /// Response Details: A StaffImportAnalysis: a refusal of the file, or the rows with their validation.
        /// </remarks>
        /// <param name="input">The uploaded workbook.</param>
        /// <returns>The analysis of the workbook.</returns>
        public async Task<StaffImportAnalysis> AnalyzeImportAsync(StaffImportDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var analysis = new StaffImportAnalysis();
            if (input.File is null)
            {
                analysis.FileStatusCode = ErrorCodes.BadRequest;
                analysis.FileStatusMessage = DioceseMessages.ImportFileRequired;
                return analysis;
            }

            if (input.File.Length == 0)
            {
                analysis.FileStatusCode = ErrorCodes.BadRequest;
                analysis.FileStatusMessage = DioceseMessages.ImportFileEmpty;
                return analysis;
            }

            if (input.File.Length > StaffImportLimits.MaxFileBytes)
            {
                analysis.FileStatusCode = ErrorCodes.BadRequest;
                analysis.FileStatusMessage = DioceseMessages.ImportFileTooLarge;
                return analysis;
            }

            if (!input.File.FileName.EndsWith(StaffImportLimits.FileExtension, StringComparison.OrdinalIgnoreCase))
            {
                analysis.FileStatusCode = ErrorCodes.BadRequest;
                analysis.FileStatusMessage = DioceseMessages.ImportFileType;
                return analysis;
            }

            using var buffer = new MemoryStream();
            await using (var upload = input.File.OpenReadStream())
            {
                await upload.CopyToAsync(buffer);
            }

            byte[] bytes = buffer.ToArray();
            if (bytes is not [StaffImportLimits.ZipFirstByte, StaffImportLimits.ZipSecondByte, ..])
            {
                analysis.FileStatusCode = ErrorCodes.UnprocessableEntity;
                analysis.FileStatusMessage = DioceseMessages.ImportFileType;
                return analysis;
            }

            buffer.Position = 0;
            var sheet = new ExcelSheetContent();
            try
            {
                sheet = excel.ReadFirstSheet(buffer, StaffImportLimits.MaxSheetRows, StaffImportLimits.ColumnCount);
            }
            catch (InvalidDataException)
            {
                analysis.FileStatusCode = ErrorCodes.UnprocessableEntity;
                analysis.FileStatusMessage = DioceseMessages.ImportFileInvalid;
                return analysis;
            }

            for (int column = 0; column < StaffImportLimits.ColumnCount; column++)
            {
                string heading = sheet.Rows.Count > 0 && sheet.Rows[0].Count > column ? sheet.Rows[0][column]?.Trim() ?? string.Empty : string.Empty;
                if (!string.Equals(heading, StaffImportLimits.Headings[column], StringComparison.OrdinalIgnoreCase) && !(column == StaffImportLimits.ColumnCount - 1 && string.Equals(heading, StaffImportLimits.LegacyMissionParishHeading, StringComparison.OrdinalIgnoreCase)))
                {
                    analysis.FileStatusCode = ErrorCodes.UnprocessableEntity;
                    analysis.FileStatusMessage = string.Format(CultureInfo.InvariantCulture, DioceseMessages.ImportHeadingWrong, (char)('A' + column), StaffImportLimits.Headings[column]);
                    return analysis;
                }
            }

            if (sheet.HasMoreRows)
            {
                analysis.FileStatusCode = ErrorCodes.UnprocessableEntity;
                analysis.FileStatusMessage = DioceseMessages.ImportTooManyRows;
                return analysis;
            }

            var options = await staffRepository.GetStaffOptionsAsync();
            var parishIds = options.Parishes.Select(parish => parish.Id).ToHashSet();
            var missionIds = options.MissionParishes.Select(mission => mission.Id).ToHashSet();
            var statesOfCountry = options.States.ToLookup(state => state.CountryId);
            var today = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(DateLimits.LatestUtcOffsetHours));
            var rows = new List<StaffImportRowDTO>();
            var errors = new List<StaffImportErrorResult>();
            var usable = new List<StaffImportRowDTO>();
            var firstRowOfCode = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            var firstRowOfLogin = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            var firstRowOfContact = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            for (int rowIndex = 1; rowIndex < sheet.Rows.Count; rowIndex++)
            {
                var cells = sheet.Rows[rowIndex];
                string[] texts = new string[StaffImportLimits.ColumnCount];
                for (int column = 0; column < StaffImportLimits.ColumnCount; column++)
                {
                    texts[column] = column < cells.Count ? cells[column]?.Trim() ?? string.Empty : string.Empty;
                }

                if (texts.All(text => text.Length == 0))
                {
                    continue;
                }

                if (rows.Count == StaffImportLimits.MaxDataRows)
                {
                    analysis.FileStatusCode = ErrorCodes.UnprocessableEntity;
                    analysis.FileStatusMessage = DioceseMessages.ImportTooManyRows;
                    return analysis;
                }

                int rowNumber = rowIndex + 1;
                bool rowUsable = true;

                // Staff Id: needed only when the diocese types its ids; ignored when it generates them.
                string code = options.CodeSetting.IsAutoCode ? string.Empty : texts[0];
                if (!options.CodeSetting.IsAutoCode)
                {
                    if (code.Length == 0)
                    {
                        errors.Add(new StaffImportErrorResult { RowNumber = rowNumber, Column = StaffImportContent.CodeColumnName, Message = DioceseMessages.StaffCodeRequired });
                        rowUsable = false;
                    }
                    else if (code.Length > StaffLimits.CodeMaxLength)
                    {
                        errors.Add(new StaffImportErrorResult { RowNumber = rowNumber, Column = StaffImportContent.CodeColumnName, Message = DioceseMessages.StaffCodeTooLong });
                        rowUsable = false;
                    }
                    else if (firstRowOfCode.TryGetValue(code, out int firstCodeRow))
                    {
                        errors.Add(new StaffImportErrorResult { RowNumber = rowNumber, Column = StaffImportContent.CodeColumnName, Message = string.Format(CultureInfo.InvariantCulture, DioceseMessages.ImportCodeRepeated, firstCodeRow) });
                        rowUsable = false;
                    }
                    else
                    {
                        firstRowOfCode[code] = rowNumber;
                    }
                }

                // First Name and Last Name.
                if (texts[1].Length == 0)
                {
                    errors.Add(new StaffImportErrorResult { RowNumber = rowNumber, Column = StaffImportContent.FirstNameColumnName, Message = DioceseMessages.StaffFirstNameRequired });
                    rowUsable = false;
                }
                else if (texts[1].Length > StaffLimits.NameMaxLength)
                {
                    errors.Add(new StaffImportErrorResult { RowNumber = rowNumber, Column = StaffImportContent.FirstNameColumnName, Message = DioceseMessages.StaffFirstNameTooLong });
                    rowUsable = false;
                }

                if (texts[2].Length == 0)
                {
                    errors.Add(new StaffImportErrorResult { RowNumber = rowNumber, Column = StaffImportContent.LastNameColumnName, Message = DioceseMessages.StaffLastNameRequired });
                    rowUsable = false;
                }
                else if (texts[2].Length > StaffLimits.NameMaxLength)
                {
                    errors.Add(new StaffImportErrorResult { RowNumber = rowNumber, Column = StaffImportContent.LastNameColumnName, Message = DioceseMessages.StaffLastNameTooLong });
                    rowUsable = false;
                }

                // Gender: Male or Female.
                byte gender = 0;
                if (texts[3].Length == 0)
                {
                    errors.Add(new StaffImportErrorResult { RowNumber = rowNumber, Column = StaffImportContent.GenderColumnName, Message = DioceseMessages.StaffGenderRequired });
                    rowUsable = false;
                }
                else if (string.Equals(texts[3], StaffImportContent.GenderMale, StringComparison.OrdinalIgnoreCase))
                {
                    gender = (byte)Gender.Male;
                }
                else if (string.Equals(texts[3], StaffImportContent.GenderFemale, StringComparison.OrdinalIgnoreCase))
                {
                    gender = (byte)Gender.Female;
                }
                else
                {
                    errors.Add(new StaffImportErrorResult { RowNumber = rowNumber, Column = StaffImportContent.GenderColumnName, Message = DioceseMessages.ImportStaffGenderInvalid });
                    rowUsable = false;
                }

                // Mobile Number.
                if (texts[4].Length == 0)
                {
                    errors.Add(new StaffImportErrorResult { RowNumber = rowNumber, Column = StaffImportContent.MobileColumnName, Message = DioceseMessages.MobileRequired });
                    rowUsable = false;
                }
                else if (texts[4].Length > StaffLimits.MobileMaxLength || !StaffImportPatterns.Mobile.IsMatch(texts[4]))
                {
                    errors.Add(new StaffImportErrorResult { RowNumber = rowNumber, Column = StaffImportContent.MobileColumnName, Message = DioceseMessages.ImportMobileInvalid });
                    rowUsable = false;
                }

                // Address Line 1, Address Line 2, City.
                if (texts[5].Length == 0)
                {
                    errors.Add(new StaffImportErrorResult { RowNumber = rowNumber, Column = StaffImportContent.AddressLine1ColumnName, Message = DioceseMessages.AddressLine1Required });
                    rowUsable = false;
                }
                else if (texts[5].Length > StaffLimits.AddressMaxLength)
                {
                    errors.Add(new StaffImportErrorResult { RowNumber = rowNumber, Column = StaffImportContent.AddressLine1ColumnName, Message = DioceseMessages.AddressTooLong });
                    rowUsable = false;
                }

                if (texts[6].Length > StaffLimits.AddressMaxLength)
                {
                    errors.Add(new StaffImportErrorResult { RowNumber = rowNumber, Column = StaffImportContent.AddressLine2ColumnName, Message = DioceseMessages.AddressTooLong });
                    rowUsable = false;
                }

                if (texts[7].Length == 0)
                {
                    errors.Add(new StaffImportErrorResult { RowNumber = rowNumber, Column = StaffImportContent.CityColumnName, Message = DioceseMessages.CityRequired });
                    rowUsable = false;
                }
                else if (texts[7].Length > StaffLimits.CityMaxLength)
                {
                    errors.Add(new StaffImportErrorResult { RowNumber = rowNumber, Column = StaffImportContent.CityColumnName, Message = DioceseMessages.CityTooLong });
                    rowUsable = false;
                }

                // Country, then State (a state of that country), both by name.
                int countryId = 0;
                if (texts[10].Length == 0)
                {
                    errors.Add(new StaffImportErrorResult { RowNumber = rowNumber, Column = StaffImportContent.CountryColumnName, Message = DioceseMessages.CountryRequired });
                    rowUsable = false;
                }
                else
                {
                    countryId = options.Countries.FirstOrDefault(country => string.Equals(country.Name, texts[10], StringComparison.OrdinalIgnoreCase))?.Id ?? 0;
                    if (countryId == 0)
                    {
                        errors.Add(new StaffImportErrorResult { RowNumber = rowNumber, Column = StaffImportContent.CountryColumnName, Message = DioceseMessages.ImportParishCountryUnknown });
                        rowUsable = false;
                    }
                }

                int stateId = 0;
                if (texts[8].Length == 0)
                {
                    errors.Add(new StaffImportErrorResult { RowNumber = rowNumber, Column = StaffImportContent.StateColumnName, Message = DioceseMessages.StateRequired });
                    rowUsable = false;
                }
                else if (countryId != 0)
                {
                    stateId = statesOfCountry[countryId].FirstOrDefault(state => string.Equals(state.Name, texts[8], StringComparison.OrdinalIgnoreCase))?.Id ?? 0;
                    if (stateId == 0)
                    {
                        errors.Add(new StaffImportErrorResult { RowNumber = rowNumber, Column = StaffImportContent.StateColumnName, Message = DioceseMessages.ImportParishStateUnknown });
                        rowUsable = false;
                    }
                }

                // Zip Code.
                if (texts[9].Length == 0)
                {
                    errors.Add(new StaffImportErrorResult { RowNumber = rowNumber, Column = StaffImportContent.ZipCodeColumnName, Message = DioceseMessages.ZipCodeRequired });
                    rowUsable = false;
                }
                else if (texts[9].Length > StaffLimits.ZipCodeMaxLength || !StaffImportPatterns.ZipCode.IsMatch(texts[9]))
                {
                    errors.Add(new StaffImportErrorResult { RowNumber = rowNumber, Column = StaffImportContent.ZipCodeColumnName, Message = DioceseMessages.ZipCodeInvalid });
                    rowUsable = false;
                }

                // User Name: the login e-mail, unique in the file.
                if (texts[11].Length == 0)
                {
                    errors.Add(new StaffImportErrorResult { RowNumber = rowNumber, Column = StaffImportContent.UserNameColumnName, Message = DioceseMessages.StaffLoginEmailRequired });
                    rowUsable = false;
                }
                else if (texts[11].Length > StaffLimits.EmailMaxLength)
                {
                    errors.Add(new StaffImportErrorResult { RowNumber = rowNumber, Column = StaffImportContent.UserNameColumnName, Message = DioceseMessages.EmailTooLong });
                    rowUsable = false;
                }
                else if (!new EmailAddressAttribute().IsValid(texts[11]))
                {
                    errors.Add(new StaffImportErrorResult { RowNumber = rowNumber, Column = StaffImportContent.UserNameColumnName, Message = DioceseMessages.EmailInvalid });
                    rowUsable = false;
                }
                else if (firstRowOfLogin.TryGetValue(texts[11], out int firstLoginRow))
                {
                    errors.Add(new StaffImportErrorResult { RowNumber = rowNumber, Column = StaffImportContent.UserNameColumnName, Message = string.Format(CultureInfo.InvariantCulture, DioceseMessages.ImportLoginEmailRepeated, firstLoginRow) });
                    rowUsable = false;
                }
                else
                {
                    firstRowOfLogin[texts[11]] = rowNumber;
                }

                // Role (optional, the Staff role when empty): the name of a role of the Role List worksheet.
                int roleId = StaffLimits.StaffRoleId;
                if (texts[12].Length > 0)
                {
                    roleId = options.Roles.FirstOrDefault(role => string.Equals(role.Name, texts[12], StringComparison.OrdinalIgnoreCase))?.Id ?? 0;
                    if (roleId == 0)
                    {
                        errors.Add(new StaffImportErrorResult { RowNumber = rowNumber, Column = StaffImportContent.RoleColumnName, Message = DioceseMessages.ImportStaffRoleUnknown });
                        rowUsable = false;
                    }
                }

                // Birth Date (optional): not in the future.
                var birthDate = texts[13].Length == 0 ? null : ConversionHelper.ToDateOnlyNull(texts[13], StaffImportLimits.DateFormat);
                if (texts[13].Length > 0 && birthDate is null)
                {
                    errors.Add(new StaffImportErrorResult { RowNumber = rowNumber, Column = StaffImportContent.BirthDateColumnName, Message = DioceseMessages.ImportDateInvalid });
                    rowUsable = false;
                }
                else if (birthDate is not null && birthDate.Value > today)
                {
                    errors.Add(new StaffImportErrorResult { RowNumber = rowNumber, Column = StaffImportContent.BirthDateColumnName, Message = DioceseMessages.StaffBirthDateInFuture });
                    rowUsable = false;
                }

                // Contact Email (optional): unique in the file.
                if (texts[14].Length > 0)
                {
                    if (texts[14].Length > StaffLimits.EmailMaxLength)
                    {
                        errors.Add(new StaffImportErrorResult { RowNumber = rowNumber, Column = StaffImportContent.ContactEmailColumnName, Message = DioceseMessages.EmailTooLong });
                        rowUsable = false;
                    }
                    else if (!new EmailAddressAttribute().IsValid(texts[14]))
                    {
                        errors.Add(new StaffImportErrorResult { RowNumber = rowNumber, Column = StaffImportContent.ContactEmailColumnName, Message = DioceseMessages.EmailInvalid });
                        rowUsable = false;
                    }
                    else if (firstRowOfContact.TryGetValue(texts[14], out int firstContactRow))
                    {
                        errors.Add(new StaffImportErrorResult { RowNumber = rowNumber, Column = StaffImportContent.ContactEmailColumnName, Message = string.Format(CultureInfo.InvariantCulture, DioceseMessages.ImportEmailRepeated, firstContactRow) });
                        rowUsable = false;
                    }
                    else
                    {
                        firstRowOfContact[texts[14]] = rowNumber;
                    }
                }

                // Blood Group (optional): the name of a blood group of the list.
                int bloodGroupId = 0;
                if (texts[15].Length > 0)
                {
                    bloodGroupId = options.BloodGroups.FirstOrDefault(group => string.Equals(group.Name, texts[15], StringComparison.OrdinalIgnoreCase))?.Id ?? 0;
                    if (bloodGroupId == 0)
                    {
                        errors.Add(new StaffImportErrorResult { RowNumber = rowNumber, Column = StaffImportContent.BloodGroupColumnName, Message = DioceseMessages.ImportStaffBloodGroupUnknown });
                        rowUsable = false;
                    }
                }

                // Parish (optional): "7: Holy Cross", "7", or the exact name of a parish that has no namesake.
                int parishId = 0;
                if (texts[16].Length > 0)
                {
                    int parishNumber = ConversionHelper.ToInt32(texts[16].Split(':')[0].Trim());
                    var namesakes = options.Parishes.Where(parish => string.Equals(parish.Name, texts[16], StringComparison.OrdinalIgnoreCase)).ToList();
                    parishId = parishIds.Contains(parishNumber) ? parishNumber : namesakes.Count == 1 ? namesakes[0].Id : 0;
                    if (parishId == 0)
                    {
                        errors.Add(new StaffImportErrorResult { RowNumber = rowNumber, Column = StaffImportContent.ParishColumnName, Message = DioceseMessages.ImportStaffParishUnknown });
                        rowUsable = false;
                    }
                }

                // Mission Parish (optional): the same forms; when a parish is given it must belong to that parish.
                int missionParishId = 0;
                if (texts[17].Length > 0)
                {
                    int missionNumber = ConversionHelper.ToInt32(texts[17].Split(':')[0].Trim());
                    var namesakes = options.MissionParishes.Where(mission => string.Equals(mission.Name, texts[17], StringComparison.OrdinalIgnoreCase) && (parishId == 0 || mission.ParishId == parishId)).ToList();
                    missionParishId = missionIds.Contains(missionNumber) ? missionNumber : namesakes.Count == 1 ? namesakes[0].Id : 0;
                    if (missionParishId == 0 || (parishId != 0 && options.MissionParishes.First(mission => mission.Id == missionParishId).ParishId != parishId))
                    {
                        errors.Add(new StaffImportErrorResult { RowNumber = rowNumber, Column = StaffImportContent.MissionParishColumnName, Message = DioceseMessages.ImportStaffMissionParishUnknown });
                        rowUsable = false;
                    }
                }

                var row = new StaffImportRowDTO
                {
                    RowNumber = rowNumber,
                    Code = code.Length == 0 ? null : code,
                    FirstName = texts[1],
                    LastName = texts[2],
                    Gender = gender,
                    Mobile = texts[4],
                    AddressLine1 = texts[5],
                    AddressLine2 = texts[6].Length == 0 ? null : texts[6],
                    City = texts[7],
                    StateId = stateId,
                    ZipCode = texts[9],
                    CountryId = countryId,
                    LoginEmail = texts[11],
                    RoleId = roleId,
                    BirthDate = birthDate?.ToDateTime(TimeOnly.MinValue),
                    ContactEmail = texts[14].Length == 0 ? null : texts[14],
                    BloodGroupId = bloodGroupId == 0 ? null : bloodGroupId,
                    ParishId = parishId == 0 ? null : parishId,
                    MissionParishId = missionParishId == 0 ? null : missionParishId
                };
                rows.Add(row);
                if (rowUsable)
                {
                    usable.Add(row);
                }
            }

            if (rows.Count == 0)
            {
                analysis.FileStatusCode = ErrorCodes.UnprocessableEntity;
                analysis.FileStatusMessage = DioceseMessages.ImportNoRows;
                return analysis;
            }

            if (usable.Count > 0)
            {
                foreach (var taken in await repository.CheckRowsAsync(usable))
                {
                    var (column, message) = (StaffImportErrorCode)taken.ErrorCode switch
                    {
                        StaffImportErrorCode.LoginEmailExists => (StaffImportContent.UserNameColumnName, DioceseMessages.StaffLoginEmailExists),
                        StaffImportErrorCode.CodeExists => (StaffImportContent.CodeColumnName, DioceseMessages.StaffCodeExists),
                        StaffImportErrorCode.ContactEmailExists => (StaffImportContent.ContactEmailColumnName, DioceseMessages.StaffContactEmailExists),
                        StaffImportErrorCode.StateNotInCountry => (StaffImportContent.StateColumnName, DioceseMessages.StaffStateCountryMismatch),
                        StaffImportErrorCode.RoleInvalid => (StaffImportContent.RoleColumnName, DioceseMessages.StaffRoleInvalid),
                        StaffImportErrorCode.ParishInvalid => (StaffImportContent.ParishColumnName, DioceseMessages.StaffParishInvalid),
                        _ => (string.Empty, ErrorMessages.InternalServerError)
                    };
                    errors.Add(new StaffImportErrorResult { RowNumber = taken.RowNumber, Column = column, Message = message });
                }
            }

            var orderedErrors = errors.OrderBy(error => error.RowNumber).ToList();
            var errorRows = orderedErrors.Select(error => error.RowNumber).ToHashSet();
            if (orderedErrors.Count > StaffImportLimits.MaxListedErrors)
            {
                orderedErrors = [.. orderedErrors.Take(StaffImportLimits.MaxListedErrors), new StaffImportErrorResult { Message = DioceseMessages.ImportErrorsCapped }];
            }

            analysis.Rows = rows;
            analysis.Validation = new StaffImportValidationResult
            {
                TotalRows = rows.Count,
                ValidRows = rows.Count - errorRows.Count,
                ErrorRows = errorRows.Count,
                Rows = [.. rows.Select(row => new StaffImportRowResult { RowNumber = row.RowNumber, Code = row.Code, Name = $"{row.FirstName} {row.LastName}", IsValid = !errorRows.Contains(row.RowNumber) })],
                Errors = orderedErrors
            };
            return analysis;
        }

        /// <summary>
        /// Validates a workbook and reports the errors per row, without saving anything.
        /// </summary>
        /// <remarks>
        /// Purpose: The Validate Data step of the import.
        /// Request Flow: StaffImportController.ValidateStaffImport() -> StaffImportService.ValidateImportAsync() -> StaffImportService.AnalyzeImportAsync().
        /// Validation Details: The request must carry a user; the upload validator ran before the action.
        /// Business Logic: A workbook that can be read is answered 200 even when rows have errors; a problem with the file itself is a 400 or 422.
        /// Repository Interaction: Through AnalyzeImportAsync().
        /// Response Details: Success with a StaffImportValidationResult and "Data Validated Successfully." or "Data Validated With Errors."; BadRequest; UnprocessableEntity; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The uploaded workbook.</param>
        /// <returns>ResultArgs with the validation.</returns>
        public async Task<ResultArgs> ValidateImportAsync(StaffImportDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var analysis = await AnalyzeImportAsync(input);
                    if (analysis.FileStatusCode != 0)
                    {
                        result.StatusCode = analysis.FileStatusCode;
                        result.StatusMessage = analysis.FileStatusMessage;
                    }
                    else
                    {
                        result.ResultData = analysis.Validation;
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = analysis.Validation.ErrorRows == 0 ? DioceseMessages.ImportValidated : DioceseMessages.ImportValidatedWithErrors;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.StaffImportValidateFailed, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Validates a workbook and, when it has no error, saves all its rows as staff members with a sign-in account each.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save Data step of the import.
        /// Request Flow: StaffImportController.CommitStaffImport() -> StaffImportService.CommitImportAsync() -> StaffImportService.AnalyzeImportAsync() and IStaffImportRepository.CommitRowsAsync().
        /// Validation Details: The same checks as the validation, repeated on the file that is sent (the client is not trusted to have validated it); a missing default password is refused.
        /// Business Logic: All rows or none, in one transaction; the procedure re-checks the database at the moment of saving; every account gets the default password, encrypted in SQL Server, never returned or logged.
        /// Repository Interaction: Calls IStaffImportRepository.CommitRowsAsync().
        /// Response Details: Created with the number of rows and "Imported Successfully."; UnprocessableEntity with the validation when the file has errors; Conflict when another user added data meanwhile; BadRequest; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The uploaded workbook and the default password.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> CommitImportAsync(StaffImportCommitDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (string.IsNullOrEmpty(input.DefaultPassword))
                {
                    result.StatusCode = ErrorCodes.BadRequest;
                    result.StatusMessage = DioceseMessages.PasswordRequired;
                }
                else
                {
                    var analysis = await AnalyzeImportAsync(input);
                    if (analysis.FileStatusCode != 0)
                    {
                        result.StatusCode = analysis.FileStatusCode;
                        result.StatusMessage = analysis.FileStatusMessage;
                    }
                    else if (analysis.Validation.ErrorRows > 0)
                    {
                        result.ResultData = analysis.Validation;
                        result.StatusCode = ErrorCodes.UnprocessableEntity;
                        result.StatusMessage = DioceseMessages.ImportHasErrors;
                    }
                    else
                    {
                        var saved = await repository.CommitRowsAsync(analysis.Rows, input.DefaultPassword);
                        (result.StatusCode, result.StatusMessage) = saved.ImportedRows > 0 && saved.Errors.Count == 0 ? (ErrorCodes.Created, DioceseMessages.ImportSaved) : saved.Errors.Count > 0 ? (ErrorCodes.Conflict, DioceseMessages.ImportConflict) : (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed);
                        result.ResultData = saved.ImportedRows > 0 && saved.Errors.Count == 0 ? new StaffImportCommitResult { ImportedRows = saved.ImportedRows } : null;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.StaffImportCommitFailed, userContext.DioceseId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods
    }
}
