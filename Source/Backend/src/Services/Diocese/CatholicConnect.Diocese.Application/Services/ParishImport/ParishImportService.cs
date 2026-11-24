namespace CatholicConnect.Diocese.Application.Services.ParishImport
{
    /// <summary>
    /// Business-logic implementation of IParishImportService for the Diocese microservice.
    /// Service Responsibility:
    /// - Builds the template, reads the uploaded workbook in memory, validates every row (shape in code; the vicariate, pastor, country and state against the form lists; duplicates in the database), saves all rows or none,
    ///   and owns the ResultArgs responses and the logging; the diocese and the user are the signed-in user's. The administrator passwords of the file are never returned or logged.
    /// </summary>
    public class ParishImportService(IParishImportRepository repository, IParishRepository parishRepository, IExcelWorkbookService excel, UserContextData userContext, ILegacySyncQueueService legacySyncQueue, ILogger<ParishImportService> logger): IParishImportService
    {
        #region GET Methods

        /// <summary>
        /// Builds the Excel template of the import.
        /// </summary>
        /// <remarks>
        /// Purpose: The Download Template step of the import.
        /// Request Flow: ParishImportController.GetParishTemplate() -> ParishImportService.GetImportTemplateAsync() -> IParishRepository.GetParishOptionsAsync() and IExcelWorkbookService.CreateWorkbook().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Builds the workbook in memory (nothing is stored): the Parish worksheet with the headings, the Vicariate List, Pastor List (active pastors without a parish, as "Id: Name"), Country List and State List worksheets and the Instructions.
        /// Repository Interaction: Calls IParishRepository.GetParishOptionsAsync() for the lists.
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
                    var options = await parishRepository.GetParishOptionsAsync();
                    List<IReadOnlyList<string?>> vicariateRows = [[ParishImportContent.VicariateListHeading]];
                    vicariateRows.AddRange(options.Vicariates.Select(vicariate => (IReadOnlyList<string?>)[$"{vicariate.Id}: {vicariate.Name}"]));
                    List<IReadOnlyList<string?>> pastorRows = [[ParishImportContent.PastorListHeading]];
                    pastorRows.AddRange(options.FreePastors.Select(pastor => (IReadOnlyList<string?>)[$"{pastor.Id}: {pastor.Name}"]));
                    List<IReadOnlyList<string?>> countryRows = [[ParishImportContent.CountryListHeading]];
                    countryRows.AddRange(options.Countries.Select(country => (IReadOnlyList<string?>)[country.Name]));
                    List<IReadOnlyList<string?>> stateRows = [[.. ParishImportContent.StateListHeadings]];
                    stateRows.AddRange(options.States.Select(state => (IReadOnlyList<string?>)[options.Countries.FirstOrDefault(country => country.Id == state.CountryId)?.Name, state.Name]));
                    byte[] content = excel.CreateWorkbook(
                    [
                        new ExcelSheetData
                        {
                            Name = ParishImportLimits.ParishSheetName,
                            Rows = [ParishImportLimits.Headings],
                            BoldFirstRow = true,
                            DateColumns = [4],
                            DateRows = ParishImportLimits.MaxDataRows,
                            DateFormat = ParishImportLimits.DateNumberFormat,
                            ColumnWidths = ParishImportLimits.ColumnWidths
                        },
                        new ExcelSheetData { Name = ParishImportLimits.VicariatesSheetName, Rows = vicariateRows, BoldFirstRow = true, ColumnWidths = [48] },
                        new ExcelSheetData { Name = ParishImportLimits.PastorsSheetName, Rows = pastorRows, BoldFirstRow = true, ColumnWidths = [48] },
                        new ExcelSheetData { Name = ParishImportLimits.CountriesSheetName, Rows = countryRows, BoldFirstRow = true, ColumnWidths = [36] },
                        new ExcelSheetData { Name = ParishImportLimits.StatesSheetName, Rows = stateRows, BoldFirstRow = true, ColumnWidths = [36, 36] },
                        new ExcelSheetData { Name = ParishImportLimits.InstructionsSheetName, Rows = ParishImportContent.Instructions, BoldFirstRow = true, ColumnWidths = [120] }
                    ]);
                    result.ResultData = new FileDownloadResult { Content = content, ContentType = ParishImportLimits.ContentType, FileName = ParishImportLimits.TemplateFileName };
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.ParishImportTemplateFailed, userContext.DioceseId);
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
        /// Request Flow: ParishImportService.ValidateImportAsync() / CommitImportAsync() -> ParishImportService.AnalyzeImportAsync() -> IExcelWorkbookService.ReadFirstSheet() and IParishImportRepository.CheckRowsAsync().
        /// Validation Details: Refuses the file itself (size, extension, zip signature, headings, row count); checks every row for required values, lengths, dates, formats, repeats inside the file, the vicariate, pastor, country and state and, in the database, an id, e-mail or login already used.
        /// Business Logic: The rows keep their worksheet row numbers; blank rows are skipped; the file is read in memory and never stored; a password is never returned or logged.
        /// Repository Interaction: Calls IParishRepository.GetParishOptionsAsync() and IParishImportRepository.CheckRowsAsync().
        /// Response Details: A ParishImportAnalysis: a refusal of the file, or the rows with their validation.
        /// </remarks>
        /// <param name="input">The uploaded workbook.</param>
        /// <returns>The analysis of the workbook.</returns>
        public async Task<ParishImportAnalysis> AnalyzeImportAsync(ParishImportDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var analysis = new ParishImportAnalysis();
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

            if (input.File.Length > ParishImportLimits.MaxFileBytes)
            {
                analysis.FileStatusCode = ErrorCodes.BadRequest;
                analysis.FileStatusMessage = DioceseMessages.ImportFileTooLarge;
                return analysis;
            }

            if (!input.File.FileName.EndsWith(ParishImportLimits.FileExtension, StringComparison.OrdinalIgnoreCase))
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
            if (bytes is not [ParishImportLimits.ZipFirstByte, ParishImportLimits.ZipSecondByte, ..])
            {
                analysis.FileStatusCode = ErrorCodes.UnprocessableEntity;
                analysis.FileStatusMessage = DioceseMessages.ImportFileType;
                return analysis;
            }

            buffer.Position = 0;
            var sheet = new ExcelSheetContent();
            try
            {
                sheet = excel.ReadFirstSheet(buffer, ParishImportLimits.MaxSheetRows, ParishImportLimits.ColumnCount);
            }
            catch (InvalidDataException)
            {
                analysis.FileStatusCode = ErrorCodes.UnprocessableEntity;
                analysis.FileStatusMessage = DioceseMessages.ImportFileInvalid;
                return analysis;
            }

            for (int column = 0; column < ParishImportLimits.ColumnCount; column++)
            {
                string heading = sheet.Rows.Count > 0 && sheet.Rows[0].Count > column ? sheet.Rows[0][column]?.Trim() ?? string.Empty : string.Empty;
                if (!string.Equals(heading, ParishImportLimits.Headings[column], StringComparison.OrdinalIgnoreCase))
                {
                    analysis.FileStatusCode = ErrorCodes.UnprocessableEntity;
                    analysis.FileStatusMessage = string.Format(CultureInfo.InvariantCulture, DioceseMessages.ImportHeadingWrong, (char)('A' + column), ParishImportLimits.Headings[column]);
                    return analysis;
                }
            }

            if (sheet.HasMoreRows)
            {
                analysis.FileStatusCode = ErrorCodes.UnprocessableEntity;
                analysis.FileStatusMessage = DioceseMessages.ImportTooManyRows;
                return analysis;
            }

            var options = await parishRepository.GetParishOptionsAsync();
            var vicariateIds = options.Vicariates.Select(vicariate => vicariate.Id).ToHashSet();
            var pastorIds = options.FreePastors.Select(pastor => pastor.Id).ToHashSet();
            var statesOfCountry = options.States.ToLookup(state => state.CountryId);
            var today = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(DateLimits.LatestUtcOffsetHours));
            var rows = new List<ParishImportRowDTO>();
            var errors = new List<ParishImportErrorResult>();
            var usable = new List<ParishImportRowDTO>();
            var firstRowOfCode = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            var firstRowOfEmail = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            var firstRowOfAdminEmail = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            var firstRowOfPastor = new Dictionary<int, int>();
            for (int rowIndex = 1; rowIndex < sheet.Rows.Count; rowIndex++)
            {
                var cells = sheet.Rows[rowIndex];
                string[] texts = new string[ParishImportLimits.ColumnCount];
                for (int column = 0; column < ParishImportLimits.ColumnCount; column++)
                {
                    texts[column] = column < cells.Count ? cells[column]?.Trim() ?? string.Empty : string.Empty;
                }

                if (texts.All(text => text.Length == 0))
                {
                    continue;
                }

                if (rows.Count == ParishImportLimits.MaxDataRows)
                {
                    analysis.FileStatusCode = ErrorCodes.UnprocessableEntity;
                    analysis.FileStatusMessage = DioceseMessages.ImportTooManyRows;
                    return analysis;
                }

                int rowNumber = rowIndex + 1;
                bool rowUsable = true;

                // Parish Id: needed only when the diocese types its ids; ignored when it generates them.
                string code = options.IsAutoCode ? string.Empty : texts[0];
                if (!options.IsAutoCode)
                {
                    if (code.Length == 0)
                    {
                        errors.Add(new ParishImportErrorResult { RowNumber = rowNumber, Column = ParishImportContent.CodeColumnName, Message = DioceseMessages.ParishCodeRequired });
                        rowUsable = false;
                    }
                    else if (code.Length > ParishLimits.CodeMaxLength)
                    {
                        errors.Add(new ParishImportErrorResult { RowNumber = rowNumber, Column = ParishImportContent.CodeColumnName, Message = DioceseMessages.CodeTooLong });
                        rowUsable = false;
                    }
                    else if (firstRowOfCode.TryGetValue(code, out int firstCodeRow))
                    {
                        errors.Add(new ParishImportErrorResult { RowNumber = rowNumber, Column = ParishImportContent.CodeColumnName, Message = string.Format(CultureInfo.InvariantCulture, DioceseMessages.ImportCodeRepeated, firstCodeRow) });
                        rowUsable = false;
                    }
                    else
                    {
                        firstRowOfCode[code] = rowNumber;
                    }
                }

                // Parish Name and Patron.
                if (texts[1].Length == 0)
                {
                    errors.Add(new ParishImportErrorResult { RowNumber = rowNumber, Column = ParishImportContent.NameColumnName, Message = DioceseMessages.NameRequired });
                    rowUsable = false;
                }
                else if (texts[1].Length > ParishLimits.NameMaxLength)
                {
                    errors.Add(new ParishImportErrorResult { RowNumber = rowNumber, Column = ParishImportContent.NameColumnName, Message = DioceseMessages.NameTooLong });
                    rowUsable = false;
                }

                if (texts[2].Length == 0)
                {
                    errors.Add(new ParishImportErrorResult { RowNumber = rowNumber, Column = ParishImportContent.PatronColumnName, Message = DioceseMessages.PatronRequired });
                    rowUsable = false;
                }
                else if (texts[2].Length > ParishLimits.NameMaxLength)
                {
                    errors.Add(new ParishImportErrorResult { RowNumber = rowNumber, Column = ParishImportContent.PatronColumnName, Message = DioceseMessages.PatronTooLong });
                    rowUsable = false;
                }

                // Vicariate (optional): "4: Central Vicariate", "4", or the exact name of a vicariate of the list.
                int vicariateId = 0;
                if (texts[3].Length > 0)
                {
                    int vicariateNumber = ConversionHelper.ToInt32(texts[3].Split(':')[0].Trim());
                    vicariateId = vicariateIds.Contains(vicariateNumber) ? vicariateNumber : options.Vicariates.FirstOrDefault(vicariate => string.Equals(vicariate.Name, texts[3], StringComparison.OrdinalIgnoreCase))?.Id ?? 0;
                    if (vicariateId == 0)
                    {
                        errors.Add(new ParishImportErrorResult { RowNumber = rowNumber, Column = ParishImportContent.VicariateColumnName, Message = DioceseMessages.ImportParishVicariateUnknown });
                        rowUsable = false;
                    }
                }

                // Establishment Date (required, the start date of the parish too).
                var established = ConversionHelper.ToDateOnlyNull(texts[4], ParishImportLimits.DateFormat);
                if (texts[4].Length == 0)
                {
                    errors.Add(new ParishImportErrorResult { RowNumber = rowNumber, Column = ParishImportContent.EstablishmentDateColumnName, Message = DioceseMessages.EstablishmentDateRequired });
                    rowUsable = false;
                }
                else if (established is null)
                {
                    errors.Add(new ParishImportErrorResult { RowNumber = rowNumber, Column = ParishImportContent.EstablishmentDateColumnName, Message = DioceseMessages.ImportDateInvalid });
                    rowUsable = false;
                }
                else if (established.Value > today)
                {
                    errors.Add(new ParishImportErrorResult { RowNumber = rowNumber, Column = ParishImportContent.EstablishmentDateColumnName, Message = DioceseMessages.EstablishmentDateInFuture });
                    rowUsable = false;
                }

                // Pastor (optional): "12: Mary Smith" or "12"; one of the pastors without a parish, used by one row only.
                int pastorId = 0;
                if (texts[5].Length > 0)
                {
                    pastorId = ConversionHelper.ToInt32(texts[5].Split(':')[0].Trim());
                    if (!pastorIds.Contains(pastorId))
                    {
                        errors.Add(new ParishImportErrorResult { RowNumber = rowNumber, Column = ParishImportContent.PastorColumnName, Message = DioceseMessages.ImportParishPastorUnknown });
                        rowUsable = false;
                    }
                    else if (firstRowOfPastor.TryGetValue(pastorId, out int firstPastorRow))
                    {
                        errors.Add(new ParishImportErrorResult { RowNumber = rowNumber, Column = ParishImportContent.PastorColumnName, Message = string.Format(CultureInfo.InvariantCulture, DioceseMessages.ImportPastorRepeated, firstPastorRow) });
                        rowUsable = false;
                    }
                    else
                    {
                        firstRowOfPastor[pastorId] = rowNumber;
                    }
                }

                // Address Line 1, Address Line 2, City.
                if (texts[6].Length == 0)
                {
                    errors.Add(new ParishImportErrorResult { RowNumber = rowNumber, Column = ParishImportContent.AddressLine1ColumnName, Message = DioceseMessages.AddressLine1Required });
                    rowUsable = false;
                }
                else if (texts[6].Length > ParishLimits.TextMaxLength)
                {
                    errors.Add(new ParishImportErrorResult { RowNumber = rowNumber, Column = ParishImportContent.AddressLine1ColumnName, Message = DioceseMessages.AddressTooLong });
                    rowUsable = false;
                }

                if (texts[7].Length > ParishLimits.TextMaxLength)
                {
                    errors.Add(new ParishImportErrorResult { RowNumber = rowNumber, Column = ParishImportContent.AddressLine2ColumnName, Message = DioceseMessages.AddressTooLong });
                    rowUsable = false;
                }

                if (texts[8].Length == 0)
                {
                    errors.Add(new ParishImportErrorResult { RowNumber = rowNumber, Column = ParishImportContent.CityColumnName, Message = DioceseMessages.CityRequired });
                    rowUsable = false;
                }
                else if (texts[8].Length > ParishLimits.CityMaxLength)
                {
                    errors.Add(new ParishImportErrorResult { RowNumber = rowNumber, Column = ParishImportContent.CityColumnName, Message = DioceseMessages.CityTooLong });
                    rowUsable = false;
                }

                // Country, then State (a state of that country), both by name.
                int countryId = 0;
                if (texts[10].Length == 0)
                {
                    errors.Add(new ParishImportErrorResult { RowNumber = rowNumber, Column = ParishImportContent.CountryColumnName, Message = DioceseMessages.CountryRequired });
                    rowUsable = false;
                }
                else
                {
                    countryId = options.Countries.FirstOrDefault(country => string.Equals(country.Name, texts[10], StringComparison.OrdinalIgnoreCase))?.Id ?? 0;
                    if (countryId == 0)
                    {
                        errors.Add(new ParishImportErrorResult { RowNumber = rowNumber, Column = ParishImportContent.CountryColumnName, Message = DioceseMessages.ImportParishCountryUnknown });
                        rowUsable = false;
                    }
                }

                int stateId = 0;
                if (texts[9].Length == 0)
                {
                    errors.Add(new ParishImportErrorResult { RowNumber = rowNumber, Column = ParishImportContent.StateColumnName, Message = DioceseMessages.StateRequired });
                    rowUsable = false;
                }
                else if (countryId != 0)
                {
                    stateId = statesOfCountry[countryId].FirstOrDefault(state => string.Equals(state.Name, texts[9], StringComparison.OrdinalIgnoreCase))?.Id ?? 0;
                    if (stateId == 0)
                    {
                        errors.Add(new ParishImportErrorResult { RowNumber = rowNumber, Column = ParishImportContent.StateColumnName, Message = DioceseMessages.ImportParishStateUnknown });
                        rowUsable = false;
                    }
                }

                // Zip Code and Mobile Number.
                if (texts[11].Length == 0)
                {
                    errors.Add(new ParishImportErrorResult { RowNumber = rowNumber, Column = ParishImportContent.ZipCodeColumnName, Message = DioceseMessages.ZipCodeRequired });
                    rowUsable = false;
                }
                else if (texts[11].Length > ParishLimits.ZipCodeMaxLength || !ParishImportPatterns.ZipCode.IsMatch(texts[11]))
                {
                    errors.Add(new ParishImportErrorResult { RowNumber = rowNumber, Column = ParishImportContent.ZipCodeColumnName, Message = DioceseMessages.ZipCodeInvalid });
                    rowUsable = false;
                }

                if (texts[12].Length == 0)
                {
                    errors.Add(new ParishImportErrorResult { RowNumber = rowNumber, Column = ParishImportContent.MobileColumnName, Message = DioceseMessages.MobileRequired });
                    rowUsable = false;
                }
                else if (texts[12].Length > ParishLimits.PhoneMaxLength || !ParishImportPatterns.Mobile.IsMatch(texts[12]))
                {
                    errors.Add(new ParishImportErrorResult { RowNumber = rowNumber, Column = ParishImportContent.MobileColumnName, Message = DioceseMessages.MobileInvalid });
                    rowUsable = false;
                }

                // Email of the parish: unique in the file.
                if (texts[13].Length == 0)
                {
                    errors.Add(new ParishImportErrorResult { RowNumber = rowNumber, Column = ParishImportContent.EmailColumnName, Message = DioceseMessages.EmailRequired });
                    rowUsable = false;
                }
                else if (texts[13].Length > ParishLimits.TextMaxLength)
                {
                    errors.Add(new ParishImportErrorResult { RowNumber = rowNumber, Column = ParishImportContent.EmailColumnName, Message = DioceseMessages.EmailTooLong });
                    rowUsable = false;
                }
                else if (!new EmailAddressAttribute().IsValid(texts[13]))
                {
                    errors.Add(new ParishImportErrorResult { RowNumber = rowNumber, Column = ParishImportContent.EmailColumnName, Message = DioceseMessages.EmailInvalid });
                    rowUsable = false;
                }
                else if (firstRowOfEmail.TryGetValue(texts[13], out int firstEmailRow))
                {
                    errors.Add(new ParishImportErrorResult { RowNumber = rowNumber, Column = ParishImportContent.EmailColumnName, Message = string.Format(CultureInfo.InvariantCulture, DioceseMessages.ImportEmailRepeated, firstEmailRow) });
                    rowUsable = false;
                }
                else
                {
                    firstRowOfEmail[texts[13]] = rowNumber;
                }

                // The parish administrator: names, login e-mail (unique in the file) and password (the rule of the parish form; the value is never put into a message).
                if (texts[14].Length == 0)
                {
                    errors.Add(new ParishImportErrorResult { RowNumber = rowNumber, Column = ParishImportContent.AdminFirstNameColumnName, Message = DioceseMessages.FirstNameRequired });
                    rowUsable = false;
                }
                else if (texts[14].Length > ParishLimits.PersonNameMaxLength || !ParishImportPatterns.PersonName.IsMatch(texts[14]))
                {
                    errors.Add(new ParishImportErrorResult { RowNumber = rowNumber, Column = ParishImportContent.AdminFirstNameColumnName, Message = DioceseMessages.PersonNameInvalid });
                    rowUsable = false;
                }

                if (texts[15].Length == 0)
                {
                    errors.Add(new ParishImportErrorResult { RowNumber = rowNumber, Column = ParishImportContent.AdminLastNameColumnName, Message = DioceseMessages.LastNameRequired });
                    rowUsable = false;
                }
                else if (texts[15].Length > ParishLimits.PersonNameMaxLength || !ParishImportPatterns.PersonName.IsMatch(texts[15]))
                {
                    errors.Add(new ParishImportErrorResult { RowNumber = rowNumber, Column = ParishImportContent.AdminLastNameColumnName, Message = DioceseMessages.PersonNameInvalid });
                    rowUsable = false;
                }

                if (texts[16].Length == 0)
                {
                    errors.Add(new ParishImportErrorResult { RowNumber = rowNumber, Column = ParishImportContent.AdminEmailColumnName, Message = DioceseMessages.EmailRequired });
                    rowUsable = false;
                }
                else if (texts[16].Length > AuthenticationLimits.EmailMaxLength)
                {
                    errors.Add(new ParishImportErrorResult { RowNumber = rowNumber, Column = ParishImportContent.AdminEmailColumnName, Message = DioceseMessages.EmailTooLong });
                    rowUsable = false;
                }
                else if (!new EmailAddressAttribute().IsValid(texts[16]))
                {
                    errors.Add(new ParishImportErrorResult { RowNumber = rowNumber, Column = ParishImportContent.AdminEmailColumnName, Message = DioceseMessages.EmailInvalid });
                    rowUsable = false;
                }
                else if (firstRowOfAdminEmail.TryGetValue(texts[16], out int firstAdminEmailRow))
                {
                    errors.Add(new ParishImportErrorResult { RowNumber = rowNumber, Column = ParishImportContent.AdminEmailColumnName, Message = string.Format(CultureInfo.InvariantCulture, DioceseMessages.ImportAdminEmailRepeated, firstAdminEmailRow) });
                    rowUsable = false;
                }
                else
                {
                    firstRowOfAdminEmail[texts[16]] = rowNumber;
                }

                if (texts[17].Length == 0)
                {
                    errors.Add(new ParishImportErrorResult { RowNumber = rowNumber, Column = ParishImportContent.AdminPasswordColumnName, Message = DioceseMessages.PasswordRequired });
                    rowUsable = false;
                }
                else if (texts[17].Length < AuthenticationLimits.PasswordMinLength)
                {
                    errors.Add(new ParishImportErrorResult { RowNumber = rowNumber, Column = ParishImportContent.AdminPasswordColumnName, Message = DioceseMessages.NewPasswordTooShort });
                    rowUsable = false;
                }
                else if (texts[17].Length > AuthenticationLimits.PasswordMaxLength)
                {
                    errors.Add(new ParishImportErrorResult { RowNumber = rowNumber, Column = ParishImportContent.AdminPasswordColumnName, Message = DioceseMessages.PasswordTooLong });
                    rowUsable = false;
                }
                else if (!ParishImportPatterns.Password.IsMatch(texts[17]))
                {
                    errors.Add(new ParishImportErrorResult { RowNumber = rowNumber, Column = ParishImportContent.AdminPasswordColumnName, Message = DioceseMessages.NewPasswordWeak });
                    rowUsable = false;
                }

                var row = new ParishImportRowDTO
                {
                    RowNumber = rowNumber,
                    Code = code.Length == 0 ? null : code,
                    Name = texts[1],
                    Patron = texts[2],
                    VicariateId = vicariateId == 0 ? null : vicariateId,
                    PastorId = pastorId == 0 ? null : pastorId,
                    EstablishedOn = (established ?? today).ToDateTime(TimeOnly.MinValue),
                    AddressLine1 = texts[6],
                    AddressLine2 = texts[7].Length == 0 ? null : texts[7],
                    City = texts[8],
                    StateId = stateId,
                    CountryId = countryId,
                    ZipCode = texts[11],
                    Mobile = texts[12],
                    Email = texts[13],
                    AdminFirstName = texts[14],
                    AdminLastName = texts[15],
                    AdminEmail = texts[16],
                    AdminPassword = texts[17]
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
                    var (column, message) = (ParishImportErrorCode)taken.ErrorCode switch
                    {
                        ParishImportErrorCode.CodeExists => (ParishImportContent.CodeColumnName, DioceseMessages.ParishCodeExists),
                        ParishImportErrorCode.EmailExists => (ParishImportContent.EmailColumnName, DioceseMessages.ParishEmailExists),
                        ParishImportErrorCode.AdminEmailExists => (ParishImportContent.AdminEmailColumnName, DioceseMessages.ParishAdminEmailExists),
                        ParishImportErrorCode.StateNotInCountry => (ParishImportContent.StateColumnName, DioceseMessages.StateNotInCountry),
                        ParishImportErrorCode.VicariateInvalid => (ParishImportContent.VicariateColumnName, DioceseMessages.ParishVicariateInvalid),
                        ParishImportErrorCode.PastorInvalid => (ParishImportContent.PastorColumnName, DioceseMessages.ImportParishPastorInvalid),
                        _ => (string.Empty, ErrorMessages.InternalServerError)
                    };
                    errors.Add(new ParishImportErrorResult { RowNumber = taken.RowNumber, Column = column, Message = message });
                }
            }

            var orderedErrors = errors.OrderBy(error => error.RowNumber).ToList();
            var errorRows = orderedErrors.Select(error => error.RowNumber).ToHashSet();
            if (orderedErrors.Count > ParishImportLimits.MaxListedErrors)
            {
                orderedErrors = [.. orderedErrors.Take(ParishImportLimits.MaxListedErrors), new ParishImportErrorResult { Message = DioceseMessages.ImportErrorsCapped }];
            }

            analysis.Rows = rows;
            analysis.Validation = new ParishImportValidationResult
            {
                TotalRows = rows.Count,
                ValidRows = rows.Count - errorRows.Count,
                ErrorRows = errorRows.Count,
                Rows = [.. rows.Select(row => new ParishImportRowResult { RowNumber = row.RowNumber, Code = row.Code, Name = row.Name, IsValid = !errorRows.Contains(row.RowNumber) })],
                Errors = orderedErrors
            };
            return analysis;
        }

        /// <summary>
        /// Validates a workbook and reports the errors per row, without saving anything.
        /// </summary>
        /// <remarks>
        /// Purpose: The Validate Data step of the import.
        /// Request Flow: ParishImportController.ValidateParishImport() -> ParishImportService.ValidateImportAsync() -> ParishImportService.AnalyzeImportAsync().
        /// Validation Details: The request must carry a user; the upload validator ran before the action.
        /// Business Logic: A workbook that can be read is answered 200 even when rows have errors; a problem with the file itself is a 400 or 422.
        /// Repository Interaction: Through AnalyzeImportAsync().
        /// Response Details: Success with a ParishImportValidationResult and "Data Validated Successfully." or "Data Validated With Errors."; BadRequest; UnprocessableEntity; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The uploaded workbook.</param>
        /// <returns>ResultArgs with the validation.</returns>
        public async Task<ResultArgs> ValidateImportAsync(ParishImportDTO input)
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
                AppLogger.LogError(logger, ex, DioceseLogMessages.ParishImportValidateFailed, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Validates a workbook and, when it has no error, saves all its rows as parishes with their administrator accounts.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save Data step of the import.
        /// Request Flow: ParishImportController.CommitParishImport() -> ParishImportService.CommitImportAsync() -> ParishImportService.AnalyzeImportAsync() and IParishImportRepository.CommitRowsAsync().
        /// Validation Details: The same checks as the validation, repeated on the file that is sent (the client is not trusted to have validated it).
        /// Business Logic: All rows or none, in one transaction; the procedure re-checks the database at the moment of saving.
        /// Repository Interaction: Calls IParishImportRepository.CommitRowsAsync(); after a successful import, ILegacySyncQueueService.EnqueuePendingParishesAsync() for the caller's diocese (owner decisions O16 and O18: the background worker creates the imported parishes in the legacy school system when the diocese is linked; queueing never changes this answer).
        /// Response Details: Created with the number of rows and "Imported Successfully."; UnprocessableEntity with the validation when the file has errors; Conflict when another user added data meanwhile; BadRequest; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The uploaded workbook.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> CommitImportAsync(ParishImportDTO input)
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
                    else if (analysis.Validation.ErrorRows > 0)
                    {
                        result.ResultData = analysis.Validation;
                        result.StatusCode = ErrorCodes.UnprocessableEntity;
                        result.StatusMessage = DioceseMessages.ImportHasErrors;
                    }
                    else
                    {
                        var saved = await repository.CommitRowsAsync(analysis.Rows);
                        (result.StatusCode, result.StatusMessage) = saved.ImportedRows > 0 && saved.Errors.Count == 0 ? (ErrorCodes.Created, DioceseMessages.ImportSaved) : saved.Errors.Count > 0 ? (ErrorCodes.Conflict, DioceseMessages.ImportConflict) : (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed);
                        result.ResultData = saved.ImportedRows > 0 && saved.Errors.Count == 0 ? new ParishImportCommitResult { ImportedRows = saved.ImportedRows } : null;
                        if (saved.ImportedRows > 0 && saved.Errors.Count == 0)
                        {
                            _ = await legacySyncQueue.EnqueuePendingParishesAsync(userContext.DioceseId);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.ParishImportCommitFailed, userContext.DioceseId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods
    }
}
