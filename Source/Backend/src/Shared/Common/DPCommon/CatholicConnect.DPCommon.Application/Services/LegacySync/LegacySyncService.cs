namespace CatholicConnect.DPCommon.Application.Services.LegacySync
{
    /// <summary>
    /// Business-logic implementation of ILegacySyncService for the DPCommon library (owner decisions O16 to O18).
    /// Service Responsibility:
    /// - Reads what a legacy diocese, parish or account login is created or updated from (ILegacySyncRepository), calls the legacy API through the shared
    ///   ILegacyDioceseSyncClient, stores the legacy ids in the cross-reference tables and logs every failure with ids only. It never throws.
    /// </summary>
    public class LegacySyncService(ILegacySyncRepository repository, ILegacyDioceseSyncClient client, ILogger<LegacySyncService> logger): ILegacySyncService
    {
        #region POST Methods

        /// <summary>
        /// Brings the legacy diocese of a live diocese in step: updates it when linked, creates it when not.
        /// </summary>
        /// <remarks>
        /// Purpose: The diocese queue row (LegacySyncKind.Diocese) of owner decisions O16 to O18: an Acutis diocese save without a typed password, a Diocese
        /// Profile save, or the retry of a create that failed.
        /// Request Flow: LegacySyncProcessor.ProcessDueAsync() -> LegacySyncService.SyncDioceseAsync() -> ILegacySyncRepository and ILegacyDioceseSyncClient.
        /// Business Logic: An unknown or deleted diocese is Skipped. A linked diocese: UpdateDiocese with the name, address and closed state (Failed when
        /// refused), then its unlinked parishes are queued. An unlinked diocese: without an administrator e-mail it is Skipped (logged); otherwise
        /// CreateDiocese with a random password (the typed password is only known to the Acutis save, which creates inline; the log says the administrator
        /// must reset it in the legacy system); the link is stored only when the diocese is still live and unlinked and neither legacy id belongs to another
        /// row, then the unlinked parishes are queued.
        /// Repository Interaction: GetDioceseAsync, SaveDioceseLinkAsync, EnqueuePendingParishesAsync.
        /// Response Details: Done, Skipped or Failed (also on an exception, logged).
        /// </remarks>
        /// <param name="dioceseId">The diocese identifier.</param>
        /// <returns>The outcome.</returns>
        public async Task<LegacySyncOutcome> SyncDioceseAsync(int dioceseId)
        {
            try
            {
                var diocese = await repository.GetDioceseAsync(dioceseId);
                if (diocese is null || diocese.IsDeleted)
                {
                    return LegacySyncOutcome.Skipped;
                }

                string? state = string.IsNullOrWhiteSpace(diocese.StateCode) ? diocese.StateName : diocese.StateCode;
                if (diocese.LegacyDioceseId is not null)
                {
                    bool updated = await client.UpdateDioceseAsync(new LegacyDioceseUpdateRequest
                    {
                        LegacyDioceseId = diocese.LegacyDioceseId.Value,
                        Name = diocese.Name,
                        Address = diocese.AddressLine1,
                        City = diocese.City,
                        State = state,
                        Zip = diocese.ZipCode,
                        Country = diocese.CountryName,
                        Phone = diocese.Phone,
                        Fax = diocese.Fax,
                        Website = diocese.Website,
                        IsClosed = diocese.IsClosed
                    });
                    if (!updated)
                    {
                        AppLogger.LogWarning(logger, null, DPCommonLogMessages.LegacyDioceseUpdateFailed, diocese.LegacyDioceseId.Value, dioceseId);
                        return LegacySyncOutcome.Failed;
                    }

                    _ = await repository.EnqueuePendingParishesAsync(dioceseId);
                    return LegacySyncOutcome.Done;
                }

                if (string.IsNullOrWhiteSpace(diocese.AdminEmail))
                {
                    AppLogger.LogWarning(logger, null, DPCommonLogMessages.LegacyDioceseNoAdministrator, dioceseId);
                    return LegacySyncOutcome.Skipped;
                }

                var link = await client.CreateDioceseAsync(new LegacyDioceseCreateRequest
                {
                    Name = diocese.Name,
                    Address = diocese.AddressLine1,
                    City = diocese.City,
                    State = state,
                    Zip = diocese.ZipCode,
                    Country = diocese.CountryName,
                    Phone = diocese.Phone,
                    Fax = diocese.Fax,
                    Website = diocese.Website,
                    AdminFirstName = diocese.AdminFirstName ?? string.Empty,
                    AdminLastName = diocese.AdminLastName ?? string.Empty,
                    AdminEmail = diocese.AdminEmail,
                    Password = CommonMethods.GenerateRandomPassword(LegacySyncLimits.RandomPasswordLength)
                });
                if (link is null)
                {
                    AppLogger.LogWarning(logger, null, DPCommonLogMessages.LegacyDioceseCreateFailed, dioceseId);
                    return LegacySyncOutcome.Failed;
                }

                int stored = await repository.SaveDioceseLinkAsync(dioceseId, link);
                if (stored != (int)DefaultNumber.One)
                {
                    AppLogger.LogWarning(logger, null, DPCommonLogMessages.LegacyDioceseLinkNotStored, link.LegacyDioceseId, dioceseId, stored);
                    return LegacySyncOutcome.Failed;
                }

                AppLogger.LogWarning(logger, null, DPCommonLogMessages.LegacyDioceseRandomPassword, dioceseId, link.LegacyDioceseId, link.LegacySiteLoginId);
                _ = await repository.EnqueuePendingParishesAsync(dioceseId);
                return LegacySyncOutcome.Done;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.LegacySyncFailed, nameof(SyncDioceseAsync), dioceseId);
                return LegacySyncOutcome.Failed;
            }
        }

        /// <summary>
        /// Brings the legacy parish of a live main parish in step: updates it when linked, creates it (when its diocese is linked) when not.
        /// </summary>
        /// <remarks>
        /// Purpose: The parish queue row (LegacySyncKind.Parish) of owner decisions O16 to O18: a parish save in Acutis, the Diocese portal, the Parish
        /// portal's Church Profile or an Excel import.
        /// Request Flow: LegacySyncProcessor.ProcessDueAsync() -> LegacySyncService.SyncParishAsync() -> ILegacySyncRepository and ILegacyDioceseSyncClient.
        /// Business Logic: An unknown, deleted or mission parish is Skipped. A parish of a diocese that is not linked is Skipped and logged (it is queued again
        /// when the diocese is linked). A linked parish: UpdateParish. An unlinked parish: CreateParish; the legacy id is stored only when the parish is still
        /// live and unlinked and no other parish has it.
        /// Repository Interaction: GetParishAsync, SaveParishLinkAsync.
        /// Response Details: Done, Skipped or Failed (also on an exception, logged).
        /// </remarks>
        /// <param name="parishId">The parish identifier.</param>
        /// <returns>The outcome.</returns>
        public async Task<LegacySyncOutcome> SyncParishAsync(int parishId)
        {
            try
            {
                var parish = await repository.GetParishAsync(parishId);
                if (parish is null || parish.IsDeleted || parish.MainParishId is not null)
                {
                    return LegacySyncOutcome.Skipped;
                }

                if (parish.LegacyDioceseId is null)
                {
                    AppLogger.LogInformation(logger, null, DPCommonLogMessages.LegacyParishSkippedNotLinked, parishId, parish.DioceseId);
                    return LegacySyncOutcome.Skipped;
                }

                if (parish.LegacyParishId is not null)
                {
                    bool updated = await client.UpdateParishAsync(new LegacyParishUpdateRequest
                    {
                        LegacyDioceseId = parish.LegacyDioceseId.Value,
                        LegacyParishId = parish.LegacyParishId.Value,
                        Name = parish.Name,
                        Code = parish.Code,
                        Address = parish.AddressLine1,
                        City = parish.City,
                        State = parish.StateCode,
                        Zip = parish.ZipCode,
                        Phone = parish.Phone,
                        Email = parish.Email,
                        Website = parish.Website
                    });
                    if (!updated)
                    {
                        AppLogger.LogWarning(logger, null, DPCommonLogMessages.LegacyParishUpdateFailed, parish.LegacyParishId.Value, parishId);
                        return LegacySyncOutcome.Failed;
                    }

                    return LegacySyncOutcome.Done;
                }

                int? legacyParishId = await client.CreateParishAsync(new LegacyParishCreateRequest
                {
                    LegacyDioceseId = parish.LegacyDioceseId.Value,
                    Name = parish.Name,
                    Code = parish.Code,
                    Address = parish.AddressLine1,
                    City = parish.City,
                    State = parish.StateCode,
                    Zip = parish.ZipCode,
                    Phone = parish.Phone,
                    Email = parish.Email,
                    Website = parish.Website
                });
                if (legacyParishId is null)
                {
                    AppLogger.LogWarning(logger, null, DPCommonLogMessages.LegacyParishCreateFailed, parishId);
                    return LegacySyncOutcome.Failed;
                }

                int stored = await repository.SaveParishLinkAsync(parishId, legacyParishId.Value);
                if (stored != (int)DefaultNumber.One)
                {
                    AppLogger.LogWarning(logger, null, DPCommonLogMessages.LegacyParishLinkNotStored, legacyParishId.Value, parishId, stored);
                    return LegacySyncOutcome.Failed;
                }

                return LegacySyncOutcome.Done;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.LegacySyncFailed, nameof(SyncParishAsync), parishId);
                return LegacySyncOutcome.Failed;
            }
        }

        /// <summary>
        /// Gives a live diocese account of a linked diocese its own legacy login, or brings that login up to date, and stores it.
        /// </summary>
        /// <remarks>
        /// Purpose: Owner decision O17: every diocese account acts as its own legacy login. Run by the Diocese API's forwarder before a school page call when the
        /// account has no login in use for its diocese's legacy diocese or was changed after the last sync (inline: the call needs the answer).
        /// Request Flow: LegacyDioceseService.GetForwardAccessAsync() -> LegacySyncService.SyncUserAsync() -> ILegacySyncRepository and ILegacyDioceseSyncClient.
        /// Business Logic: An unknown or unusable account (deleted, inactive, locked, without Diocese portal access), one without an e-mail (allowed since script
        /// 121; the e-mail is the legacy user name) or one whose diocese is not linked gets no login (0). SyncUser gets the legacy diocese, the account's current login when it belongs to that legacy diocese (else 0), the e-mail, the names and
        /// ReEnable = true only when Catholic Connect disabled that login itself; the legacy API updates that login or creates one with a random password and
        /// refuses when the e-mail belongs to another legacy user or the legacy side disabled the login (security review 2026-11-23). A refusal, or a login
        /// another account holds, is 0 (logged); the answer is stored (dbo.LegacyUserXref). When the legacy API is not configured or not reachable the answer
        /// is null, and the caller may keep the login the account already had.
        /// Repository Interaction: GetUserAsync, SaveUserLinkAsync.
        /// Response Details: The SiteLoginID to act as; 0 for no login; null when the legacy API could not be asked (also on an exception, logged).
        /// </remarks>
        /// <param name="userId">The account identifier.</param>
        /// <returns>The SiteLoginID of the account's legacy login, 0 for none, or null when the legacy API could not be asked.</returns>
        public async Task<int?> SyncUserAsync(int userId)
        {
            try
            {
                if (!client.IsConfigured)
                {
                    return null;
                }

                var user = await repository.GetUserAsync(userId);
                if (user is null || !user.IsUsable || user.LegacyDioceseId is null || string.IsNullOrWhiteSpace(user.Email))
                {
                    return (int)DefaultNumber.Zero;
                }

                int legacyDioceseId = user.LegacyDioceseId.Value;
                bool isSameLegacyDiocese = user.LinkedLegacyDioceseId == legacyDioceseId;
                var link = await client.SyncUserAsync(new LegacyUserSyncRequest
                {
                    LegacyDioceseId = legacyDioceseId,
                    LegacySiteLoginId = isSameLegacyDiocese ? user.LegacySiteLoginId ?? 0 : 0,
                    FirstName = user.FirstName,
                    LastName = user.LastName ?? string.Empty,
                    Email = user.Email,
                    ReEnable = isSameLegacyDiocese && user.IsDisabled
                });
                if (link is null || link.LegacySiteLoginId <= 0)
                {
                    AppLogger.LogWarning(logger, null, DPCommonLogMessages.LegacyUserSyncFailed, userId, legacyDioceseId);
                    return link is null ? null : (int)DefaultNumber.Zero;
                }

                int stored = await repository.SaveUserLinkAsync(userId, legacyDioceseId, link);
                if (stored != (int)DefaultNumber.One)
                {
                    AppLogger.LogWarning(logger, null, DPCommonLogMessages.LegacyUserLinkNotStored, link.LegacySiteLoginId, userId, stored);
                    return (int)DefaultNumber.Zero;
                }

                return link.LegacySiteLoginId;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.LegacySyncFailed, nameof(SyncUserAsync), userId);
                return null;
            }
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Disables the legacy logins in use, of every legacy diocese, whose account may no longer use them.
        /// </summary>
        /// <remarks>
        /// Purpose: Owner decisions O17 and O18: an account deleted, deactivated, locked, without Diocese portal access, moved to another diocese, or in a
        /// deleted or closed diocese loses its legacy login too, within one sweep of the background worker, whichever screen changed it.
        /// Request Flow: LegacySyncProcessor.SweepRemovedUsersAsync() -> LegacySyncService.DisableRemovedUsersAsync() -> ILegacyDioceseSyncClient.DisableUserAsync().
        /// Business Logic: At most LegacySyncLimits.MaxRemovedUsersPerSweep logins, one legacy call each; a login is marked disabled only after the legacy API
        /// confirmed; the first refusal or failure stops the sweep (logged; tried again on the next sweep).
        /// Repository Interaction: GetRemovedUsersAsync, SetUserDisabledAsync.
        /// Response Details: The number of logins disabled; 0 on an exception (logged).
        /// </remarks>
        /// <returns>The number of logins disabled.</returns>
        public async Task<int> DisableRemovedUsersAsync()
        {
            try
            {
                int disabled = 0;
                foreach (var removed in await repository.GetRemovedUsersAsync(LegacySyncLimits.MaxRemovedUsersPerSweep))
                {
                    if (!await client.DisableUserAsync(removed.LegacyDioceseId, removed.LegacySiteLoginId))
                    {
                        AppLogger.LogWarning(logger, null, DPCommonLogMessages.LegacyUserDisableFailed, removed.LegacySiteLoginId, removed.UserId);
                        break;
                    }

                    disabled += await repository.SetUserDisabledAsync(removed.UserId, removed.LegacySiteLoginId);
                }

                return disabled;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.LegacySyncFailed, nameof(DisableRemovedUsersAsync), 0);
                return 0;
            }
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Soft-deletes the legacy diocese of a deleted diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The diocese delete queue row (LegacySyncKind.DioceseDelete) of owner decisions O16 and O18.
        /// Request Flow: LegacySyncProcessor.ProcessDueAsync() -> LegacySyncService.DeleteDioceseAsync() -> ILegacyDioceseSyncClient.DeleteDioceseAsync().
        /// Business Logic: A diocese without a legacy link is Skipped; the link stays on the deleted row.
        /// Repository Interaction: GetDioceseAsync.
        /// Response Details: Done, Skipped or Failed (also on an exception, logged).
        /// </remarks>
        /// <param name="dioceseId">The diocese identifier.</param>
        /// <returns>The outcome.</returns>
        public async Task<LegacySyncOutcome> DeleteDioceseAsync(int dioceseId)
        {
            try
            {
                var diocese = await repository.GetDioceseAsync(dioceseId);
                if (diocese?.LegacyDioceseId is null)
                {
                    return LegacySyncOutcome.Skipped;
                }

                if (!await client.DeleteDioceseAsync(diocese.LegacyDioceseId.Value))
                {
                    AppLogger.LogWarning(logger, null, DPCommonLogMessages.LegacyDioceseDeleteFailed, diocese.LegacyDioceseId.Value, dioceseId);
                    return LegacySyncOutcome.Failed;
                }

                return LegacySyncOutcome.Done;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.LegacySyncFailed, nameof(DeleteDioceseAsync), dioceseId);
                return LegacySyncOutcome.Failed;
            }
        }

        /// <summary>
        /// Soft-deletes the legacy parish of a deleted parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The parish delete queue row (LegacySyncKind.ParishDelete) of owner decisions O16 and O18.
        /// Request Flow: LegacySyncProcessor.ProcessDueAsync() -> LegacySyncService.DeleteParishAsync() -> ILegacyDioceseSyncClient.DeleteParishAsync().
        /// Business Logic: A parish without a legacy link, or of a diocese without one, is Skipped.
        /// Repository Interaction: GetParishAsync.
        /// Response Details: Done, Skipped or Failed (also on an exception, logged).
        /// </remarks>
        /// <param name="parishId">The parish identifier.</param>
        /// <returns>The outcome.</returns>
        public async Task<LegacySyncOutcome> DeleteParishAsync(int parishId)
        {
            try
            {
                var parish = await repository.GetParishAsync(parishId);
                if (parish?.LegacyParishId is null || parish.LegacyDioceseId is null)
                {
                    return LegacySyncOutcome.Skipped;
                }

                if (!await client.DeleteParishAsync(parish.LegacyDioceseId.Value, parish.LegacyParishId.Value))
                {
                    AppLogger.LogWarning(logger, null, DPCommonLogMessages.LegacyParishDeleteFailed, parish.LegacyParishId.Value, parishId);
                    return LegacySyncOutcome.Failed;
                }

                return LegacySyncOutcome.Done;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.LegacySyncFailed, nameof(DeleteParishAsync), parishId);
                return LegacySyncOutcome.Failed;
            }
        }

        #endregion DELETE Methods
    }
}
