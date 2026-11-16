namespace CatholicConnect.Diocese.Application.Contracts.StaffImport
{
    /// <summary>
    /// Service contract for the Import Staff page of the Diocese microservice.
    /// Responsibility:
    /// - Declares the template, validation and commit of an Excel workbook of staff members for the signed-in user's diocese and wraps every outcome in ResultArgs. The workbook carries no password: the
    ///   one default password of the imported accounts is chosen at the commit and never returned or logged.
    /// </summary>
    public interface IStaffImportService
    {
        #region GET Methods

        /// <summary>
        /// Builds the Excel template of the import.
        /// </summary>
        /// <remarks>
        /// Purpose: The Download Template step of the import.
        /// Request Flow: StaffImportController.GetStaffTemplate() -> IStaffImportService.GetImportTemplateAsync() -> IStaffRepository.GetStaffOptionsAsync() and IExcelWorkbookService.CreateWorkbook().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Builds the workbook in memory (nothing is stored): the Staff worksheet with the headings, the Role List, Blood Group List, Parish List, Mission Parish List, Country List and State List worksheets and the Instructions.
        /// Repository Interaction: Calls IStaffRepository.GetStaffOptionsAsync() for the lists.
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
        /// Request Flow: IStaffImportService.ValidateImportAsync() / CommitImportAsync() -> IStaffImportService.AnalyzeImportAsync() -> IExcelWorkbookService.ReadFirstSheet() and IStaffImportRepository.CheckRowsAsync().
        /// Validation Details: Refuses the file itself (size, extension, zip signature, headings, row count); checks every row for required values, lengths, dates, formats, repeats inside the file, the role, blood group, parish, mission parish, country and state and, in the database, a code, user name or contact e-mail already used.
        /// Business Logic: The rows keep their worksheet row numbers; blank rows are skipped; the file is read in memory and never stored.
        /// Repository Interaction: Calls IStaffRepository.GetStaffOptionsAsync() and IStaffImportRepository.CheckRowsAsync().
        /// Response Details: A StaffImportAnalysis: a refusal of the file, or the rows with their validation.
        /// </remarks>
        /// <param name="input">The uploaded workbook.</param>
        /// <returns>The analysis of the workbook.</returns>
        Task<StaffImportAnalysis> AnalyzeImportAsync(StaffImportDTO input);

        /// <summary>
        /// Validates a workbook and reports the errors per row, without saving anything.
        /// </summary>
        /// <remarks>
        /// Purpose: The Validate Data step of the import.
        /// Request Flow: StaffImportController.ValidateStaffImport() -> IStaffImportService.ValidateImportAsync() -> IStaffImportService.AnalyzeImportAsync().
        /// Validation Details: The request must carry a user; the upload validator ran before the action.
        /// Business Logic: A workbook that can be read is answered 200 even when rows have errors; a problem with the file itself is a 400 or 422.
        /// Repository Interaction: Through AnalyzeImportAsync().
        /// Response Details: Success with a StaffImportValidationResult and "Data Validated Successfully." or "Data Validated With Errors."; BadRequest; UnprocessableEntity; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The uploaded workbook.</param>
        /// <returns>ResultArgs with the validation.</returns>
        Task<ResultArgs> ValidateImportAsync(StaffImportDTO input);

        /// <summary>
        /// Validates a workbook and, when it has no error, saves all its rows as staff members with a sign-in account each.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save Data step of the import.
        /// Request Flow: StaffImportController.CommitStaffImport() -> IStaffImportService.CommitImportAsync() -> IStaffImportService.AnalyzeImportAsync() and IStaffImportRepository.CommitRowsAsync().
        /// Validation Details: The same checks as the validation, repeated on the file that is sent (the client is not trusted to have validated it); the default password follows the password rules of the staff form.
        /// Business Logic: All rows or none, in one transaction; the procedure re-checks the database at the moment of saving; every imported account gets the default password, encrypted in SQL Server and never returned or logged.
        /// Repository Interaction: Calls IStaffImportRepository.CommitRowsAsync().
        /// Response Details: Created with the number of rows and "Imported Successfully."; UnprocessableEntity with the validation when the file has errors; Conflict when another user added data meanwhile; BadRequest; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The uploaded workbook and the default password.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> CommitImportAsync(StaffImportCommitDTO input);

        #endregion POST Methods
    }
}
