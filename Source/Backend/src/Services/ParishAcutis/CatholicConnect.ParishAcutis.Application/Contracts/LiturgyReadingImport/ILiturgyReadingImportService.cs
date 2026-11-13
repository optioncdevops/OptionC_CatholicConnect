namespace CatholicConnect.ParishAcutis.Application.Contracts.LiturgyReadingImport
{
    /// <summary>
    /// Service contract for the Excel import of the liturgy readings in the ParishAcutis microservice: the template, the check of an uploaded workbook and the all-or-nothing save.
    /// Service Responsibility:
    /// - Builds the template in memory, reads and checks every cell of an upload, and answers ResultArgs with explicit status codes and catalog messages; no file is ever stored.
    /// </summary>
    public interface ILiturgyReadingImportService
    {
        #region GET Methods

        /// <summary>
        /// Builds the import template.
        /// </summary>
        /// <remarks>
        /// Purpose: The Download Template step of the import.
        /// Request Flow: LiturgyReadingController.GetTemplate() -> ILiturgyReadingImportService.GetImportTemplate().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Builds a two-worksheet workbook in memory: Reading (the nine headings in bold, the date column formatted yyyy-mm-dd) and Instructions.
        /// Repository Interaction: None; IExcelWorkbookService builds the workbook.
        /// Response Details: Success with a FileDownloadResult (the bytes, the media type and the download name); UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the file.</returns>
        ResultArgs GetImportTemplate();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Reads an uploaded workbook and checks every row, without saving anything.
        /// </summary>
        /// <remarks>
        /// Purpose: The one place that turns a workbook into checked rows, shared by ValidateImportAsync and CommitImportAsync so a commit never trusts an earlier validation.
        /// Request Flow: ILiturgyReadingImportService.ValidateImportAsync() or CommitImportAsync() -> ILiturgyReadingImportService.AnalyzeImportAsync() -> IExcelWorkbookService, ILiturgyReadingImportRepository.
        /// Validation Details: The file must be present, not empty, at most 2 MB, an .xlsx zip package that Excel can open, with the nine headings of the template, between 1 and 1,000 data rows. Per row: date, title, first reading, alleluia and gospel required, the lengths of the reading columns, the date in the years 1900 to 2100, no date used twice in the file, no date that already has a reading.
        /// Business Logic: Blank rows are skipped; the optional texts that are empty become null; every error of every row is collected (the first 200 are listed).
        /// Repository Interaction: Calls ILiturgyReadingImportRepository.GetExistingDatesAsync() once for the rows that have a usable date.
        /// Response Details: A LiturgyImportAnalysis: a problem with the file itself (status code and message), or the counts, rows and errors with the typed rows. Exceptions are not caught here: the validate and commit methods catch and log them.
        /// </remarks>
        /// <param name="input">The uploaded workbook.</param>
        /// <returns>The analysis of the file.</returns>
        Task<LiturgyImportAnalysis> AnalyzeImportAsync(LiturgyReadingImportDTO input);

        /// <summary>
        /// Checks an uploaded workbook and reports the rows and errors; nothing is saved.
        /// </summary>
        /// <remarks>
        /// Purpose: The Validate Data step of the import.
        /// Request Flow: LiturgyReadingController.ImportValidate() -> ILiturgyReadingImportService.ValidateImportAsync() -> AnalyzeImportAsync().
        /// Validation Details: The upload validator ran before the action; the request must carry a user.
        /// Business Logic: A readable file answers 200 with the counts, every row and the errors (a file with errors is still 200: the page reads the counts); a problem with the file itself answers 400 or 422.
        /// Repository Interaction: Through AnalyzeImportAsync (one existing-date check).
        /// Response Details: Success with "Data Validated Successfully." or "Data Validated With Errors."; BadRequest or UnprocessableEntity for the file; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The uploaded workbook.</param>
        /// <returns>ResultArgs containing the validation result.</returns>
        Task<ResultArgs> ValidateImportAsync(LiturgyReadingImportDTO input);

        /// <summary>
        /// Checks an uploaded workbook again and saves every row in one transaction, or none.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save Data step of the import.
        /// Request Flow: LiturgyReadingController.ImportCommit() -> ILiturgyReadingImportService.CommitImportAsync() -> AnalyzeImportAsync() -> ILiturgyReadingImportRepository.ImportRowsAsync().
        /// Validation Details: The upload validator ran before the action; the file is analysed again here; the request must carry a user.
        /// Business Logic: A file with an error saves nothing and answers 422 with the same data as the validation; a clean file is saved in one procedure call; a date taken meanwhile answers 409.
        /// Repository Interaction: Calls ILiturgyReadingImportRepository.ImportRowsAsync() once.
        /// Response Details: Created with "Imported Successfully." and the number of rows; UnprocessableEntity; Conflict; BadRequest; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The uploaded workbook.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> CommitImportAsync(LiturgyReadingImportDTO input);

        #endregion POST Methods
    }
}
