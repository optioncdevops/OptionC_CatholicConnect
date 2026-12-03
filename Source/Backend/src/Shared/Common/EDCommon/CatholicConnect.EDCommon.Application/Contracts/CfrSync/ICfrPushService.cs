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
        /// Sends one organisation to both CFR products (Event, then Donor) and writes one audit row per product.
        /// </summary>
        /// <remarks>
        /// Purpose: The organisation push of Enable CFR and Sync Users.
        /// Request Flow: ICfrSyncService.SyncOrganizationAsync() -> ICfrPushService.PushOrganizationAsync() -> ICfrSyncClient.SendAsync().
        /// Validation Details: CFR.Sync must be configured (the caller checks it).
        /// Business Logic: POST UpsertOrganization through each product's client; the contact person is the primary administrator's name. A refusal or an exception of one product becomes a failed audit row of that product. No password is involved.
        /// Service Interaction: Calls ICfrSyncClient.SendAsync() and ICfrSyncRepository.AddCfrAuditAsync().
        /// Response Details: One combined row: Success only when both products accepted it; ErrorMessage names each refusing product.
        /// </remarks>
        /// <param name="organization">The organisation row to send.</param>
        /// <param name="contactPerson">The name of the primary administrator, or null.</param>
        /// <param name="runId">The run the audit row belongs to.</param>
        /// <returns>The row of the push.</returns>
        Task<CfrSyncRowResult> PushOrganizationAsync(CfrOrganizationSourceResult organization, string? contactPerson, Guid runId);

        /// <summary>
        /// Sends one user to both CFR products (create, then update when the product already has the user) and writes one audit row per product.
        /// </summary>
        /// <remarks>
        /// Purpose: The user push of Enable CFR, Sync Users, the Retry of a row and the automatic sync of a saved user.
        /// Request Flow: ICfrSyncService -> ICfrPushService.PushUserAsync() -> ICfrSyncClient.SendAsync().
        /// Validation Details: The user must be a row of ICfrSyncRepository.GetCfrSyncSourceAsync() (eligible, with a login e-mail); CFR.Sync must be configured.
        /// Business Logic: POST CreateUser; a 409 answer means CFR has the user, so PUT UpdateUser is sent instead. The CFR role is CfrSyncConstants.AdministratorRoleId. The user's current password is sent in the body (never logged or audited). A refusal or an exception of one product becomes a failed audit row of that product.
        /// Service Interaction: Calls ICfrSyncClient.SendAsync() and ICfrSyncRepository.AddCfrAuditAsync() for each product.
        /// Response Details: One combined row: Success only when both products accepted the user; ErrorMessage names each refusing product.
        /// </remarks>
        /// <param name="user">The eligible user.</param>
        /// <param name="runId">The run the audit row belongs to.</param>
        /// <returns>The row of the push.</returns>
        Task<CfrSyncRowResult> PushUserAsync(CfrUserSourceResult user, Guid runId);

        #endregion POST Methods
    }
}
