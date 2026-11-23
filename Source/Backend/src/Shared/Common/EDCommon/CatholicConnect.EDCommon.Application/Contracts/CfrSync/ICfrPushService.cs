namespace CatholicConnect.EDCommon.Application.Contracts.CfrSync
{
    /// <summary>
    /// The one place that sends an organisation or a user to CFR.Sync and records the outcome, shared by the CFR sync service of the Event and Donor services.
    /// Service Responsibility:
    /// - Builds the CFR.Sync request, sends it through ICfrSyncClient, writes one audit row per push and never throws: a refusal or a failure is returned as a failed row.
    /// </summary>
    public interface ICfrPushService
    {
        #region POST Methods

        /// <summary>
        /// Sends one organisation to CFR.Sync and writes its audit row.
        /// </summary>
        /// <remarks>
        /// Purpose: The organisation push of Enable CFR and Sync Users.
        /// Request Flow: ICfrSyncService.SyncOrganizationAsync() -> ICfrPushService.PushOrganizationAsync() -> ICfrSyncClient.SendAsync().
        /// Validation Details: CFR.Sync must be configured (the caller checks it).
        /// Business Logic: POST UpsertOrganization; the contact person is the primary administrator's name. A refused answer or an exception becomes a failed row with its reason. No password is involved.
        /// Service Interaction: Calls ICfrSyncClient.SendAsync() and ICfrSyncRepository.AddCfrAuditAsync().
        /// Response Details: The row: Success, Outcome or ErrorMessage.
        /// </remarks>
        /// <param name="organization">The organisation row to send.</param>
        /// <param name="contactPerson">The name of the primary administrator, or null.</param>
        /// <param name="runId">The run the audit row belongs to.</param>
        /// <returns>The row of the push.</returns>
        Task<CfrSyncRowResult> PushOrganizationAsync(CfrOrganizationSourceResult organization, string? contactPerson, Guid runId);

        /// <summary>
        /// Sends one user to CFR.Sync (create, then update when CFR already has the user) and writes its audit row.
        /// </summary>
        /// <remarks>
        /// Purpose: The user push of Enable CFR, Sync Users, the Retry of a row and the automatic sync of a saved user.
        /// Request Flow: ICfrSyncService -> ICfrPushService.PushUserAsync() -> ICfrSyncClient.SendAsync().
        /// Validation Details: The user must be a row of ICfrSyncRepository.GetCfrSyncSourceAsync() (eligible, with a login e-mail); CFR.Sync must be configured.
        /// Business Logic: POST CreateUser; a 409 answer means CFR has the user, so PUT UpdateUser is sent instead. The CFR role is CfrSyncConstants.AdministratorRoleId. The user's current password is sent in the body (never logged or audited). A refusal or an exception becomes a failed row.
        /// Service Interaction: Calls ICfrSyncClient.SendAsync() and ICfrSyncRepository.AddCfrAuditAsync().
        /// Response Details: The row: Success, Outcome or ErrorMessage.
        /// </remarks>
        /// <param name="user">The eligible user.</param>
        /// <param name="runId">The run the audit row belongs to.</param>
        /// <returns>The row of the push.</returns>
        Task<CfrSyncRowResult> PushUserAsync(CfrUserSourceResult user, Guid runId);

        #endregion POST Methods
    }
}
