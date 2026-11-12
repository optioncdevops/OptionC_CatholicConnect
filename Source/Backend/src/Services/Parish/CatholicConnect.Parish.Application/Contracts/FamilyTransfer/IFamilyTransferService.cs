namespace CatholicConnect.Parish.Application.Contracts.FamilyTransfer
{
    /// <summary>
    /// Business operations of the Transfer Family dialog and the Family History page of the signed-in user's parish.
    /// </summary>
    public interface IFamilyTransferService
    {
        /// <summary>
        /// Returns the parishes and mission parishes of the diocese a family can move to.
        /// </summary>
        /// <returns>ResultArgs containing the targets.</returns>
        Task<ResultArgs> GetTargetsAsync();

        /// <summary>
        /// Returns the transfers of a family of the parish, latest first.
        /// </summary>
        /// <param name="familyId">The family identifier.</param>
        /// <returns>ResultArgs containing the transfers.</returns>
        Task<ResultArgs> GetHistoryAsync(int familyId);

        /// <summary>
        /// Moves a family, its members and their sign-in rows to another parish of the diocese.
        /// </summary>
        /// <param name="input">The family, the target and the feedback.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> TransferAsync(FamilyTransferDTO input);
    }
}
