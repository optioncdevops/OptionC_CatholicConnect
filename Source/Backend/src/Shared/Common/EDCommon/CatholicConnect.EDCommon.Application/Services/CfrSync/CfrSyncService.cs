namespace CatholicConnect.EDCommon.Application.Services.CfrSync
{
    /// <summary>
    /// Business-logic implementation of ICfrSyncService, shared by the Event and Donor services.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the CFR Sync tab, decides what is sent to CFR.Sync (the pushes themselves are ICfrPushService's), reads the status, list and source data
    ///   through ICfrSyncRepository and logs failures; the organisation is the one named by the request (the SuperAdmin edits any organisation); the push of a user carries the current password (read in SQL, never logged or audited).
    /// </summary>
    public class CfrSyncService(ICfrSyncRepository repository, ICfrPushService pushService, ICfrSyncClient cfrSyncClient, UserContextData userContext, ILogger<CfrSyncService> logger): ICfrSyncService
    {
        #region GET Methods

        /// <summary>
        /// Returns the CFR sync status of an organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the top of the CFR Sync tab.
        /// Request Flow: CfrSyncController.GetCfrSyncStatus() -> CfrSyncService.GetCfrSyncStatusAsync() -> ICfrSyncRepository.GetCfrSyncStatusAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: The overall status is Failed when the latest push of a row was refused by either CFR product, Success when the organisation and its primary administrator were accepted by BOTH products (Event and Donor, owner 2026-12-03), else Not Synced.
        /// Repository Interaction: Calls ICfrSyncRepository.GetCfrSyncStatusAsync().
        /// Response Details: Success with "Data retrieved successfully." and the overview; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The organisation.</param>
        /// <returns>ResultArgs containing the overview.</returns>
        public async Task<ResultArgs> GetCfrSyncStatusAsync(CfrOrganizationDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var overview = await repository.GetCfrSyncStatusAsync(query.OrganizationId);
                    if (overview is null)
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                    }
                    else
                    {
                        bool adminSynced = CfrSyncConstants.Products.All(product => overview.Audit.Any(row => row.EntityType == CfrSyncConstants.UserEntity && row.ProductId == (int)product && row.Success));
                        overview.Status = overview.FailedCount > 0
                            ? CfrSyncConstants.FailedStatus
                            : (overview.HasBeenMigrated && (adminSynced || !overview.HasPrimaryAdmin) ? CfrSyncConstants.SuccessStatus : CfrSyncConstants.NotSyncedStatus);
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                        result.ResultData = overview;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EDCommonLogMessages.GetCfrSyncStatusFailed, query.OrganizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the organisation and its eligible users with the status of each.
        /// </summary>
        /// <remarks>
        /// Purpose: The table of the CFR Sync tab (who is migrated).
        /// Request Flow: CfrSyncController.GetCfrSyncList() -> CfrSyncService.GetCfrSyncListAsync() -> ICfrSyncRepository.GetCfrSyncListAsync().
        /// Validation Details: CfrSyncListQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Paging, search and sort happen in SQL.
        /// Repository Interaction: Calls ICfrSyncRepository.GetCfrSyncListAsync().
        /// Response Details: Success with "Data retrieved successfully." and a PagedResult; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The organisation, paging, search and sort.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetCfrSyncListAsync(CfrSyncListQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetCfrSyncListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EDCommonLogMessages.GetCfrSyncListFailed, query.OrganizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Sends the organisation and its users to CFR.Sync: Sync Users, and the Retry of one row.
        /// </summary>
        /// <remarks>
        /// Purpose: The Sync Users button and the Retry icon of a failed row.
        /// Request Flow: CfrSyncController.RunCfrSync() -> CfrSyncService.RunCfrSyncAsync() -> CfrSyncService.SyncOrganizationAsync().
        /// Validation Details: CfrSyncRunDTOValidator ran before the action; the request must carry a user; Enable CFR must be on (422); CFR.Sync must be configured (412).
        /// Business Logic: The organisation is sent first when it is not synced; then the chosen users, or the eligible users that are not synced yet (one batch of 50 per run). A user that already succeeded is skipped in a bulk run.
        /// Repository Interaction: Calls ICfrSyncRepository.GetCfrSyncStatusAsync().
        /// Response Details: Success with "Synced with CFR successfully." or "Already synced with CFR."; UnAuthorized; NotFound; PreconditionFailed; UnprocessableEntity with the run result; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The organisation and the optional users.</param>
        /// <returns>ResultArgs containing the run result.</returns>
        public async Task<ResultArgs> RunCfrSyncAsync(CfrSyncRunDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var overview = userContext.UserId > 0 ? await repository.GetCfrSyncStatusAsync(input.OrganizationId) : null;
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (overview is null)
                {
                    result.StatusCode = ErrorCodes.NotFound;
                    result.StatusMessage = ErrorMessages.NoRecordFound;
                }
                else if (!overview.IsEnabled)
                {
                    result.StatusCode = ErrorCodes.UnprocessableEntity;
                    result.StatusMessage = EDCommonMessages.CfrSyncNotEnabled;
                }
                else if (!cfrSyncClient.IsConfigured)
                {
                    result.StatusCode = ErrorCodes.PreconditionFailed;
                    result.StatusMessage = EDCommonMessages.CfrSyncNotConfigured;
                }
                else
                {
                    var run = await SyncOrganizationAsync(new CfrSyncPushDTO { OrganizationId = input.OrganizationId, UserIds = input.UserIds });
                    bool refused = run.Rows.Any(row => !row.Success) || run.Warnings.Count > 0;
                    result.ResultData = run;
                    result.StatusCode = refused ? ErrorCodes.UnprocessableEntity : ErrorCodes.Success;
                    result.StatusMessage = refused ? EDCommonMessages.CfrSyncIncomplete : (run.Rows.Count == 0 ? EDCommonMessages.CfrSyncAlreadySynced : EDCommonMessages.CfrSyncCompleted);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EDCommonLogMessages.RunCfrSyncFailed, input.OrganizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Sends a user that was just saved to CFR.Sync, only when the user's organisation is already migrated and the user is eligible.
        /// </summary>
        /// <remarks>
        /// Purpose: Keep CFR in step with the users Event and Donor save (the new organisation Admin, a new Event user, an edited one).
        /// Request Flow: Event UserService / Donor OrganizationService -> CfrSyncService.SyncSavedUserAsync() -> ICfrSyncRepository and ICfrPushService.PushUserAsync().
        /// Validation Details: Positive organisation and user ids; CFR.Sync must be configured. No staff right is checked: the caller has already saved the user.
        /// Business Logic: Does nothing when CFR is not configured, when the organisation has no successful Organization audit row, or when the user is not eligible. Otherwise the user is created in CFR, or updated when CFR has it, and one audit row is written. Never throws and never changes the caller's result: a failure is logged and the user can be retried from the CFR Sync tab.
        /// Repository Interaction: Calls ICfrSyncRepository.GetCfrSyncStatusAsync() and GetCfrSyncSourceAsync().
        /// Response Details: ResultArgs whose ResultData is true when CFR accepted the user and false when it refused it; no ResultData when nothing was sent.
        /// </remarks>
        /// <param name="organizationId">The user's organisation (dbo.Organizations.OrganizationId).</param>
        /// <param name="userId">The saved user (dbo.UserDetails.UserId).</param>
        /// <returns>ResultArgs describing whether the user was sent.</returns>
        public async Task<ResultArgs> SyncSavedUserAsync(int organizationId, int userId)
        {
            var result = new ResultArgs();
            try
            {
                if (organizationId <= 0 || userId <= 0)
                {
                    return result;
                }

                if (!cfrSyncClient.IsConfigured)
                {
                    AppLogger.LogWarning(logger, null, EDCommonLogMessages.SyncSavedCfrUserNotConfigured, userId, organizationId);
                    return result;
                }

                var overview = await repository.GetCfrSyncStatusAsync(organizationId);
                if (overview is null || !overview.HasBeenMigrated)
                {
                    AppLogger.LogInformation(logger, null, EDCommonLogMessages.SyncSavedCfrUserOrganizationNotMigrated, userId, organizationId);
                    return result;
                }

                var source = await repository.GetCfrSyncSourceAsync(new CfrSourceQueryDTO { OrganizationId = organizationId, UserId = userId, BatchSize = 1 });
                var user = source.Users.FirstOrDefault(candidate => candidate.UserId == userId);
                if (user is null)
                {
                    AppLogger.LogWarning(logger, null, EDCommonLogMessages.SyncSavedCfrUserNotEligible, userId, organizationId);
                    return result;
                }

                var pushed = await pushService.PushUserAsync(user, Guid.NewGuid());
                if (!pushed.Success)
                {
                    AppLogger.LogWarning(logger, null, EDCommonLogMessages.PushSavedCfrUserRejected, userId, organizationId, pushed.ErrorMessage);
                }

                result.ResultData = pushed.Success;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EDCommonLogMessages.SyncSavedCfrUserFailed, userId, organizationId);
            }

            return result;
        }

        /// <summary>
        /// Sends the organisation, and the users the input asks for, to CFR.Sync and writes one audit row per push.
        /// </summary>
        /// <remarks>
        /// Purpose: The one push shared by Enable CFR and Sync Users.
        /// Request Flow: CfrSyncService.UpdateCfrEnabledAsync() or RunCfrSyncAsync() -> CfrSyncService.SyncOrganizationAsync() -> ICfrPushService.
        /// Validation Details: CFR.Sync must be configured and the organisation must exist (the callers check both).
        /// Business Logic: The organisation first (sent to both CFR products; skipped when both already accepted it); the users only when the organisation is synced: the primary administrator when PrimaryOnly is set, the named users when UserIds is given, else the eligible users not synced yet (one batch). A refused row or a failed request is recorded and returned, never thrown.
        /// Repository Interaction: Calls ICfrSyncRepository.GetCfrSyncStatusAsync() and GetCfrSyncSourceAsync().
        /// Response Details: The run result.
        /// </remarks>
        /// <param name="input">The organisation, the optional users and whether only the primary administrator is sent.</param>
        /// <returns>The run result.</returns>
        public async Task<CfrSyncRunResult> SyncOrganizationAsync(CfrSyncPushDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var run = new CfrSyncRunResult { RunId = Guid.NewGuid() };
            var overview = await repository.GetCfrSyncStatusAsync(input.OrganizationId);
            if (overview is null)
            {
                run.Warnings.Add(ErrorMessages.NoRecordFound);
                return run;
            }

            bool organizationSynced = overview.HasBeenMigrated;
            if (organizationSynced)
            {
                run.SkippedAlreadySynced++;
            }
            else
            {
                var organizationSource = await repository.GetCfrSyncSourceAsync(new CfrSourceQueryDTO { OrganizationId = input.OrganizationId, PrimaryOnly = true, BatchSize = 1 });
                if (organizationSource.Organization is null)
                {
                    run.Warnings.Add(ErrorMessages.NoRecordFound);
                    return run;
                }

                var organizationRow = await pushService.PushOrganizationAsync(organizationSource.Organization, overview.AdminName, run.RunId);
                run.Rows.Add(organizationRow);
                organizationSynced = organizationRow.Success;
            }

            if (!organizationSynced)
            {
                return run;
            }

            if (input.UserIds is { Count: > 0 })
            {
                int notEligible = 0;
                foreach (int userId in input.UserIds.Distinct())
                {
                    var chosen = await repository.GetCfrSyncSourceAsync(new CfrSourceQueryDTO { OrganizationId = input.OrganizationId, UserId = userId, BatchSize = 1 });
                    if (chosen.Users.Count == 0)
                    {
                        notEligible++;
                    }
                    else
                    {
                        run.Rows.Add(await pushService.PushUserAsync(chosen.Users[0], run.RunId));
                    }
                }

                if (notEligible > 0)
                {
                    run.Warnings.Add(string.Format(CultureInfo.InvariantCulture, EDCommonMessages.CfrSyncUsersNotEligible, notEligible));
                }
            }
            else
            {
                bool primaryAdminSynced = CfrSyncConstants.Products.All(product => overview.Audit.Any(row => row.EntityType == CfrSyncConstants.UserEntity && row.ProductId == (int)product && row.Success));
                if (input.PrimaryOnly && primaryAdminSynced)
                {
                    run.SkippedAlreadySynced++;
                }
                else
                {
                    var source = await repository.GetCfrSyncSourceAsync(new CfrSourceQueryDTO { OrganizationId = input.OrganizationId, PrimaryOnly = input.PrimaryOnly, BatchSize = input.PrimaryOnly ? 1 : CfrSyncConstants.SyncBatchSize });
                    foreach (var user in source.Users)
                    {
                        run.Rows.Add(await pushService.PushUserAsync(user, run.RunId));
                    }
                }
            }

            if (!input.PrimaryOnly)
            {
                var after = await repository.GetCfrSyncStatusAsync(input.OrganizationId);
                run.RemainingToSync = after is null ? 0 : after.FailedCount + after.YetToSyncCount;
            }

            return run;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Turns Enable CFR on or off; turning it on sends the organisation and its primary administrator to CFR.Sync.
        /// </summary>
        /// <remarks>
        /// Purpose: The Enable CFR switch of the CFR Sync tab.
        /// Request Flow: CfrSyncController.UpdateCfrEnabled() -> CfrSyncService.UpdateCfrEnabledAsync() -> ICfrSyncRepository.UpdateCfrEnabledAsync() and CfrSyncService.SyncOrganizationAsync().
        /// Validation Details: CfrEnableDTOValidator ran before the action; the request must carry a user; turning it on needs a primary administrator (422) and a configured CFR.Sync (412); nothing is saved when either is missing.
        /// Business Logic: The save is kept when the push fails: the answer is 422 "Saved, but the CFR sync did not complete. Use retry." Turning it off is ignored once the organisation is migrated.
        /// Repository Interaction: Calls ICfrSyncRepository.GetCfrSyncStatusAsync() and UpdateCfrEnabledAsync().
        /// Response Details: Success with "Updated successfully." (off) or "Synced with CFR successfully." (on); UnAuthorized; NotFound; PreconditionFailed; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The organisation and the switch.</param>
        /// <returns>ResultArgs containing the run result.</returns>
        public async Task<ResultArgs> UpdateCfrEnabledAsync(CfrEnableDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var overview = userContext.UserId > 0 ? await repository.GetCfrSyncStatusAsync(input.OrganizationId) : null;
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (overview is null)
                {
                    result.StatusCode = ErrorCodes.NotFound;
                    result.StatusMessage = ErrorMessages.NoRecordFound;
                }
                else if (input.IsEnabled && !overview.HasPrimaryAdmin)
                {
                    result.StatusCode = ErrorCodes.UnprocessableEntity;
                    result.StatusMessage = EDCommonMessages.CfrSyncAdminRequired;
                }
                else if (input.IsEnabled && !cfrSyncClient.IsConfigured)
                {
                    result.StatusCode = ErrorCodes.PreconditionFailed;
                    result.StatusMessage = EDCommonMessages.CfrSyncNotConfigured;
                }
                else
                {
                    var saved = await repository.UpdateCfrEnabledAsync(input);
                    if (saved.Result == (int)CfrSyncSaveStatus.OrganizationNotFound)
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                    }
                    else if (!input.IsEnabled)
                    {
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.UpdatedSuccessfully;
                    }
                    else
                    {
                        // The flag is saved; a refused push is reported, not rolled back.
                        var run = await SyncOrganizationAsync(new CfrSyncPushDTO { OrganizationId = input.OrganizationId, PrimaryOnly = true });
                        bool refused = run.Rows.Any(row => !row.Success) || run.Warnings.Count > 0;
                        result.ResultData = run;
                        result.StatusCode = refused ? ErrorCodes.UnprocessableEntity : ErrorCodes.Success;
                        result.StatusMessage = refused ? EDCommonMessages.CfrSyncSavedIncomplete : (run.Rows.Count == 0 ? EDCommonMessages.CfrSyncAlreadySynced : EDCommonMessages.CfrSyncCompleted);
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EDCommonLogMessages.UpdateCfrEnabledFailed, input.OrganizationId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods
    }
}
