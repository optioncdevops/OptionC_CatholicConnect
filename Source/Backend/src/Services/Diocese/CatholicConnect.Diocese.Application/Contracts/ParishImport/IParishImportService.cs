namespace CatholicConnect.Diocese.Application.Contracts.ParishImport
{
    /// <summary>
    /// Service contract for the Import Parish page of the Diocese microservice.
    /// Responsibility:
    /// - Declares the template, validation and commit of an Excel workbook of parishes (each with its administrator login) for the signed-in user's diocese and wraps every outcome in ResultArgs.
    /// </summary>
    public interface IParishImportService
    {
        #region GET Methods

        /// <summary>
        /// Builds the Excel template of the import.
        /// </summary>
        /// <remarks>
        /// Purpose: The Download Template step of the import.
        /// Request Flow: ParishImportController.GetParishTemplate() -> IParishImportService.GetImportTemplateAsync() -> IParishRepository.GetParishOptionsAsync() and IExcelWorkbookService.CreateWorkbook().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Builds the workbook in memory (nothing is stored): the Parish worksheet with the headings, the Vicariate List, Pastor List, Country List and State List worksheets and the Instructions.
        /// Repository Interaction: Calls IParishRepository.GetParishOptionsAsync() for the lists.
        /// Response Details: Success with a FileDownloadResult (.xlsx); UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the workbook.</returns>
        Task<ResultArgs> GetImportTemplateAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Reads a workbook and checks every row, without saving anything.
        /// </summary>
        /// <remarks>
        /// Purpose: The shared first half of the validation and the commit.
        /// Request Flow: IParishImportService.ValidateImportAsync() / CommitImportAsync() -> IParishImportService.AnalyzeImportAsync() -> IExcelWorkbookService.ReadFirstSheet() and IParishImportRepository.CheckRowsAsync().
        /// Validation Details: Refuses the file itself (size, extension, zip signature, headings, row count); checks every row for required values, lengths, dates, formats, repeats inside the file, the vicariate, pastor, country and state and, in the database, an id, e-mail or login already used.
        /// Business Logic: The rows keep their worksheet row numbers; blank rows are skipped; the file is read in memory and never stored; a password is never returned or logged.
        /// Repository Interaction: Calls IParishRepository.GetParishOptionsAsync() and IParishImportRepository.CheckRowsAsync().
        /// Response Details: A ParishImportAnalysis: a refusal of the file, or the rows with their validation.
        /// </remarks>
        /// <param name="input">The uploaded workbook.</param>
        /// <returns>The analysis of the workbook.</returns>
        Task<ParishImportAnalysis> AnalyzeImportAsync(ParishImportDTO input);

        /// <summary>
        /// Validates a workbook and reports the errors per row, without saving anything.
        /// </summary>
        /// <remarks>
        /// Purpose: The Validate Data step of the import.
        /// Request Flow: ParishImportController.ValidateParishImport() -> IParishImportService.ValidateImportAsync() -> IParishImportService.AnalyzeImportAsync().
        /// Validation Details: The request must carry a user; the upload validator ran before the action.
        /// Business Logic: A workbook that can be read is answered 200 even when rows have errors; a problem with the file itself is a 400 or 422.
        /// Repository Interaction: Through AnalyzeImportAsync().
        /// Response Details: Success with a ParishImportValidationResult and "Data Validated Successfully." or "Data Validated With Errors."; BadRequest; UnprocessableEntity; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The uploaded workbook.</param>
        /// <returns>ResultArgs with the validation.</returns>
        Task<ResultArgs> ValidateImportAsync(ParishImportDTO input);

        /// <summary>
        /// Validates a workbook and, when it has no error, saves all its rows as parishes with their administrator accounts.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save Data step of the import.
        /// Request Flow: ParishImportController.CommitParishImport() -> IParishImportService.CommitImportAsync() -> IParishImportService.AnalyzeImportAsync() and IParishImportRepository.CommitRowsAsync().
        /// Validation Details: The same checks as the validation, repeated on the file that is sent (the client is not trusted to have validated it).
        /// Business Logic: All rows or none, in one transaction; the procedure re-checks the database at the moment of saving.
        /// Repository Interaction: Calls IParishImportRepository.CommitRowsAsync().
        /// Response Details: Created with the number of rows and "Imported Successfully."; UnprocessableEntity with the validation when the file has errors; Conflict when another user added data meanwhile; BadRequest; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The uploaded workbook.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> CommitImportAsync(ParishImportDTO input);

        #endregion POST Methods
    }
}
