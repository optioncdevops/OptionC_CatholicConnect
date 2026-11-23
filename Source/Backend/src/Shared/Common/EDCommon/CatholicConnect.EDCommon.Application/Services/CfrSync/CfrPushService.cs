namespace CatholicConnect.EDCommon.Application.Services.CfrSync
{
    /// <summary>
    /// Implementation of ICfrPushService, shared by the Event and Donor services.
    /// Service Responsibility:
    /// - Sends the organisation or a user to CFR.Sync through ICfrSyncClient, writes one audit row per push through ICfrSyncRepository and logs failures; never throws; a user is sent with the current password, which is never logged or audited.
    /// </summary>
    public class CfrPushService(ICfrSyncRepository repository, ICfrSyncClient cfrSyncClient, ILogger<CfrPushService> logger): ICfrPushService
    {
        #region POST Methods

        /// <summary>
        /// Sends one organisation to CFR.Sync and writes its audit row.
        /// </summary>
        /// <remarks>
        /// Purpose: The organisation push of Enable CFR and Sync Users.
        /// Request Flow: CfrSyncService.SyncOrganizationAsync() -> CfrPushService.PushOrganizationAsync() -> ICfrSyncClient.SendAsync().
        /// Validation Details: CFR.Sync must be configured (the caller checks it).
        /// Business Logic: POST UpsertOrganization; the contact person is the primary administrator's name. A refused answer or an exception becomes a failed row with its reason. No password is involved.
        /// Service Interaction: Calls ICfrSyncClient.SendAsync() and ICfrSyncRepository.AddCfrAuditAsync().
        /// Response Details: The row: Success, Outcome or ErrorMessage.
        /// </remarks>
        /// <param name="organization">The organisation row to send.</param>
        /// <param name="contactPerson">The name of the primary administrator, or null.</param>
        /// <param name="runId">The run the audit row belongs to.</param>
        /// <returns>The row of the push.</returns>
        public async Task<CfrSyncRowResult> PushOrganizationAsync(CfrOrganizationSourceResult organization, string? contactPerson, Guid runId)
        {
            ArgumentNullException.ThrowIfNull(organization);
            string identifier = organization.OrganizationId.ToString(CultureInfo.InvariantCulture);
            var row = new CfrSyncRowResult { EntityType = CfrSyncConstants.OrganizationEntity, Identifier = identifier, DisplayName = organization.OrganizationName };
            try
            {
                var body = new CfrOrganizationUpsertDTO
                {
                    ProductOrgId = organization.OrganizationId,
                    OrgName = organization.OrganizationName,
                    OrgState = organization.OrgState,
                    OrgCountry = organization.OrgCountry,
                    ContactEmail = organization.OrganizationEmail,
                    Website = organization.SiteUrl,
                    ContactPhone = organization.OrgMainPhone,
                    Address = organization.OrgAddress,
                    City = organization.OrgCity,
                    State = organization.OrgState,
                    Zip = organization.OrgPostalCode,
                    ContactPerson = contactPerson
                };
                var http = await cfrSyncClient.SendAsync(HttpMethod.Post, CfrSyncConstants.UpsertOrganizationPath, body);
                row.Success = http.Success;
                row.Outcome = http.Outcome;
                row.ErrorMessage = http.Success ? null : string.Format(CultureInfo.InvariantCulture, EDCommonMessages.CfrSyncHttpFailed, http.StatusCode, http.ErrorBody);
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EDCommonLogMessages.PushCfrFailed, row.EntityType, identifier, organization.OrganizationId);
                row.ErrorMessage = EDCommonMessages.CfrSyncRequestFailed;
            }

            try
            {
                await repository.AddCfrAuditAsync(new CfrAuditDTO { OrganizationId = organization.OrganizationId, RunId = runId, EntityType = row.EntityType, Identifier = identifier, DisplayName = row.DisplayName, Success = row.Success, Outcome = row.Outcome, ErrorMessage = row.ErrorMessage });
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EDCommonLogMessages.WriteCfrAuditFailed, organization.OrganizationId);
            }

            return row;
        }

        /// <summary>
        /// Sends one user to CFR.Sync (create, then update when CFR already has the user) and writes its audit row.
        /// </summary>
        /// <remarks>
        /// Purpose: The user push of Enable CFR, Sync Users, the Retry of a row and the automatic sync of a saved user.
        /// Request Flow: CfrSyncService -> CfrPushService.PushUserAsync() -> ICfrSyncClient.SendAsync().
        /// Validation Details: The user must be a row of ICfrSyncRepository.GetCfrSyncSourceAsync() (eligible, with a login e-mail); CFR.Sync must be configured.
        /// Business Logic: POST CreateUser; a 409 answer means CFR has the user, so PUT UpdateUser is sent instead. The CFR role is CfrSyncConstants.AdministratorRoleId. The user's current password is sent in the body (never logged or audited). A refusal or an exception becomes a failed row.
        /// Service Interaction: Calls ICfrSyncClient.SendAsync() and ICfrSyncRepository.AddCfrAuditAsync().
        /// Response Details: The row: Success, Outcome or ErrorMessage.
        /// </remarks>
        /// <param name="user">The eligible user.</param>
        /// <param name="runId">The run the audit row belongs to.</param>
        /// <returns>The row of the push.</returns>
        public async Task<CfrSyncRowResult> PushUserAsync(CfrUserSourceResult user, Guid runId)
        {
            ArgumentNullException.ThrowIfNull(user);
            string identifier = user.UserId.ToString(CultureInfo.InvariantCulture);
            var row = new CfrSyncRowResult { EntityType = CfrSyncConstants.UserEntity, Identifier = identifier, DisplayName = $"{user.FirstName} {user.LastName}".Trim() };
            try
            {
                if (string.IsNullOrWhiteSpace(user.FirstName) || string.IsNullOrWhiteSpace(user.LastName))
                {
                    // CFR refuses a user without a first or last name (400), so the push is not attempted: the row says what to fix and can be retried after the user is updated.
                    row.ErrorMessage = EDCommonMessages.CfrSyncUserNameRequired;
                    await repository.AddCfrAuditAsync(new CfrAuditDTO { OrganizationId = user.OrganizationId, RunId = runId, EntityType = row.EntityType, Identifier = identifier, DisplayName = row.DisplayName, Success = false, Outcome = null, ErrorMessage = row.ErrorMessage });
                    return row;
                }

                var body = new CfrUserSyncDTO
                {
                    ExternalUserId = identifier,
                    ProductOrgId = user.OrganizationId,
                    Email = user.LoginEmail,
                    FirstName = user.FirstName,
                    LastName = user.LastName,
                    RoleId = CfrSyncConstants.AdministratorRoleId,
                    Password = user.Password
                };
                var http = await cfrSyncClient.SendAsync(HttpMethod.Post, CfrSyncConstants.CreateUserPath, body);
                if (http.StatusCode == (int)HttpStatusCode.Conflict)
                {
                    http = await cfrSyncClient.SendAsync(HttpMethod.Put, CfrSyncConstants.UpdateUserPath + Uri.EscapeDataString(identifier), body);
                }

                row.Success = http.Success;
                row.Outcome = http.Outcome;
                row.ErrorMessage = http.Success ? null : string.Format(CultureInfo.InvariantCulture, EDCommonMessages.CfrSyncHttpFailed, http.StatusCode, http.ErrorBody);
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EDCommonLogMessages.PushCfrFailed, row.EntityType, identifier, user.OrganizationId);
                row.ErrorMessage = EDCommonMessages.CfrSyncRequestFailed;
            }

            try
            {
                await repository.AddCfrAuditAsync(new CfrAuditDTO { OrganizationId = user.OrganizationId, RunId = runId, EntityType = row.EntityType, Identifier = identifier, DisplayName = row.DisplayName, Success = row.Success, Outcome = row.Outcome, ErrorMessage = row.ErrorMessage });
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EDCommonLogMessages.WriteCfrAuditFailed, user.OrganizationId);
            }

            return row;
        }

        #endregion POST Methods
    }
}
