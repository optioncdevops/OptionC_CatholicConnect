namespace CatholicConnect.DPCommon.Application.Contracts.LegacySync
{
    /// <summary>
    /// The work of the background legacy sync worker (owner decision O18): one round over the due rows of dbo.LegacySyncQueue, and the sweep that disables the
    /// legacy logins of removed accounts. Registered only in the host that runs the worker (the Diocese API, AddDPCommonLegacySyncSetup). No method throws.
    /// </summary>
    public interface ILegacySyncProcessor
    {
        #region PUT Methods

        /// <summary>
        /// Takes up to LegacyDioceseApi:QueueBatchSize due rows, makes their legacy calls, ends the rows that are done or need nothing and schedules the failed
        /// ones again (1, 5, 30, then 60 minutes; given up after LegacyDioceseApi:QueueMaxAttempts). Does nothing when the legacy sync is not configured.
        /// </summary>
        /// <returns>The number of rows handled.</returns>
        Task<int> ProcessDueAsync();

        /// <summary>
        /// Disables the legacy logins of removed accounts of every legacy diocese. Does nothing when the legacy sync is not configured.
        /// </summary>
        /// <returns>The number of logins disabled.</returns>
        Task<int> SweepRemovedUsersAsync();

        #endregion PUT Methods
    }
}
