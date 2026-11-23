namespace CatholicConnect.Unified.LegacyDioceseApi
{
    /// <summary>
    /// Client of the CatholicConnectSync endpoints of the legacy OptionC Diocese API (owner decision O16 of
    /// Doc/Migration/OptionCDioceseApi/03-implementation-plan.md): when a diocese or a parish is created or deleted in Catholic Connect, the same
    /// happens in the legacy database through these calls; an update writes the current values over the linked legacy row and every diocese account gets
    /// its own legacy login (owner decision O17, 2026-11-23). Implemented in CatholicConnect.Core (LegacyDioceseSyncClient, registered by
    /// AddLegacyDioceseSyncSetup) so every API that creates or deletes dioceses or parishes uses the same code. No method throws: a failure is logged
    /// (action and status only) and answered with null or false, so the caller's own save always stands.
    /// </summary>
    public interface ILegacyDioceseSyncClient
    {
        /// <summary>
        /// Gets a value indicating whether LegacyDioceseApi:BaseUrl is an absolute http or https address and LegacyDioceseApi:SyncSigningKey (the sync-only key, owner decision O18) is set.
        /// When false, no method makes a call.
        /// </summary>
        bool IsConfigured { get; }

        /// <summary>
        /// Creates the legacy diocese and its one legacy login (or reuses a live legacy diocese of the same name and its login).
        /// </summary>
        /// <param name="request">The diocese and its administrator, with the password the login gets (used only in this call, never logged).</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>The legacy ids, or null when not configured or the call failed.</returns>
        Task<LegacyDioceseLink?> CreateDioceseAsync(LegacyDioceseCreateRequest request, CancellationToken cancellationToken = default);

        /// <summary>
        /// Soft-deletes the legacy diocese (IsDeleted = 1, IsDioceseClosed = 1).
        /// </summary>
        /// <param name="legacyDioceseId">The legacy diocese id.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>True when the legacy API answered success.</returns>
        Task<bool> DeleteDioceseAsync(int legacyDioceseId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Creates the legacy parish in its legacy diocese (or reuses the live legacy parish of the same name there).
        /// </summary>
        /// <param name="request">The parish and its legacy diocese.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>The legacy parish id (negative), or null when not configured or the call failed.</returns>
        Task<int?> CreateParishAsync(LegacyParishCreateRequest request, CancellationToken cancellationToken = default);

        /// <summary>
        /// Soft-deletes a legacy parish of a legacy diocese.
        /// </summary>
        /// <param name="legacyDioceseId">The legacy diocese id of the parish.</param>
        /// <param name="legacyParishId">The legacy parish id.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>True when the legacy API answered success.</returns>
        Task<bool> DeleteParishAsync(int legacyDioceseId, int legacyParishId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Writes the current name, address and closed state of a linked diocese over its legacy diocese.
        /// </summary>
        /// <param name="request">The legacy diocese id and the values.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>True when the legacy API answered success.</returns>
        Task<bool> UpdateDioceseAsync(LegacyDioceseUpdateRequest request, CancellationToken cancellationToken = default);

        /// <summary>
        /// Writes the current values of a linked parish over its legacy parish.
        /// </summary>
        /// <param name="request">The legacy diocese and parish ids and the values.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>True when the legacy API answered success.</returns>
        Task<bool> UpdateParishAsync(LegacyParishUpdateRequest request, CancellationToken cancellationToken = default);

        /// <summary>
        /// Gives a diocese account its own legacy login, or brings that login up to date (names and user name) and re-enables it.
        /// </summary>
        /// <param name="request">The legacy diocese, the account's current legacy login (0 when none) and its e-mail and names.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>The legacy login; a link with LegacySiteLoginId 0 when the legacy API refused it (400, 404, 409: no login for this account); null when not
        /// configured, unreachable or failing (5xx), so a caller may keep a login it already had.</returns>
        Task<LegacyUserLink?> SyncUserAsync(LegacyUserSyncRequest request, CancellationToken cancellationToken = default);

        /// <summary>
        /// Disables a legacy login (IsLoginDisabled = 1; the legacy user row is kept) of an account that may no longer use it.
        /// </summary>
        /// <param name="legacyDioceseId">The legacy diocese id of the login.</param>
        /// <param name="legacySiteLoginId">The SiteLoginID of the login.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>True when the legacy API answered success.</returns>
        Task<bool> DisableUserAsync(int legacyDioceseId, int legacySiteLoginId, CancellationToken cancellationToken = default);
    }
}
