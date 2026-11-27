namespace CatholicConnect.ParishAcutis.Application.Services.LegacySync
{
    /// <summary>
    /// Business-logic implementation of ILegacySyncService for the ParishAcutis microservice (owner decisions O16 to O18).
    /// Service Responsibility:
    /// - Creates the legacy diocese of a new diocese inline, with the administrator's typed password (the only legacy call this API makes, with the sync-only
    ///   key), and queues every other copy (dbo.LegacySyncQueue) for the background worker of the Diocese API. It never throws and never changes the outcome
    ///   of the user's save; failures are logged with ids only.
    /// </summary>
    public class LegacySyncService(ILegacySyncRepository repository, ILegacyDioceseSyncClient client, ILogger<LegacySyncService> logger): ILegacySyncService
    {
        #region POST Methods

        /// <summary>
        /// Copies a saved diocese to the legacy system: creates it inline when it is new and the typed password is known, otherwise queues it.
        /// </summary>
        /// <remarks>
        /// Purpose: The diocese half of owner decisions O16 to O18, run after every successful Acutis diocese insert and update.
        /// Request Flow: DioceseService.AddDioceseAsync() / UpdateDioceseAsync() -> LegacySyncService.SyncDioceseAsync() -> ILegacyDioceseSyncClient and ILegacySyncRepository.
        /// Business Logic: Only a live, unlinked diocese with an administrator e-mail and a typed password is created here (the password cannot wait in a
        /// queue): CreateDiocese with the administrator's e-mail, name and typed password, then the legacy diocese and the administrator's own login are stored
        /// and the diocese's unlinked parishes queued. Everything else is queued as LegacySyncKind.Diocese: a linked diocese (the worker updates it), a save
        /// without a password, the legacy sync not configured, or an inline create that failed (the worker then creates it with a random password and logs that
        /// the administrator must reset it). The password is never logged.
        /// Repository Interaction: GetDioceseAsync, SaveDioceseLinkAsync, EnqueuePendingParishesAsync, EnqueueAsync.
        /// Response Details: True when the legacy diocese was created or the copy queued; false on an exception (logged).
        /// </remarks>
        /// <param name="dioceseId">The diocese identifier.</param>
        /// <param name="password">The administrator's typed password, or empty.</param>
        /// <returns>True when the legacy diocese was created or the copy queued.</returns>
        public async Task<bool> SyncDioceseAsync(int dioceseId, string? password)
        {
            try
            {
                if (!string.IsNullOrEmpty(password) && client.IsConfigured
                    && await repository.GetDioceseAsync(dioceseId) is { IsDeleted: false, LegacyDioceseId: null } diocese && !string.IsNullOrWhiteSpace(diocese.AdminEmail))
                {
                    var link = await client.CreateDioceseAsync(new LegacyDioceseCreateRequest
                    {
                        Name = diocese.Name,
                        Address = diocese.AddressLine1,
                        City = diocese.City,
                        State = string.IsNullOrWhiteSpace(diocese.StateCode) ? diocese.StateName : diocese.StateCode,
                        Zip = diocese.ZipCode,
                        Country = diocese.CountryName,
                        Phone = diocese.Phone,
                        Fax = diocese.Fax,
                        Website = diocese.Website,
                        AdminFirstName = diocese.AdminFirstName ?? string.Empty,
                        AdminLastName = diocese.AdminLastName ?? string.Empty,
                        AdminEmail = diocese.AdminEmail,
                        Password = password
                    });
                    int stored = link is null ? (int)DefaultNumber.Zero : await repository.SaveDioceseLinkAsync(dioceseId, link);
                    if (stored == (int)DefaultNumber.One)
                    {
                        _ = await repository.EnqueuePendingParishesAsync(dioceseId);
                        return true;
                    }

                    AppLogger.LogWarning(logger, null, ParishAcutisLogMessages.LegacyDioceseCreateFailed, dioceseId, stored);
                }

                return await repository.EnqueueAsync(LegacySyncKind.Diocese, dioceseId) > 0;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.LegacySyncFailed, nameof(SyncDioceseAsync), dioceseId);
                return false;
            }
        }

        /// <summary>
        /// Queues one copy to the legacy system for the background worker.
        /// </summary>
        /// <remarks>
        /// Purpose: Owner decision O18: an Acutis parish save, a parish delete or a diocese delete answers at once; the worker of the Diocese API makes the legacy
        /// call and retries a failure.
        /// Request Flow: ParishService / DioceseService -> LegacySyncService.QueueAsync() -> ILegacySyncRepository.EnqueueAsync().
        /// Business Logic: A waiting request for the same kind and row becomes due again.
        /// Repository Interaction: EnqueueAsync.
        /// Response Details: True when queued; false on an exception (logged).
        /// </remarks>
        /// <param name="kind">What to copy (Parish, DioceseDelete or ParishDelete; a diocese save goes through SyncDioceseAsync).</param>
        /// <param name="entityId">The diocese or parish identifier.</param>
        /// <returns>True when queued.</returns>
        public async Task<bool> QueueAsync(LegacySyncKind kind, int entityId)
        {
            try
            {
                return await repository.EnqueueAsync(kind, entityId) > 0;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.LegacyQueueAddFailed, kind, entityId);
                return false;
            }
        }

        #endregion POST Methods
    }
}
