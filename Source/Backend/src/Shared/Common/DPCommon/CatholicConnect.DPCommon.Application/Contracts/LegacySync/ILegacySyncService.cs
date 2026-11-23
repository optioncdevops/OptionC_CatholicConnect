namespace CatholicConnect.DPCommon.Application.Contracts.LegacySync
{
    /// <summary>
    /// The legacy sync operations shared by the Diocese and Parish services (owner decisions O16 to O18): copy a diocese or parish to the legacy OptionC
    /// database (create or update), soft-delete it there, give an account its own legacy login and disable the logins of removed accounts, through the shared
    /// ILegacyDioceseSyncClient, storing the legacy ids in the cross-reference tables. Run by the background worker (queue rows) and, for an account's own login,
    /// by the Diocese API's forwarder. No method throws.
    /// </summary>
    public interface ILegacySyncService
    {
        #region POST Methods

        /// <summary>
        /// Writes the current values over the legacy diocese of a linked diocese; creates the legacy diocese of an unlinked one (the administrator's login gets
        /// a random password; the log says the administrator must reset it in the legacy system). Then queues the diocese's unlinked parishes.
        /// </summary>
        /// <param name="dioceseId">The diocese identifier.</param>
        /// <returns>Done, Skipped (deleted, unknown, no administrator e-mail) or Failed.</returns>
        Task<LegacySyncOutcome> SyncDioceseAsync(int dioceseId);

        /// <summary>
        /// Writes the current values over the legacy parish of a linked parish; creates the legacy parish of an unlinked main parish of a linked diocese.
        /// </summary>
        /// <param name="parishId">The parish identifier.</param>
        /// <returns>Done, Skipped (deleted, unknown, mission parish, diocese not linked) or Failed.</returns>
        Task<LegacySyncOutcome> SyncParishAsync(int parishId);

        /// <summary>
        /// Gives a live diocese account of a linked diocese its own legacy login, or brings that login up to date, and stores it.
        /// </summary>
        /// <param name="userId">The account identifier.</param>
        /// <returns>The SiteLoginID of the account's legacy login; 0 when it may have none (not usable, diocese not linked, legacy refusal); null when the
        /// legacy API could not be asked (the caller may keep the login the account already had).</returns>
        Task<int?> SyncUserAsync(int userId);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Disables the legacy logins in use, of every legacy diocese, whose account was deleted, deactivated, locked, lost Diocese portal access, moved, or
        /// whose diocese is deleted or closed (at most LegacySyncLimits.MaxRemovedUsersPerSweep, stopping at the first failure).
        /// </summary>
        /// <returns>The number of logins disabled.</returns>
        Task<int> DisableRemovedUsersAsync();

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Soft-deletes the legacy diocese of a deleted diocese.
        /// </summary>
        /// <param name="dioceseId">The diocese identifier.</param>
        /// <returns>Done, Skipped (no legacy link) or Failed.</returns>
        Task<LegacySyncOutcome> DeleteDioceseAsync(int dioceseId);

        /// <summary>
        /// Soft-deletes the legacy parish of a deleted parish.
        /// </summary>
        /// <param name="parishId">The parish identifier.</param>
        /// <returns>Done, Skipped (no legacy link) or Failed.</returns>
        Task<LegacySyncOutcome> DeleteParishAsync(int parishId);

        #endregion DELETE Methods
    }
}
