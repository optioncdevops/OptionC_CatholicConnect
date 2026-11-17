namespace CatholicConnect.Donor.Infrastructure.Interfaces.DonorImport
{
    /// <summary>
    /// Repository contract of the Import Donors wizard and Revert Last Import (Donor.usp_DonorImport_Manage). Every call is scoped to the
    /// organisation and the user of the token.
    /// </summary>
    public interface IDonorImportRepository
    {
        /// <summary>
        /// Returns the status of each e-mail in the organisation of the token.
        /// </summary>
        /// <remarks>
        /// Purpose: The e-mail column of the preview and the check of Commit.
        /// Request Flow: DonorImportService.AnalyzeAsync() -> IDonorImportRepository.GetEmailStatusesAsync() -> Donor.usp_DonorImport_Manage.
        /// Validation Details: None; the service passes only valid, distinct e-mails.
        /// Business Logic: Read only.
        /// Repository Interaction: ActionId 1 (DefaultNumber.One) with @Emails (table type Donor.ImportEmailList).
        /// Response Details: One row per distinct e-mail.
        /// </remarks>
        /// <param name="emails">The e-mails.</param>
        /// <returns>The statuses.</returns>
        Task<List<DonorImportEmailStatusResult>> GetEmailStatusesAsync(IReadOnlyCollection<string> emails);

        /// <summary>
        /// Returns one page of the revert list of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The Revert Last Import dialog.
        /// Request Flow: DonorImportService.GetRevertListAsync() -> IDonorImportRepository.GetRevertListAsync() -> Donor.usp_DonorImport_Manage.
        /// Validation Details: None; DonorImportQueryDTOValidator ran before the action.
        /// Business Logic: Accounts with a donation are left out (legacy).
        /// Repository Interaction: ActionId 3 (DefaultNumber.Three).
        /// Response Details: A PagedResult of DonorImportRevertItemResult.
        /// </remarks>
        /// <param name="query">Paging, search and sort.</param>
        /// <returns>The page.</returns>
        Task<PagedResult<DonorImportRevertItemResult>> GetRevertListAsync(DonorImportQueryDTO query);

        /// <summary>
        /// Imports validated rows in one transaction.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save step of Import Donors.
        /// Request Flow: DonorImportService.CommitAsync() -> IDonorImportRepository.CommitAsync() -> Donor.usp_DonorImport_Manage.
        /// Validation Details: None; the service validated every row.
        /// Business Logic: New accounts without a password, memberships for existing accounts, deleted members restored, members skipped;
        /// the revert list is replaced when something was created.
        /// Repository Interaction: ActionId 2 (DefaultNumber.Two) with @Rows (table type Donor.DonorImportRow).
        /// Response Details: The counts.
        /// </remarks>
        /// <param name="rows">The validated rows.</param>
        /// <returns>The counts.</returns>
        Task<DonorImportCommitResult> CommitAsync(IReadOnlyList<DonorImportRecord> rows);

        /// <summary>
        /// Reverts the last import of the organisation in one transaction (soft delete).
        /// </summary>
        /// <remarks>
        /// Purpose: The Revert button of the Revert Last Import dialog.
        /// Request Flow: DonorImportService.RevertAsync() -> IDonorImportRepository.RevertAsync() -> Donor.usp_DonorImport_Manage.
        /// Validation Details: None.
        /// Business Logic: The accounts and memberships the import created are marked deleted; the list is cleared.
        /// Repository Interaction: ActionId 4 (DefaultNumber.Four).
        /// Response Details: The outcome (1 done, 2 nothing to revert) and the count.
        /// </remarks>
        /// <returns>The outcome.</returns>
        Task<DonorImportRevertResult> RevertAsync();
    }
}
