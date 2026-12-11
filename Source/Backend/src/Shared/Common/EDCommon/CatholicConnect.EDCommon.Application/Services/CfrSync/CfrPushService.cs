namespace CatholicConnect.EDCommon.Application.Services.CfrSync
{
    /// <summary>
    /// Implementation of ICfrPushService, shared by the Event and Donor services and the CFR Sync tab of ParishAcutis.
    /// Service Responsibility:
    /// - Sends the organisation or a user to BOTH CFR products (CfrSyncConstants.Products: Event, then Donor; owner 2026-12-03) through ICfrSyncClient, writes one audit row per
    ///   product through ICfrSyncRepository and logs failures; never throws; a user is sent with the current password, which is never logged or audited.
    /// </summary>
    public class CfrPushService(ICfrSyncRepository repository, ICfrSyncClient cfrSyncClient, ILogger<CfrPushService> logger): ICfrPushService
    {
        #region POST Methods

        /// <summary>
        /// Sends one organisation to the products named in CfrOrganizationSourceResult.Products (both when null) and writes one audit row per product.
        /// </summary>
        /// <remarks>
        /// Purpose: The organisation push of Enable CFR and Sync Users.
        /// Request Flow: CfrSyncService.SyncOrganizationAsync() -> CfrPushService.PushOrganizationAsync() -> ICfrSyncClient.SendAsync() once per product.
        /// Validation Details: CFR.Sync must be configured for both products (the caller checks it).
        /// Business Logic: POST UpsertOrganization through the Event client, then through the Donor client (the same body); the contact person is the primary administrator's name.
        /// A refused answer or an exception of one product becomes a failed audit row of that product; the other product is still sent. No password is involved.
        /// Service Interaction: Calls ICfrSyncClient.SendAsync() and ICfrSyncRepository.AddCfrAuditAsync() for each product.
        /// Response Details: One combined row: Success only when both products accepted it; Outcome of the first product that answered one; ErrorMessage lists each refusing
        /// product with its own message (EDCommonMessages.CfrSyncProductFailed, joined by CfrSyncConstants.ProductErrorSeparator).
        /// </remarks>
        /// <param name="organization">The organisation row to send.</param>
        /// <param name="contactPerson">The name of the primary administrator, or null.</param>
        /// <param name="runId">The run the audit rows belong to.</param>
        /// <returns>The combined row of the push.</returns>
        public async Task<CfrSyncRowResult> PushOrganizationAsync(CfrOrganizationSourceResult organization, string? contactPerson, Guid runId)
        {
            ArgumentNullException.ThrowIfNull(organization);
            string identifier = organization.OrganizationId.ToString(CultureInfo.InvariantCulture);
            var row = new CfrSyncRowResult { EntityType = CfrSyncConstants.OrganizationEntity, Identifier = identifier, DisplayName = organization.OrganizationName };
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
            var failures = new List<string>();
            foreach (var product in organization.Products?.Select(productId => (EDApp)productId) ?? CfrSyncConstants.Products)
            {
                var pushed = new CfrAuditDTO { OrganizationId = organization.OrganizationId, RunId = runId, EntityType = row.EntityType, Identifier = identifier, DisplayName = row.DisplayName, ProductId = (int)product };
                try
                {
                    var http = await cfrSyncClient.SendAsync(product, HttpMethod.Post, CfrSyncConstants.UpsertOrganizationPath, body);
                    pushed.Success = http.Success;
                    pushed.Outcome = http.Outcome;
                    pushed.ErrorMessage = http.Success ? null : string.Format(CultureInfo.InvariantCulture, EDCommonMessages.CfrSyncHttpFailed, http.StatusCode, http.ErrorBody);
                }
                catch (Exception ex)
                {
                    AppLogger.LogError(logger, ex, EDCommonLogMessages.PushCfrFailed, row.EntityType, identifier, organization.OrganizationId);
                    pushed.ErrorMessage = EDCommonMessages.CfrSyncRequestFailed;
                }

                try
                {
                    await repository.AddCfrAuditAsync(pushed);
                }
                catch (Exception ex)
                {
                    AppLogger.LogError(logger, ex, EDCommonLogMessages.WriteCfrAuditFailed, organization.OrganizationId);
                }

                row.Outcome ??= pushed.Outcome;
                if (!pushed.Success)
                {
                    failures.Add(string.Format(CultureInfo.InvariantCulture, EDCommonMessages.CfrSyncProductFailed, product, pushed.ErrorMessage));
                }
            }

            row.Success = failures.Count == 0;
            row.ErrorMessage = failures.Count == 0 ? null : string.Join(CfrSyncConstants.ProductErrorSeparator, failures);
            return row;
        }

        /// <summary>
        /// Sends one user to the products named in CfrUserSourceResult.Products (both when null; create, then update when CFR already has the user) and writes one audit row per product.
        /// </summary>
        /// <remarks>
        /// Purpose: The user push of Enable CFR, Sync Users, the Retry of a row and the automatic sync of a saved user.
        /// Request Flow: CfrSyncService -> CfrPushService.PushUserAsync() -> ICfrSyncClient.SendAsync() once or twice per product.
        /// Validation Details: The user must be a row of ICfrSyncRepository.GetCfrSyncSourceAsync() (eligible, with a login e-mail); CFR.Sync must be configured for both products.
        /// A user without a first or last name is not sent (CFR refuses it): a failed audit row with EDCommonMessages.CfrSyncUserNameRequired is written for each product.
        /// Business Logic: For the Event product, then the Donor product: POST CreateUser; a 409 answer means that product has the user, so PUT UpdateUser is sent instead. The
        /// CFR role is CfrSyncConstants.AdministratorRoleId. The user's current password is sent in the body (never logged or audited). A refusal or an exception of one
        /// product becomes a failed audit row of that product; the other product is still sent.
        /// Service Interaction: Calls ICfrSyncClient.SendAsync() and ICfrSyncRepository.AddCfrAuditAsync() for each product.
        /// Response Details: One combined row: Success only when both products accepted the user; Outcome of the first product that answered one; ErrorMessage lists each
        /// refusing product with its own message.
        /// </remarks>
        /// <param name="user">The eligible user.</param>
        /// <param name="runId">The run the audit rows belong to.</param>
        /// <returns>The combined row of the push.</returns>
        public async Task<CfrSyncRowResult> PushUserAsync(CfrUserSourceResult user, Guid runId)
        {
            ArgumentNullException.ThrowIfNull(user);
            string identifier = user.UserId.ToString(CultureInfo.InvariantCulture);
            var row = new CfrSyncRowResult { EntityType = CfrSyncConstants.UserEntity, Identifier = identifier, DisplayName = $"{user.FirstName} {user.LastName}".Trim() };
            bool nameMissing = string.IsNullOrWhiteSpace(user.FirstName) || string.IsNullOrWhiteSpace(user.LastName);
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
            var failures = new List<string>();
            foreach (var product in user.Products?.Select(productId => (EDApp)productId) ?? CfrSyncConstants.Products)
            {
                var pushed = new CfrAuditDTO { OrganizationId = user.OrganizationId, RunId = runId, EntityType = row.EntityType, Identifier = identifier, DisplayName = row.DisplayName, ProductId = (int)product };
                try
                {
                    if (nameMissing)
                    {
                        // CFR refuses a user without a first or last name (400), so the push is not attempted: the row says what to fix and can be retried after the user is updated.
                        pushed.ErrorMessage = EDCommonMessages.CfrSyncUserNameRequired;
                    }
                    else
                    {
                        var http = await cfrSyncClient.SendAsync(product, HttpMethod.Post, CfrSyncConstants.CreateUserPath, body);
                        if (http.StatusCode == (int)HttpStatusCode.Conflict)
                        {
                            http = await cfrSyncClient.SendAsync(product, HttpMethod.Put, CfrSyncConstants.UpdateUserPath + Uri.EscapeDataString(identifier), body);
                        }

                        pushed.Success = http.Success;
                        pushed.Outcome = http.Outcome;
                        pushed.ErrorMessage = http.Success ? null : string.Format(CultureInfo.InvariantCulture, EDCommonMessages.CfrSyncHttpFailed, http.StatusCode, http.ErrorBody);
                    }
                }
                catch (Exception ex)
                {
                    AppLogger.LogError(logger, ex, EDCommonLogMessages.PushCfrFailed, row.EntityType, identifier, user.OrganizationId);
                    pushed.ErrorMessage = EDCommonMessages.CfrSyncRequestFailed;
                }

                try
                {
                    await repository.AddCfrAuditAsync(pushed);
                }
                catch (Exception ex)
                {
                    AppLogger.LogError(logger, ex, EDCommonLogMessages.WriteCfrAuditFailed, user.OrganizationId);
                }

                row.Outcome ??= pushed.Outcome;
                if (!pushed.Success)
                {
                    failures.Add(string.Format(CultureInfo.InvariantCulture, EDCommonMessages.CfrSyncProductFailed, product, pushed.ErrorMessage));
                }
            }

            row.Success = failures.Count == 0;
            row.ErrorMessage = nameMissing ? EDCommonMessages.CfrSyncUserNameRequired : (failures.Count == 0 ? null : string.Join(CfrSyncConstants.ProductErrorSeparator, failures));
            return row;
        }

        #endregion POST Methods
    }
}
