namespace CatholicConnect.Parish.Infrastructure.Interfaces.FamilyTransfer
{
    /// <summary>
    /// Data access of the Transfer Family dialog and the Family History page of the signed-in user's parish.
    /// </summary>
    public interface IFamilyTransferRepository
    {
        /// <summary>
        /// Reads the parishes and mission parishes of the diocese a family can move to.
        /// </summary>
        /// <returns>The targets (main parishes and mission parishes with their main parish).</returns>
        Task<List<TransferTargetResult>> GetTargetsAsync();

        /// <summary>
        /// Reads the transfers of a family of the parish, latest first.
        /// </summary>
        /// <param name="familyId">The family identifier.</param>
        /// <returns>The transfers.</returns>
        Task<List<FamilyTransferHistoryResult>> GetHistoryAsync(int familyId);

        /// <summary>
        /// Moves a family, its members and their sign-in rows to another parish of the diocese in one transaction.
        /// </summary>
        /// <param name="input">The family, the target and the feedback.</param>
        /// <returns>The outcome of the transfer.</returns>
        Task<FamilyTransferSaveResult> TransferAsync(FamilyTransferDTO input);
    }
}
