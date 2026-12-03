namespace CatholicConnect.Donor.Application.Contracts.DonorImport
{
    /// <summary>
    /// Service contract of the Import Donors wizard (template, validate, commit) and Revert Last Import of the Admin's organisation.
    /// </summary>
    public interface IDonorImportService
    {
        /// <summary>
        /// Builds the import template.
        /// </summary>
        /// <remarks>
        /// Purpose: The Download Template step.
        /// Request Flow: DonorImportController.GetTemplate() -> IDonorImportService.GetTemplateAsync().
        /// Validation Details: None.
        /// Business Logic: The Donors worksheet with the 20 headers (PHASE.md 2.4, Physical Country added 2026-12-01), the two date columns
        /// formatted mm/dd/yyyy, and a Countries worksheet listing the accepted country names; built in memory.
        /// Repository Interaction: Reads the countries (ILookupRepository.GetCountriesAsync).
        /// Response Details: ResultArgs with a FileDownloadResult (DonorImport.xlsx), or InternalServerError.
        /// </remarks>
        /// <returns>ResultArgs with the file.</returns>
        Task<ResultArgs> GetTemplateAsync();

        /// <summary>
        /// Reads an uploaded workbook and checks every row; nothing is saved.
        /// </summary>
        /// <remarks>
        /// Purpose: The Upload and Preview steps.
        /// Request Flow: DonorImportController.Validate() -> IDonorImportService.ValidateAsync().
        /// Validation Details: DonorImportFileDTOValidator ran before the action; the service checks the content, the headers and the rows.
        /// Business Logic: See DonorImportService.ValidateAsync().
        /// Repository Interaction: ILookupRepository.GetStatesAsync(), IDonorImportRepository.GetEmailStatusesAsync().
        /// Response Details: Success with a DonorImportValidationResult; BadRequest for the file; InternalServerError.
        /// </remarks>
        /// <param name="input">The workbook.</param>
        /// <returns>ResultArgs with the preview.</returns>
        Task<ResultArgs> ValidateAsync(DonorImportFileDTO input);

        /// <summary>
        /// Validates the edited rows again and imports them in one transaction.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save step.
        /// Request Flow: DonorImportController.Commit() -> IDonorImportService.CommitAsync().
        /// Validation Details: DonorImportCommitDTOValidator ran before the action; every row is checked again.
        /// Business Logic: See DonorImportService.CommitAsync().
        /// Repository Interaction: ILookupRepository.GetStatesAsync(), IDonorImportRepository.GetEmailStatusesAsync(), IDonorImportRepository.CommitAsync().
        /// Response Details: Success with the counts; UnprocessableEntity with the rows and their errors; InternalServerError.
        /// </remarks>
        /// <param name="input">The rows.</param>
        /// <returns>ResultArgs with the counts.</returns>
        Task<ResultArgs> CommitAsync(DonorImportCommitDTO input);

        /// <summary>
        /// Returns one page of the revert list.
        /// </summary>
        /// <remarks>
        /// Purpose: The Revert Last Import dialog.
        /// Request Flow: DonorImportController.GetRevertList() -> IDonorImportService.GetRevertListAsync().
        /// Validation Details: DonorImportQueryDTOValidator ran before the action.
        /// Business Logic: An empty page is a success.
        /// Repository Interaction: IDonorImportRepository.GetRevertListAsync().
        /// Response Details: Success with a PagedResult; InternalServerError.
        /// </remarks>
        /// <param name="query">Paging, search and sort.</param>
        /// <returns>ResultArgs with the page.</returns>
        Task<ResultArgs> GetRevertListAsync(DonorImportQueryDTO query);

        /// <summary>
        /// Reverts the last import of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The Revert button.
        /// Request Flow: DonorImportController.Revert() -> IDonorImportService.RevertAsync().
        /// Validation Details: None.
        /// Business Logic: One transaction, soft delete.
        /// Repository Interaction: IDonorImportRepository.RevertAsync().
        /// Response Details: Success "Reverted Successfully." with the count; NotFound when nothing is left to revert; InternalServerError.
        /// </remarks>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> RevertAsync();
    }
}
