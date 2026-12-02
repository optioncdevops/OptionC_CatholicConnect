namespace CatholicConnect.DPCommon.Application.Contracts.Institution
{
    /// <summary>
    /// Business logic of the institution register of the Diocese portal (phase IN0, Institutions menu). The diocese and the user come from the token.
    /// </summary>
    public interface IInstitutionService
    {
        /// <summary>
        /// Returns one page of the institutions of the diocese.
        /// </summary>
        /// <param name="query">The paging, search, sort, owner kind, type and status filters.</param>
        /// <returns>ResultArgs containing a PagedResult of InstitutionListResult.</returns>
        Task<ResultArgs> GetListAsync(InstitutionQueryDTO query);

        /// <summary>
        /// Returns one institution of the diocese.
        /// </summary>
        /// <param name="id">The institution identifier.</param>
        /// <returns>ResultArgs containing an InstitutionDetailResult.</returns>
        Task<ResultArgs> GetByIdAsync(int id);

        /// <summary>
        /// Returns the lists of the institution forms.
        /// </summary>
        /// <returns>ResultArgs containing an InstitutionOptionsResult.</returns>
        Task<ResultArgs> GetOptionsAsync();

        /// <summary>
        /// Returns the live institutions of the diocese whose name is the same as or similar to a name.
        /// </summary>
        /// <param name="query">The name and the institution being edited.</param>
        /// <returns>ResultArgs containing the institutions.</returns>
        Task<ResultArgs> GetSimilarAsync(InstitutionSimilarQueryDTO query);

        /// <summary>
        /// Returns the current Admins of an institution.
        /// </summary>
        /// <param name="id">The institution identifier.</param>
        /// <returns>ResultArgs containing the Admins.</returns>
        Task<ResultArgs> GetAdministratorsAsync(int id);

        /// <summary>
        /// Adds an institution with its starter job roles and its first Admin.
        /// </summary>
        /// <param name="input">The owner fields and the first Admin.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        Task<ResultArgs> AddAsync(InstitutionDTO input);

        /// <summary>
        /// Updates the owner fields of an institution the diocese owns.
        /// </summary>
        /// <param name="input">The institution and its owner fields.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateAsync(InstitutionUpdateDTO input);

        /// <summary>
        /// Closes an institution the diocese owns.
        /// </summary>
        /// <param name="input">The institution, the date and the reason.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> CloseAsync(InstitutionCloseDTO input);

        /// <summary>
        /// Reopens a closed institution the diocese owns.
        /// </summary>
        /// <param name="id">The institution identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> ReopenAsync(int id);

        /// <summary>
        /// Deletes an institution the diocese owns.
        /// </summary>
        /// <param name="id">The institution identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteAsync(int id);
    }

    /// <summary>
    /// Business logic of the supporting parishes of an institution (decision IN12).
    /// </summary>
    public interface IInstitutionParishService
    {
        /// <summary>
        /// Returns the supporting parishes of an institution.
        /// </summary>
        /// <param name="institutionId">The institution identifier.</param>
        /// <returns>ResultArgs containing the links.</returns>
        Task<ResultArgs> GetListAsync(int institutionId);

        /// <summary>
        /// Adds a supporting parish.
        /// </summary>
        /// <param name="input">The institution, the parish, the start date and the notes.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        Task<ResultArgs> AddAsync(InstitutionParishDTO input);

        /// <summary>
        /// Ends the support of a parish.
        /// </summary>
        /// <param name="input">The link and the end date.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> EndAsync(InstitutionParishEndDTO input);

        /// <summary>
        /// Deletes a supporting parish entered by mistake.
        /// </summary>
        /// <param name="id">The link identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteAsync(int id);
    }

    /// <summary>
    /// Business logic of the Institutions import (decision IN28): the template, the check and the confirm. The file is read in memory and never stored.
    /// </summary>
    public interface IInstitutionImportService
    {
        /// <summary>
        /// Builds the Excel template of the import.
        /// </summary>
        /// <returns>ResultArgs containing a FileDownloadResult.</returns>
        Task<ResultArgs> GetImportTemplateAsync();

        /// <summary>
        /// Reads a workbook and checks every row, without saving anything.
        /// </summary>
        /// <param name="input">The uploaded workbook.</param>
        /// <returns>The analysis of the workbook.</returns>
        Task<InstitutionImportAnalysis> AnalyzeImportAsync(InstitutionImportDTO input);

        /// <summary>
        /// Checks a workbook and reports the errors and warnings per row.
        /// </summary>
        /// <param name="input">The uploaded workbook.</param>
        /// <returns>ResultArgs containing an InstitutionImportValidationResult.</returns>
        Task<ResultArgs> ValidateImportAsync(InstitutionImportDTO input);

        /// <summary>
        /// Checks a workbook again and saves every row without an error.
        /// </summary>
        /// <param name="input">The uploaded workbook.</param>
        /// <returns>ResultArgs containing an InstitutionImportCommitResult.</returns>
        Task<ResultArgs> CommitImportAsync(InstitutionImportDTO input);
    }
}
