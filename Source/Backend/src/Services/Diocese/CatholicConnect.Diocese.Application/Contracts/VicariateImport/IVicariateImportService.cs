namespace CatholicConnect.Diocese.Application.Contracts.VicariateImport
{
    /// <summary>
    /// Service contract for the Import Vicariate page of the Diocese microservice.
    /// Responsibility:
    /// - Declares the template, validation and commit of an Excel workbook of vicariates for the signed-in user's diocese and wraps every outcome in ResultArgs.
    /// </summary>
    public interface IVicariateImportService
    {
        #region GET Methods

        /// <summary>
        /// Builds the Excel template of the import.
        /// </summary>
        /// <remarks>
        /// Purpose: The Download Template step of the import.
        /// Request Flow: VicariateImportController.GetVicariateTemplate() -> IVicariateImportService.GetImportTemplateAsync() -> IVicariateRepository.GetVicariateOptionsAsync() and IExcelWorkbookService.CreateWorkbook().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Builds the workbook in memory (nothing is stored): the Vicariate worksheet with the headings, the Vicar General List worksheet with the active pastors of the diocese as "Id: Name", and the Instructions.
        /// Repository Interaction: Calls IVicariateRepository.GetVicariateOptionsAsync() for the vicars.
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
        /// Request Flow: IVicariateImportService.ValidateImportAsync() / CommitImportAsync() -> IVicariateImportService.AnalyzeImportAsync() -> IExcelWorkbookService.ReadFirstSheet() and IVicariateImportRepository.CheckRowsAsync().
        /// Validation Details: Refuses the file itself (size, extension, zip signature, headings, row count); checks every row for required values, lengths, dates, mobile format, e-mail, repeats inside the file, the vicar and, in the database, a name, e-mail or id already used.
        /// Business Logic: The rows keep their worksheet row numbers; blank rows are skipped; the file is read in memory and never stored.
        /// Repository Interaction: Calls IVicariateRepository.GetVicariateOptionsAsync() and IVicariateImportRepository.CheckRowsAsync().
        /// Response Details: A VicariateImportAnalysis: a refusal of the file, or the rows with their validation.
        /// </remarks>
        /// <param name="input">The uploaded workbook.</param>
        /// <returns>The analysis of the workbook.</returns>
        Task<VicariateImportAnalysis> AnalyzeImportAsync(VicariateImportDTO input);

        /// <summary>
        /// Validates a workbook and reports the errors per row, without saving anything.
        /// </summary>
        /// <remarks>
        /// Purpose: The Validate Data step of the import.
        /// Request Flow: VicariateImportController.ValidateVicariateImport() -> IVicariateImportService.ValidateImportAsync() -> IVicariateImportService.AnalyzeImportAsync().
        /// Validation Details: The request must carry a user; the upload validator ran before the action.
        /// Business Logic: A workbook that can be read is answered 200 even when rows have errors; a problem with the file itself is a 400 or 422.
        /// Repository Interaction: Through AnalyzeImportAsync().
        /// Response Details: Success with a VicariateImportValidationResult and "Data Validated Successfully." or "Data Validated With Errors."; BadRequest; UnprocessableEntity; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The uploaded workbook.</param>
        /// <returns>ResultArgs with the validation.</returns>
        Task<ResultArgs> ValidateImportAsync(VicariateImportDTO input);

        /// <summary>
        /// Validates a workbook and, when it has no error, saves all its rows as vicariates.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save Data step of the import.
        /// Request Flow: VicariateImportController.CommitVicariateImport() -> IVicariateImportService.CommitImportAsync() -> IVicariateImportService.AnalyzeImportAsync() and IVicariateImportRepository.CommitRowsAsync().
        /// Validation Details: The same checks as the validation, repeated on the file that is sent (the client is not trusted to have validated it).
        /// Business Logic: All rows or none, in one transaction; the procedure re-checks the database at the moment of saving.
        /// Repository Interaction: Calls IVicariateImportRepository.CommitRowsAsync().
        /// Response Details: Created with the number of rows and "Imported Successfully."; UnprocessableEntity with the validation when the file has errors; Conflict when another user added data meanwhile; BadRequest; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The uploaded workbook.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> CommitImportAsync(VicariateImportDTO input);

        #endregion POST Methods
    }
}
