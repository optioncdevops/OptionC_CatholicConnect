namespace CatholicConnect.ParishAcutis.Application.Services.LiturgyReadingImport
{
    /// <summary>
    /// Business-logic implementation of ILiturgyReadingImportService for the ParishAcutis microservice.
    /// Service Responsibility:
    /// - Builds the template and reads the upload through IExcelWorkbookService (in memory, nothing is stored), checks every cell, asks the repository which dates are taken, maps the outcomes to catalog
    ///   messages and explicit status codes, and logs failures; the creator of the readings is the signed-in user (in the repository), never a value of the request.
    /// </summary>
    public class LiturgyReadingImportService(ILiturgyReadingImportRepository repository, IExcelWorkbookService excel, UserContextData userContext, ILogger<LiturgyReadingImportService> logger): ILiturgyReadingImportService
    {
        #region GET Methods

        /// <summary>
        /// Builds the import template.
        /// </summary>
        /// <remarks>
        /// Purpose: The Download Template step of the import.
        /// Request Flow: LiturgyReadingController.GetTemplate() -> LiturgyReadingImportService.GetImportTemplate().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Builds a two-worksheet workbook in memory: Reading (the nine headings of LiturgyReadingImportLimits.Headings in bold, 1,000 rows of the date column formatted yyyy-mm-dd, column widths) and Instructions.
        /// Repository Interaction: None; IExcelWorkbookService builds the workbook.
        /// Response Details: Success with a FileDownloadResult (bytes, media type, download name LiturgyReadingTemplate.xlsx); UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the file.</returns>
        public ResultArgs GetImportTemplate()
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
                    byte[] content = excel.CreateWorkbook(
                    [
                        new ExcelSheetData
                        {
                            Name = LiturgyReadingImportLimits.ReadingSheetName,
                            Rows = [LiturgyReadingImportLimits.Headings],
                            BoldFirstRow = true,
                            DateColumns = [1],
                            DateRows = LiturgyReadingImportLimits.MaxDataRows,
                            DateFormat = LiturgyReadingImportLimits.DateNumberFormat,
                            ColumnWidths = LiturgyReadingImportLimits.ColumnWidths
                        },
                        new ExcelSheetData
                        {
                            Name = LiturgyReadingImportLimits.InstructionsSheetName,
                            Rows = LiturgyReadingImportContent.Instructions,
                            BoldFirstRow = true,
                            ColumnWidths = [120]
                        }
                    ]);
                    result.ResultData = new FileDownloadResult { Content = content, ContentType = LiturgyReadingImportLimits.ContentType, FileName = LiturgyReadingImportLimits.TemplateFileName };
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.ImportTemplateFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Reads an uploaded workbook and checks every row, without saving anything.
        /// </summary>
        /// <remarks>
        /// Purpose: The one place that turns a workbook into checked rows, shared by ValidateImportAsync and CommitImportAsync so a commit never trusts an earlier validation.
        /// Request Flow: LiturgyReadingImportService.ValidateImportAsync() or CommitImportAsync() -> LiturgyReadingImportService.AnalyzeImportAsync() -> IExcelWorkbookService.ReadFirstSheet(), ILiturgyReadingImportRepository.GetExistingDatesAsync().
        /// Validation Details: The file must be present, not empty, at most 2 MB, an .xlsx zip package that Excel can open, with the nine headings of the template (case and surrounding spaces ignored), between 1 and 1,000 data rows. Per row: date, title, first reading, alleluia and gospel required; the reading columns at most 20,000 characters and the title 500; the date a real yyyy-MM-dd date (an Excel date cell arrives in that form) in the years 1900 to 2100; no date used twice in the file; no date that already has a reading.
        /// Business Logic: Blank rows are skipped and not counted; the texts are trimmed; the optional texts that are empty become null; every error of every row is collected, ordered by row, and only the first 200 are listed (a closing note says so).
        /// Repository Interaction: Calls ILiturgyReadingImportRepository.GetExistingDatesAsync() once for the rows that have a usable date.
        /// Response Details: A LiturgyImportAnalysis: a problem with the file itself (BadRequest or UnprocessableEntity and its message), or the counts, rows and errors with the typed rows.
        /// </remarks>
        /// <param name="input">The uploaded workbook.</param>
        /// <returns>The analysis of the file.</returns>
        public async Task<LiturgyImportAnalysis> AnalyzeImportAsync(LiturgyReadingImportDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var analysis = new LiturgyImportAnalysis();
            if (input.File is null)
            {
                analysis.FileStatusCode = ErrorCodes.BadRequest;
                analysis.FileStatusMessage = ParishAcutisMessages.ImportFileRequired;
                return analysis;
            }

            if (input.File.Length == 0)
            {
                analysis.FileStatusCode = ErrorCodes.BadRequest;
                analysis.FileStatusMessage = ParishAcutisMessages.ImportFileEmpty;
                return analysis;
            }

            if (input.File.Length > LiturgyReadingImportLimits.MaxFileBytes)
            {
                analysis.FileStatusCode = ErrorCodes.BadRequest;
                analysis.FileStatusMessage = ParishAcutisMessages.ImportFileTooLarge;
                return analysis;
            }

            if (!input.File.FileName.EndsWith(LiturgyReadingImportLimits.FileExtension, StringComparison.OrdinalIgnoreCase))
            {
                analysis.FileStatusCode = ErrorCodes.BadRequest;
                analysis.FileStatusMessage = ParishAcutisMessages.ImportFileType;
                return analysis;
            }

            using var buffer = new MemoryStream();
            await using (var upload = input.File.OpenReadStream())
            {
                await upload.CopyToAsync(buffer);
            }

            byte[] bytes = buffer.ToArray();
            if (bytes is not [LiturgyReadingImportLimits.ZipFirstByte, LiturgyReadingImportLimits.ZipSecondByte, ..])
            {
                analysis.FileStatusCode = ErrorCodes.UnprocessableEntity;
                analysis.FileStatusMessage = ParishAcutisMessages.ImportFileType;
                return analysis;
            }

            // Zip bomb guard: a small upload may unpack to gigabytes. Count the parts and the real unpacked bytes (not the sizes the headers declare) before the workbook is opened.
            bool archiveTooLarge = false;
            try
            {
                using var archive = new System.IO.Compression.ZipArchive(buffer, System.IO.Compression.ZipArchiveMode.Read, leaveOpen: true);
                long unpacked = 0;
                byte[] chunk = new byte[LiturgyReadingImportLimits.InspectBufferBytes];
                archiveTooLarge = archive.Entries.Count > LiturgyReadingImportLimits.MaxArchiveEntries || archive.Entries.Sum(entry => entry.Length) > LiturgyReadingImportLimits.MaxUncompressedBytes;
                foreach (var entry in archive.Entries)
                {
                    if (archiveTooLarge)
                    {
                        break;
                    }

                    await using var entryStream = await entry.OpenAsync();
                    int read;
                    while (!archiveTooLarge && (read = await entryStream.ReadAsync(chunk)) > 0)
                    {
                        unpacked += read;
                        archiveTooLarge = unpacked > LiturgyReadingImportLimits.MaxUncompressedBytes;
                    }
                }
            }
            catch (InvalidDataException)
            {
                analysis.FileStatusCode = ErrorCodes.UnprocessableEntity;
                analysis.FileStatusMessage = ParishAcutisMessages.ImportFileInvalid;
                return analysis;
            }

            if (archiveTooLarge)
            {
                analysis.FileStatusCode = ErrorCodes.UnprocessableEntity;
                analysis.FileStatusMessage = ParishAcutisMessages.LiturgyImportArchiveTooLarge;
                return analysis;
            }

            buffer.Position = 0;
            var sheet = new ExcelSheetContent();
            try
            {
                sheet = excel.ReadFirstSheet(buffer, LiturgyReadingImportLimits.MaxSheetRows, LiturgyReadingImportLimits.ColumnCount);
            }
            catch (InvalidDataException)
            {
                analysis.FileStatusCode = ErrorCodes.UnprocessableEntity;
                analysis.FileStatusMessage = ParishAcutisMessages.ImportFileInvalid;
                return analysis;
            }

            for (int column = 0; column < LiturgyReadingImportLimits.ColumnCount; column++)
            {
                string heading = sheet.Rows.Count > 0 && sheet.Rows[0].Count > column ? sheet.Rows[0][column]?.Trim() ?? string.Empty : string.Empty;
                if (!string.Equals(heading, LiturgyReadingImportLimits.Headings[column], StringComparison.OrdinalIgnoreCase))
                {
                    analysis.FileStatusCode = ErrorCodes.UnprocessableEntity;
                    analysis.FileStatusMessage = string.Format(CultureInfo.InvariantCulture, ParishAcutisMessages.ImportHeadingWrong, (char)('A' + column), LiturgyReadingImportLimits.Headings[column]);
                    return analysis;
                }
            }

            if (sheet.HasMoreRows)
            {
                analysis.FileStatusCode = ErrorCodes.UnprocessableEntity;
                analysis.FileStatusMessage = ParishAcutisMessages.ImportTooManyRows;
                return analysis;
            }

            var rows = new List<LiturgyReadingImportRowDTO>();
            var errors = new List<LiturgyImportErrorResult>();
            var usable = new List<LiturgyReadingImportRowDTO>();
            var firstRowOfDate = new Dictionary<DateOnly, int>();
            for (int rowIndex = 1; rowIndex < sheet.Rows.Count; rowIndex++)
            {
                var cells = sheet.Rows[rowIndex];
                string[] texts = new string[LiturgyReadingImportLimits.ColumnCount];
                for (int column = 0; column < LiturgyReadingImportLimits.ColumnCount; column++)
                {
                    texts[column] = column < cells.Count ? cells[column]?.Trim() ?? string.Empty : string.Empty;
                }

                if (texts.All(text => text.Length == 0))
                {
                    continue;
                }

                if (rows.Count == LiturgyReadingImportLimits.MaxDataRows)
                {
                    analysis.FileStatusCode = ErrorCodes.UnprocessableEntity;
                    analysis.FileStatusMessage = ParishAcutisMessages.ImportTooManyRows;
                    return analysis;
                }

                int rowNumber = rowIndex + 1;
                var date = ConversionHelper.ToDateOnlyNull(texts[0], LiturgyReadingImportLimits.DateFormat);
                bool dateUsable = false;
                if (texts[0].Length == 0)
                {
                    errors.Add(new LiturgyImportErrorResult { RowNumber = rowNumber, Column = LiturgyReadingImportContent.DateColumnName, Message = ParishAcutisMessages.ReadingDateRequired });
                }
                else if (date is null)
                {
                    errors.Add(new LiturgyImportErrorResult { RowNumber = rowNumber, Column = LiturgyReadingImportContent.DateColumnName, Message = ParishAcutisMessages.ImportDateInvalid });
                }
                else if (date.Value.Year is < LiturgyReadingLimits.MinYear or > LiturgyReadingLimits.MaxYear)
                {
                    errors.Add(new LiturgyImportErrorResult { RowNumber = rowNumber, Column = LiturgyReadingImportContent.DateColumnName, Message = ParishAcutisMessages.ReadingDateOutOfRange });
                }
                else if (firstRowOfDate.TryGetValue(date.Value, out int firstRow))
                {
                    errors.Add(new LiturgyImportErrorResult { RowNumber = rowNumber, Column = LiturgyReadingImportContent.DateColumnName, Message = string.Format(CultureInfo.InvariantCulture, ParishAcutisMessages.ImportDateRepeated, firstRow) });
                }
                else
                {
                    firstRowOfDate[date.Value] = rowNumber;
                    dateUsable = true;
                }

                foreach (var rule in LiturgyReadingImportContent.TextRules)
                {
                    if (texts[rule.Index].Length == 0)
                    {
                        if (rule.Required)
                        {
                            errors.Add(new LiturgyImportErrorResult { RowNumber = rowNumber, Column = rule.Name, Message = rule.RequiredMessage });
                        }
                    }
                    else if (texts[rule.Index].Length > rule.MaxLength)
                    {
                        errors.Add(new LiturgyImportErrorResult { RowNumber = rowNumber, Column = rule.Name, Message = rule.TooLongMessage });
                    }
                }

                var row = new LiturgyReadingImportRowDTO
                {
                    RowNumber = rowNumber,
                    LiturgyDate = date,
                    LiturgyTitle = texts[1],
                    FirstReading = texts[2],
                    Psalms = texts[3].Length == 0 ? null : texts[3],
                    SecondReading = texts[4].Length == 0 ? null : texts[4],
                    Alleluia = texts[5],
                    Gospel = texts[6],
                    DayOfSpecial = texts[7].Length == 0 ? null : texts[7],
                    Notes = texts[8].Length == 0 ? null : texts[8]
                };
                rows.Add(row);
                if (dateUsable)
                {
                    usable.Add(row);
                }
            }

            if (rows.Count == 0)
            {
                analysis.FileStatusCode = ErrorCodes.UnprocessableEntity;
                analysis.FileStatusMessage = ParishAcutisMessages.ImportNoRows;
                return analysis;
            }

            if (usable.Count > 0)
            {
                foreach (var taken in await repository.GetExistingDatesAsync(usable))
                {
                    errors.Add(new LiturgyImportErrorResult { RowNumber = taken.RowNumber, Column = LiturgyReadingImportContent.DateColumnName, Message = ParishAcutisMessages.ReadingDateExists });
                }
            }

            var orderedErrors = errors.OrderBy(error => error.RowNumber).ToList();
            var errorRows = orderedErrors.Select(error => error.RowNumber).ToHashSet();
            if (orderedErrors.Count > LiturgyReadingImportLimits.MaxListedErrors)
            {
                orderedErrors = [.. orderedErrors.Take(LiturgyReadingImportLimits.MaxListedErrors), new LiturgyImportErrorResult { Message = ParishAcutisMessages.ImportErrorsCapped }];
            }

            analysis.Rows = rows;
            analysis.Validation = new LiturgyImportValidationResult
            {
                TotalRows = rows.Count,
                ValidRows = rows.Count - errorRows.Count,
                ErrorRows = errorRows.Count,
                Rows = [.. rows.Select(row => new LiturgyImportRowResult { RowNumber = row.RowNumber, LiturgyDate = row.LiturgyDate, LiturgyTitle = row.LiturgyTitle, IsValid = !errorRows.Contains(row.RowNumber) })],
                Errors = orderedErrors
            };
            return analysis;
        }

        /// <summary>
        /// Checks an uploaded workbook and reports the rows and errors; nothing is saved.
        /// </summary>
        /// <remarks>
        /// Purpose: The Validate Data step of the import.
        /// Request Flow: LiturgyReadingController.ImportValidate() -> LiturgyReadingImportService.ValidateImportAsync() -> AnalyzeImportAsync().
        /// Validation Details: LiturgyReadingImportDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: A readable file answers 200 with the counts, every row and the errors (a file with errors is still 200: the page reads the counts); a problem with the file itself answers its own 400 or 422.
        /// Repository Interaction: Through AnalyzeImportAsync (one existing-date check).
        /// Response Details: Success with "Data Validated Successfully." or "Data Validated With Errors."; BadRequest or UnprocessableEntity for the file; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The uploaded workbook.</param>
        /// <returns>ResultArgs containing the validation result.</returns>
        public async Task<ResultArgs> ValidateImportAsync(LiturgyReadingImportDTO input)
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
                        result.StatusMessage = analysis.Validation.ErrorRows == 0 ? ParishAcutisMessages.ImportValidated : ParishAcutisMessages.ImportValidatedWithErrors;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.ImportValidateFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Checks an uploaded workbook again and saves every row in one transaction, or none.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save Data step of the import.
        /// Request Flow: LiturgyReadingController.ImportCommit() -> LiturgyReadingImportService.CommitImportAsync() -> AnalyzeImportAsync() -> ILiturgyReadingImportRepository.ImportRowsAsync().
        /// Validation Details: LiturgyReadingImportDTOValidator ran before the action; the file is analysed again here (a previous validation is never trusted); the request must carry a user.
        /// Business Logic: A file with an error saves nothing and answers 422 with the same data as the validation; a clean file is saved in one procedure call; a date taken meanwhile (the procedure answers -1) is a 409.
        /// Repository Interaction: Calls ILiturgyReadingImportRepository.ImportRowsAsync() once.
        /// Response Details: Created with "Imported Successfully." and the number of rows; UnprocessableEntity; Conflict; BadRequest; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The uploaded workbook.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> CommitImportAsync(LiturgyReadingImportDTO input)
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
                        result.StatusMessage = ParishAcutisMessages.ImportHasErrors;
                    }
                    else
                    {
                        var saved = await repository.ImportRowsAsync(analysis.Rows);
                        (result.StatusCode, result.StatusMessage) = saved.Result > 0 ? (ErrorCodes.Created, ParishAcutisMessages.ImportSaved) : (LiturgyReadingSaveStatus)saved.Result switch
                        {
                            LiturgyReadingSaveStatus.DateExists => (ErrorCodes.Conflict, ParishAcutisMessages.ReadingDateExists),
                            LiturgyReadingSaveStatus.NotFound or LiturgyReadingSaveStatus.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                            _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                        };
                        result.ResultData = saved.Result > 0 ? new LiturgyImportCommitResult { ImportedRows = saved.Result } : null;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.ImportCommitFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods
    }
}
