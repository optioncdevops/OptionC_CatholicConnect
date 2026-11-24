namespace CatholicConnect.DPCommon.Application.Contracts.LegacySync
{
    /// <summary>
    /// Asks for copies to the legacy OptionC database (owner decision O18): a save adds a row to dbo.LegacySyncQueue and answers at once; the background worker of
    /// the Diocese API makes the legacy call. Needs no legacy key, so the Parish API uses it without holding one. No method throws and none changes the outcome of
    /// the user's save: a failure is logged.
    /// </summary>
    public interface ILegacySyncQueueService
    {
        #region POST Methods

        /// <summary>
        /// Asks for one copy (a waiting request for the same kind and row becomes due again).
        /// </summary>
        /// <param name="kind">What to copy.</param>
        /// <param name="entityId">The diocese or parish identifier.</param>
        /// <returns>True when the request was stored.</returns>
        Task<bool> EnqueueAsync(LegacySyncKind kind, int entityId);

        /// <summary>
        /// Asks for a copy of every live main parish of the diocese that has no legacy link yet (after an Excel import).
        /// </summary>
        /// <param name="dioceseId">The diocese identifier.</param>
        /// <returns>The number of parishes queued; 0 also on a failure (logged).</returns>
        Task<int> EnqueuePendingParishesAsync(int dioceseId);

        #endregion POST Methods
    }
}
