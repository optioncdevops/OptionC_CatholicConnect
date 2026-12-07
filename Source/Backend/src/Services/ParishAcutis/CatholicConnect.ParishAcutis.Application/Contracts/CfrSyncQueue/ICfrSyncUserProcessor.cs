namespace CatholicConnect.ParishAcutis.Application.Contracts.CfrSyncQueue
{
    /// <summary>
    /// The background push of single users to CFR (script 606): a user added in the Diocese or Parish portal, or whose e-mail changed, while its diocese, parish or mission is enabled in CFR.
    /// </summary>
    public interface ICfrSyncUserProcessor
    {
        #region PUT Methods

        /// <summary>
        /// Pushes the users that are new, changed or due for a retry, for the Diocese and the Parish page.
        /// </summary>
        /// <remarks>
        /// Purpose: One round of the CFR user worker.
        /// Request Flow: CfrSyncUserWorker -> ICfrSyncUserProcessor.ProcessPendingAsync() -> ICfrSyncUserRepository, ICfrSyncRepository and ICfrPushService.
        /// Validation Details: A kind whose CFR identity is not configured is skipped.
        /// Business Logic: Every listed user is pushed through the same rows, order and skip rules as the manual sync. CFR (CreateUser with the same external user id and a new e-mail) retires the old entry of this
        /// product and organization and creates a new one for the new e-mail, so an e-mail change needs only this push; the old CFR identity keeps its other products. The result is recorded with the current e-mail,
        /// a failure waits before the next try. No exception leaves the round.
        /// Repository Interaction: Calls ICfrSyncUserRepository, ICfrSyncRepository.GetCfrSyncSourceAsync() and ICfrPushService.PushBatchAsync().
        /// Response Details: The number of users handled in this round.
        /// </remarks>
        /// <param name="cancellationToken">Cancelled when the host stops.</param>
        /// <returns>The number of users handled.</returns>
        Task<int> ProcessPendingAsync(CancellationToken cancellationToken = default);

        #endregion PUT Methods
    }
}
