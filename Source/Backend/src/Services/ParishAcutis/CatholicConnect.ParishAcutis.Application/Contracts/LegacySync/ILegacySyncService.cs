namespace CatholicConnect.ParishAcutis.Application.Contracts.LegacySync
{
    /// <summary>
    /// The legacy sync of the Acutis diocese and parish screens (owner decisions O16 to O18): a new diocese is created in the legacy OptionC database inline,
    /// with the administrator's typed password; every other copy (diocese update, parish create, update and delete, diocese delete) is queued in
    /// dbo.LegacySyncQueue for the background worker of the Diocese API, which retries failures. No method throws and none changes the outcome of the user's
    /// save: a failure is logged (ids only, never a password or personal data).
    /// </summary>
    public interface ILegacySyncService
    {
        #region POST Methods

        /// <summary>
        /// Creates the legacy diocese (and the administrator's own legacy login) of a live, unlinked diocese inline when the typed password is known; otherwise,
        /// or when that call fails, queues the diocese for the background worker (which updates a linked diocese, or creates it with a random password).
        /// </summary>
        /// <param name="dioceseId">The diocese identifier.</param>
        /// <param name="password">The administrator's typed password (insert, or update with a new password), or empty.</param>
        /// <returns>True when the legacy diocese was created or the copy queued.</returns>
        Task<bool> SyncDioceseAsync(int dioceseId, string? password);

        /// <summary>
        /// Queues one copy for the background worker: a parish create or update (LegacySyncKind.Parish), a diocese delete or a parish delete.
        /// </summary>
        /// <param name="kind">What to copy.</param>
        /// <param name="entityId">The diocese or parish identifier.</param>
        /// <returns>True when queued.</returns>
        Task<bool> QueueAsync(LegacySyncKind kind, int entityId);

        #endregion POST Methods
    }
}
