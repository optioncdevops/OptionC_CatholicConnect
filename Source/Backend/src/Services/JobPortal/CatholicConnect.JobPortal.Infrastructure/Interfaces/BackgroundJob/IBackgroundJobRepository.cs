namespace CatholicConnect.JobPortal.Infrastructure.Interfaces.BackgroundJob
{
    /// <summary>
    /// Data access of the background worker (phase JP6, PHASE.md D6-8 to D6-15; JobPortal.usp_AlertRun_Manage, scripts 729, 732, 736 and 737). There is no signed-in user:
    /// every value comes from the BackgroundJob and NoticeMail settings, never from a request.
    /// </summary>
    public interface IBackgroundJobRepository
    {
        #region PUT Methods

        /// <summary>
        /// Takes or renews the lease for the holder.
        /// </summary>
        /// <param name="lease">The lease name, the holder and the minutes.</param>
        /// <returns>1 taken, or AlertStatus.LeaseHeld.</returns>
        Task<AlertResult> TakeLeaseAsync(JobLeaseDTO lease);

        /// <summary>
        /// Releases the lease when the holder still holds it.
        /// </summary>
        /// <param name="lease">The lease name and the holder.</param>
        /// <returns>1 released, or AlertStatus.LeaseHeld when it no longer held it.</returns>
        Task<AlertResult> ReleaseLeaseAsync(JobLeaseDTO lease);

        /// <summary>
        /// Runs one alert batch under the lease.
        /// </summary>
        /// <param name="batch">The lease and the batch size.</param>
        /// <returns>The counts of the batch.</returns>
        Task<AlertBatchResult> RunAlertBatchAsync(JobBatchDTO batch);

        /// <summary>
        /// Claims one mail batch under the lease (the notices are stamped mailed before anything is sent).
        /// </summary>
        /// <param name="batch">The lease, the most accounts and the age limit.</param>
        /// <returns>The recipients and their notices.</returns>
        Task<MailBatchResult> ClaimMailBatchAsync(MailBatchDTO batch);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Runs one clean-up batch under the lease (read notices past the retention, old sent rows of closed jobs).
        /// </summary>
        /// <param name="batch">The lease, the most rows and the retention.</param>
        /// <returns>The counts deleted.</returns>
        Task<CleanupBatchResult> CleanupAsync(CleanupBatchDTO batch);

        #endregion DELETE Methods
    }
}
