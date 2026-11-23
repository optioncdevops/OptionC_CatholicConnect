namespace CatholicConnect.DPCommon.Infrastructure.Interfaces.LegacySync
{
    /// <summary>
    /// Data access of the legacy sync shared by the Diocese and Parish services (owner decisions O16 to O18): what a legacy diocese, parish or account login is
    /// created or updated from, the legacy ids in the cross-reference tables (script 156), and the background queue dbo.LegacySyncQueue (script 157).
    /// </summary>
    public interface ILegacySyncRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one diocese (also a deleted one) with its administrator and its legacy link.
        /// </summary>
        /// <param name="dioceseId">The diocese identifier.</param>
        /// <returns>The diocese, or null when there is no such diocese.</returns>
        Task<LegacySyncDioceseResult?> GetDioceseAsync(int dioceseId);

        /// <summary>
        /// Reads one parish (also a deleted one) with its legacy link and its diocese's legacy id.
        /// </summary>
        /// <param name="parishId">The parish identifier.</param>
        /// <returns>The parish, or null when there is no such parish.</returns>
        Task<LegacySyncParishResult?> GetParishAsync(int parishId);

        /// <summary>
        /// Reads one account with the legacy diocese of its diocese and its own legacy login.
        /// </summary>
        /// <param name="userId">The account identifier.</param>
        /// <returns>The account, or null when there is no such account.</returns>
        Task<LegacySyncUserResult?> GetUserAsync(int userId);

        /// <summary>
        /// Reads the legacy logins in use, of every legacy diocese, whose account may no longer use them, by account id.
        /// </summary>
        /// <param name="maxRows">The most rows to read.</param>
        /// <returns>The logins.</returns>
        Task<List<LegacySyncRemovedUserResult>> GetRemovedUsersAsync(int maxRows);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Asks for a copy: the waiting queue row of that kind and row becomes due again, or a new row is added.
        /// </summary>
        /// <param name="kind">What to copy.</param>
        /// <param name="entityId">The diocese or parish identifier.</param>
        /// <returns>The rows changed (1).</returns>
        Task<int> EnqueueAsync(LegacySyncKind kind, int entityId);

        /// <summary>
        /// Adds a parish row for every live main parish of the diocese without a legacy link and without a waiting row.
        /// </summary>
        /// <param name="dioceseId">The diocese identifier.</param>
        /// <returns>The number of rows added.</returns>
        Task<int> EnqueuePendingParishesAsync(int dioceseId);

        /// <summary>
        /// Takes up to maxRows due, unclaimed queue rows and claims them for lockSeconds (two workers never take one row).
        /// </summary>
        /// <param name="maxRows">The most rows to take.</param>
        /// <param name="lockSeconds">How long the claim lasts.</param>
        /// <returns>The claimed rows, dioceses before parishes.</returns>
        Task<List<LegacySyncQueueItemResult>> ClaimAsync(int maxRows, int lockSeconds);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Stores the legacy link of a live diocese that has none, with the administrator's own legacy login.
        /// </summary>
        /// <param name="dioceseId">The diocese identifier.</param>
        /// <param name="link">The legacy diocese id and the administrator's legacy login.</param>
        /// <returns>1 stored, 0 not stored (no such live diocese or already linked), -1 the legacy diocese or login belongs to another row.</returns>
        Task<int> SaveDioceseLinkAsync(int dioceseId, LegacyDioceseLink link);

        /// <summary>
        /// Stores the legacy link of a live parish that has none.
        /// </summary>
        /// <param name="parishId">The parish identifier.</param>
        /// <param name="legacyParishId">The legacy parish id.</param>
        /// <returns>1 stored, 0 not stored (no such live parish or already linked), -1 another parish has that legacy parish.</returns>
        Task<int> SaveParishLinkAsync(int parishId, int legacyParishId);

        /// <summary>
        /// Stores or replaces the own legacy login of a live account.
        /// </summary>
        /// <param name="userId">The account identifier.</param>
        /// <param name="legacyDioceseId">The legacy diocese of the login.</param>
        /// <param name="link">The legacy login (SiteLoginID and user row).</param>
        /// <returns>1 stored, 0 no such live account, -1 another account has that legacy login.</returns>
        Task<int> SaveUserLinkAsync(int userId, int legacyDioceseId, LegacyUserLink link);

        /// <summary>
        /// Marks the legacy login of an account as disabled.
        /// </summary>
        /// <param name="userId">The account identifier.</param>
        /// <param name="legacySiteLoginId">The SiteLoginID of the login.</param>
        /// <returns>The rows changed (1, or 0 when it was disabled already).</returns>
        Task<int> SetUserDisabledAsync(int userId, int legacySiteLoginId);

        /// <summary>
        /// Ends a claimed queue row that was done or needs nothing: it is removed, unless the same copy was asked for again meanwhile (then it runs again).
        /// </summary>
        /// <param name="id">The queue row identifier.</param>
        /// <param name="version">The version the row had when it was claimed.</param>
        /// <returns>1 removed, 0 kept for another run.</returns>
        Task<int> CompleteAsync(long id, int version);

        /// <summary>
        /// Records a failed attempt of a claimed queue row: the next try after the delay, or given up.
        /// </summary>
        /// <param name="failure">The row, its claimed version, the reason, the delay and whether to give up.</param>
        /// <returns>The rows changed.</returns>
        Task<int> FailAsync(LegacySyncQueueFailureDTO failure);

        #endregion PUT Methods
    }
}
