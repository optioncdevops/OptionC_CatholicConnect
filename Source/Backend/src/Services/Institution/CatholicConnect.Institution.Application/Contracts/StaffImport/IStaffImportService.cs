namespace CatholicConnect.Institution.Application.Contracts.StaffImport
{
    /// <summary>
    /// Import Staff of the Institution portal (decision IN28; Institutions phase IN3 item IN3-5): the template, the check and the confirm of an Excel workbook of staff rows,
    /// with the invitations of the Can Sign In rows after the confirm. No staging table: the confirm sends the file again.
    /// </summary>
    public interface IStaffImportService
    {
        #region GET Methods

        /// <summary>
        /// Builds the Excel template with the institution's active job roles.
        /// </summary>
        /// <returns>ResultArgs containing a FileDownloadResult.</returns>
        Task<ResultArgs> GetImportTemplateAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Reads a workbook and checks every row, without saving anything (shared by the check and the confirm).
        /// </summary>
        /// <param name="input">The uploaded workbook.</param>
        /// <returns>The analysis of the workbook.</returns>
        Task<StaffImportAnalysis> AnalyzeImportAsync(StaffImportDTO input);

        /// <summary>
        /// Checks a workbook and reports the errors per row, without saving anything.
        /// </summary>
        /// <param name="input">The uploaded workbook.</param>
        /// <returns>ResultArgs containing a StaffImportValidationResult.</returns>
        Task<ResultArgs> ValidateImportAsync(StaffImportDTO input);

        /// <summary>
        /// Checks a workbook again, saves every row without an error in one transaction and invites the Can Sign In rows.
        /// </summary>
        /// <param name="input">The uploaded workbook.</param>
        /// <returns>ResultArgs containing a StaffImportCommitResult, or the check when nothing can be saved.</returns>
        Task<ResultArgs> CommitImportAsync(StaffImportDTO input);

        #endregion POST Methods
    }
}
