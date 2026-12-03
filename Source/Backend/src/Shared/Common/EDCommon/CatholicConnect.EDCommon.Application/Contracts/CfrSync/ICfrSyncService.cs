namespace CatholicConnect.EDCommon.Application.Contracts.CfrSync
{
    /// <summary>
    /// Business-logic contract of the CFR sync shared by the Event and Donor services: the CFR Sync tab of the Donor organisation page (status, list, Enable CFR, Sync Users)
    /// and the automatic sync of a user that Event or Donor has just saved.
    /// Service Responsibility:
    /// - Returns ResultArgs with explicit status codes and catalog messages; the organisation is the one named by the request (the SuperAdmin edits any organisation).
    /// </summary>
    public interface ICfrSyncService
    {
        #region GET Methods

        /// <summary>
        /// Returns the CFR sync status of an organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the top of the CFR Sync tab.
        /// Request Flow: CfrSyncController.GetCfrSyncStatus() -> ICfrSyncService.GetCfrSyncStatusAsync() -> ICfrSyncRepository.GetCfrSyncStatusAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: The overall status is Failed when the latest push of a row was refused, Success when the organisation and its primary administrator were accepted, else Not Synced.
        /// Repository Interaction: Calls ICfrSyncRepository.GetCfrSyncStatusAsync().
        /// Response Details: Success with "Data retrieved successfully." and the overview; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The organisation.</param>
        /// <returns>ResultArgs containing the overview.</returns>
        Task<ResultArgs> GetCfrSyncStatusAsync(CfrOrganizationDTO query);

        /// <summary>
        /// Returns one page of the organisation and its eligible users with the status of each.
        /// </summary>
        /// <remarks>
        /// Purpose: The table of the CFR Sync tab (who is migrated).
        /// Request Flow: CfrSyncController.GetCfrSyncList() -> ICfrSyncService.GetCfrSyncListAsync() -> ICfrSyncRepository.GetCfrSyncListAsync().
        /// Validation Details: CfrSyncListQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Paging, search and sort happen in SQL.
        /// Repository Interaction: Calls ICfrSyncRepository.GetCfrSyncListAsync().
        /// Response Details: Success with "Data retrieved successfully." and a PagedResult; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The organisation, paging, search and sort.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetCfrSyncListAsync(CfrSyncListQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Sends the organisation and its users to CFR.Sync: Sync Users, and the Retry of one row.
        /// </summary>
        /// <remarks>
        /// Purpose: The Sync Users button and the Retry icon of a failed row.
        /// Request Flow: CfrSyncController.RunCfrSync() -> ICfrSyncService.RunCfrSyncAsync() -> ICfrSyncService.SyncOrganizationAsync().
        /// Validation Details: CfrSyncRunDTOValidator ran before the action; the request must carry a user; Enable CFR must be on (422); CFR.Sync must be configured (412).
        /// Business Logic: The organisation is sent first when it is not synced; then the chosen users, or the eligible users that are not synced yet (one batch of 50 per run). A user that already succeeded is skipped in a bulk run.
        /// Repository Interaction: Calls ICfrSyncRepository.GetCfrSyncStatusAsync().
        /// Response Details: Success with "Synced with CFR successfully." or "Already synced with CFR."; UnAuthorized; NotFound; PreconditionFailed; UnprocessableEntity with the run result; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The organisation and the optional users.</param>
        /// <returns>ResultArgs containing the run result.</returns>
        Task<ResultArgs> RunCfrSyncAsync(CfrSyncRunDTO input);

        /// <summary>
        /// Sends a user that was just saved to CFR.Sync, only when the user's organisation is already migrated and the user is eligible.
        /// </summary>
        /// <remarks>
        /// Purpose: Keep CFR in step with the users Event and Donor save (the new organisation Admin, a new Event user, an edited one).
        /// Request Flow: Event UserService / Donor OrganizationService -> ICfrSyncService.SyncSavedUserAsync() -> ICfrSyncRepository and ICfrPushService.PushUserAsync().
        /// Validation Details: Positive organisation and user ids; CFR.Sync must be configured. No staff right is checked: the caller has already saved the user.
        /// Business Logic: Does nothing when CFR is not configured, when the organisation has no successful Organization audit row, or when the user is not eligible. Otherwise the user is created in CFR, or updated when CFR has it, and one audit row is written. Never throws and never changes the caller's result: a failure is logged and the user can be retried from the CFR Sync tab.
        /// Repository Interaction: Calls ICfrSyncRepository.GetCfrSyncStatusAsync() and GetCfrSyncSourceAsync().
        /// Response Details: ResultArgs whose ResultData is true when CFR accepted the user and false when it refused it; no ResultData when nothing was sent.
        /// </remarks>
        /// <param name="organizationId">The user's organisation (dbo.Organizations.OrganizationId).</param>
        /// <param name="userId">The saved user (dbo.UserDetails.UserId).</param>
        /// <returns>ResultArgs describing whether the user was sent.</returns>
        Task<ResultArgs> SyncSavedUserAsync(int organizationId, int userId);

        /// <summary>
        /// Sends the organisation, and the users the input asks for, to CFR.Sync and writes one audit row per push.
        /// </summary>
        /// <remarks>
        /// Purpose: The one push shared by Enable CFR and Sync Users.
        /// Request Flow: ICfrSyncService.UpdateCfrEnabledAsync() or RunCfrSyncAsync() -> ICfrSyncService.SyncOrganizationAsync() -> ICfrPushService.
        /// Validation Details: CFR.Sync must be configured and the organisation must exist (the callers check both).
        /// Business Logic: The organisation first (skipped when it already succeeded); the users only when the organisation is synced: the primary administrator when PrimaryOnly is set, the named users when UserIds is given, else the eligible users not synced yet (one batch). A refused row or a failed request is recorded and returned, never thrown.
        /// Repository Interaction: Calls ICfrSyncRepository.GetCfrSyncStatusAsync() and GetCfrSyncSourceAsync().
        /// Response Details: The run result.
        /// </remarks>
        /// <param name="input">The organisation, the optional users and whether only the primary administrator is sent.</param>
        /// <returns>The run result.</returns>
        Task<CfrSyncRunResult> SyncOrganizationAsync(CfrSyncPushDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Turns Enable CFR on or off; turning it on sends the organisation and its primary administrator to CFR.Sync.
        /// </summary>
        /// <remarks>
        /// Purpose: The Enable CFR switch of the CFR Sync tab.
        /// Request Flow: CfrSyncController.UpdateCfrEnabled() -> ICfrSyncService.UpdateCfrEnabledAsync() -> ICfrSyncRepository.UpdateCfrEnabledAsync() and ICfrSyncService.SyncOrganizationAsync().
        /// Validation Details: CfrEnableDTOValidator ran before the action; the request must carry a user; turning it on needs a primary administrator (422) and a configured CFR.Sync (412); nothing is saved when either is missing.
        /// Business Logic: The save is kept when the push fails: the answer is 422 "Saved, but the CFR sync did not complete. Use retry." Turning it off is ignored once the organisation is migrated.
        /// Repository Interaction: Calls ICfrSyncRepository.GetCfrSyncStatusAsync() and UpdateCfrEnabledAsync().
        /// Response Details: Success with "Updated successfully." (off) or "Synced with CFR successfully." (on); UnAuthorized; NotFound; PreconditionFailed; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The organisation and the switch.</param>
        /// <returns>ResultArgs containing the run result.</returns>
        Task<ResultArgs> UpdateCfrEnabledAsync(CfrEnableDTO input);

        #endregion PUT Methods
    }
}
