namespace CatholicConnect.EDCommon.Infrastructure.Models.Output.CfrSync
{
    /// <summary>
    /// The CFR sync flags and counts of an organisation (dbo.usp_CfrSync_Manage ActionId 1, first result set).
    /// </summary>
    public class CfrSyncStatusResult
    {
        /// <summary>
        /// Gets or sets a value indicating whether Enable CFR is on.
        /// </summary>
        public bool IsEnabled { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the organisation was pushed to CFR.Sync successfully at least once.
        /// </summary>
        public bool HasBeenMigrated { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the Event product is enabled for the organisation (script Optionccom_ed/080).
        /// </summary>
        public bool IsEventEnabled { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the Donor product is enabled for the organisation (script Optionccom_ed/080).
        /// </summary>
        public bool IsDonorEnabled { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the organisation has Event access (dbo.Organizations.IsEMSAccess); Event CFR can be enabled only then (script Optionccom_ed/081).
        /// </summary>
        public bool HasEventAccess { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the organisation has DMS (Donor) access (dbo.Organizations.IsDMSAccess); Donor CFR can be enabled only then (script Optionccom_ed/081).
        /// </summary>
        public bool HasDonorAccess { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the Event product accepted the organisation row at least once.
        /// </summary>
        public bool EventMigrated { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the Donor product accepted the organisation row at least once.
        /// </summary>
        public bool DonorMigrated { get; set; }

        /// <summary>
        /// Lists the product ids enabled for the organisation, Event first (the EDApp values).
        /// </summary>
        /// <remarks>
        /// Purpose: One place that turns the two flags into the products a push is sent to.
        /// Request Flow: CfrSyncService -> CfrSyncStatusResult.GetEnabledProducts().
        /// Validation Details: None.
        /// Business Logic: Event when IsEventEnabled, then Donor when IsDonorEnabled.
        /// Service Interaction: None.
        /// Response Details: An empty list when neither product is enabled.
        /// </remarks>
        /// <returns>The enabled product ids.</returns>
        public List<int> GetEnabledProducts()
        {
            var products = new List<int>();
            if (IsEventEnabled)
            {
                products.Add(CfrSyncLimits.EventProductId);
            }

            if (IsDonorEnabled)
            {
                products.Add(CfrSyncLimits.DonorProductId);
            }

            return products;
        }

        /// <summary>
        /// Tells whether a product already accepted the organisation row.
        /// </summary>
        /// <remarks>
        /// Purpose: Decide which products still need the organisation row.
        /// Request Flow: CfrSyncService -> CfrSyncStatusResult.IsProductMigrated().
        /// Validation Details: None.
        /// Business Logic: EventMigrated for Event, DonorMigrated for Donor.
        /// Service Interaction: None.
        /// Response Details: True when that product accepted the organisation row.
        /// </remarks>
        /// <param name="productId">The product id (1 Event, 2 Donor).</param>
        /// <returns>True when the product accepted the organisation row.</returns>
        public bool IsProductMigrated(int productId)
        {
            return productId == CfrSyncLimits.EventProductId ? EventMigrated : DonorMigrated;
        }

        /// <summary>
        /// Gets or sets a value indicating whether the organisation has a primary administrator (an eligible staff account with an e-mail).
        /// </summary>
        public bool HasPrimaryAdmin { get; set; }

        /// <summary>
        /// Gets or sets the name of the primary administrator, or null.
        /// </summary>
        public string? AdminName { get; set; }

        /// <summary>
        /// Gets or sets the e-mail of the primary administrator, or null.
        /// </summary>
        public string? AdminEmail { get; set; }

        /// <summary>
        /// Gets or sets how many of the organisation row and its eligible users CFR accepted.
        /// </summary>
        public int SyncedCount { get; set; }

        /// <summary>
        /// Gets or sets how many of them CFR refused on the latest push.
        /// </summary>
        public int FailedCount { get; set; }

        /// <summary>
        /// Gets or sets how many of them were never sent.
        /// </summary>
        public int YetToSyncCount { get; set; }
    }

    /// <summary>
    /// The latest audit row of the organisation or of its primary administrator (dbo.usp_CfrSync_Manage ActionId 1, second result set).
    /// </summary>
    public class CfrSyncAuditResult
    {
        /// <summary>
        /// Gets or sets the kind of row: Organization or User.
        /// </summary>
        public string EntityType { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the identifier of the pushed row (the organisation id or the user id).
        /// </summary>
        public string Identifier { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the CFR product of the push: 1 Event, 2 Donor (the latest row of each product is returned).
        /// </summary>
        public int? ProductId { get; set; }

        /// <summary>
        /// Gets or sets the name shown for the row, or null.
        /// </summary>
        public string? DisplayName { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether CFR.Sync accepted the push.
        /// </summary>
        public bool Success { get; set; }

        /// <summary>
        /// Gets or sets the outcome CFR.Sync reported (Created or Updated), or null.
        /// </summary>
        public string? Outcome { get; set; }

        /// <summary>
        /// Gets or sets the reason of a failed push, or null.
        /// </summary>
        public string? ErrorMessage { get; set; }

        /// <summary>
        /// Gets or sets when the push was recorded (UTC).
        /// </summary>
        public DateTime ProcessedDate { get; set; }
    }

    /// <summary>
    /// The CFR sync overview of an organisation: the flags and counts, the overall status and the latest audit rows of the organisation and its primary administrator.
    /// </summary>
    public class CfrSyncOverviewResult: CfrSyncStatusResult
    {
        /// <summary>
        /// Gets or sets the overall status: Success, Failed or Not Synced (written by the service).
        /// </summary>
        public string Status { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the latest audit row of the organisation and of its primary administrator.
        /// </summary>
        public List<CfrSyncAuditResult> Audit { get; set; } = [];
    }

    /// <summary>
    /// One row of the CFR rows list: the organisation or one eligible user with the status of its latest push (dbo.usp_CfrSync_Manage ActionId 5).
    /// </summary>
    public class CfrSyncListRowResult
    {
        /// <summary>
        /// Gets or sets the kind of row: Organization or User.
        /// </summary>
        public string EntityType { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the identifier of the row (the organisation id or the user id).
        /// </summary>
        public string Identifier { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the name of the organisation or of the user, or null.
        /// </summary>
        public string? DisplayName { get; set; }

        /// <summary>
        /// Gets or sets the e-mail address of the row, or null.
        /// </summary>
        public string? Email { get; set; }

        /// <summary>
        /// Gets or sets the combined status over both CFR products: Failed when either product failed, Success when both succeeded, else Yet To Sync.
        /// </summary>
        public string Status { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the status in the Event product: Success, Failed or Yet To Sync.
        /// </summary>
        public string EventStatus { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the status in the Donor product: Success, Failed or Yet To Sync.
        /// </summary>
        public string DonorStatus { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the outcome CFR.Sync reported (Created or Updated), or null.
        /// </summary>
        public string? Outcome { get; set; }

        /// <summary>
        /// Gets or sets the reason of a failed push, or null.
        /// </summary>
        public string? ErrorMessage { get; set; }

        /// <summary>
        /// Gets or sets when the latest push was recorded (UTC), or null when the row was never sent.
        /// </summary>
        public DateTime? ProcessedDate { get; set; }
    }

    /// <summary>
    /// The organisation row that is pushed to CFR.Sync (dbo.usp_CfrSync_Manage ActionId 3, first result set).
    /// </summary>
    public class CfrOrganizationSourceResult
    {
        /// <summary>
        /// Gets or sets the organisation (dbo.Organizations.OrganizationId).
        /// </summary>
        public int OrganizationId { get; set; }

        /// <summary>
        /// Gets or sets the organisation name.
        /// </summary>
        public string? OrganizationName { get; set; }

        /// <summary>
        /// Gets or sets the state.
        /// </summary>
        public string? OrgState { get; set; }

        /// <summary>
        /// Gets or sets the country.
        /// </summary>
        public string? OrgCountry { get; set; }

        /// <summary>
        /// Gets or sets the address.
        /// </summary>
        public string? OrgAddress { get; set; }

        /// <summary>
        /// Gets or sets the city.
        /// </summary>
        public string? OrgCity { get; set; }

        /// <summary>
        /// Gets or sets the postal code.
        /// </summary>
        public string? OrgPostalCode { get; set; }

        /// <summary>
        /// Gets or sets the main phone.
        /// </summary>
        public string? OrgMainPhone { get; set; }

        /// <summary>
        /// Gets or sets the organisation e-mail.
        /// </summary>
        public string? OrganizationEmail { get; set; }

        /// <summary>
        /// Gets or sets the web address (the legacy table has none, so it is always null).
        /// </summary>
        public string? SiteUrl { get; set; }

        /// <summary>
        /// Gets or sets the product ids this push is sent to (EDApp values); set by CfrSyncService, not read from SQL. Null means both products.
        /// </summary>
        public List<int>? Products { get; set; }
    }

    /// <summary>
    /// One eligible user that is pushed to CFR.Sync (dbo.usp_CfrSync_Manage ActionId 3, second result set). Carries the decrypted sign-in password for the push only: it is never logged, audited or returned by an endpoint.
    /// </summary>
    public class CfrUserSourceResult
    {
        /// <summary>
        /// Gets or sets the user (dbo.UserDetails.UserId).
        /// </summary>
        public int UserId { get; set; }

        /// <summary>
        /// Gets or sets the organisation of the user.
        /// </summary>
        public int OrganizationId { get; set; }

        /// <summary>
        /// Gets or sets the first name.
        /// </summary>
        public string? FirstName { get; set; }

        /// <summary>
        /// Gets or sets the last name.
        /// </summary>
        public string? LastName { get; set; }

        /// <summary>
        /// Gets or sets the e-mail address the user signs in with.
        /// </summary>
        public string LoginEmail { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether the user is the primary administrator of the organisation.
        /// </summary>
        public bool IsPrimaryAdmin { get; set; }

        /// <summary>
        /// Gets or sets the user's current sign-in password (decrypted in SQL by dbo.fn_PasswordDecrypt), or null when the account has none. Sent to CFR.Sync only.
        /// </summary>
        public string? Password { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the latest push of this user to the Event product succeeded.
        /// </summary>
        public bool EventSynced { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the latest push of this user to the Donor product succeeded.
        /// </summary>
        public bool DonorSynced { get; set; }

        /// <summary>
        /// Gets or sets the product ids this push is sent to (EDApp values); set by CfrSyncService, not read from SQL. Null means both products.
        /// </summary>
        public List<int>? Products { get; set; }
    }

    /// <summary>
    /// What a push needs: the organisation row and the users to send.
    /// </summary>
    public class CfrSyncSourceResult
    {
        /// <summary>
        /// Gets or sets the organisation, or null when it does not exist.
        /// </summary>
        public CfrOrganizationSourceResult? Organization { get; set; }

        /// <summary>
        /// Gets or sets the users to send.
        /// </summary>
        public List<CfrUserSourceResult> Users { get; set; } = [];
    }

    /// <summary>
    /// The outcome row of the set-enabled and audit actions of dbo.usp_CfrSync_Manage.
    /// </summary>
    public class CfrSyncSaveResult
    {
        /// <summary>
        /// Gets or sets the result: 1 when done, or a CfrSyncSaveStatus.
        /// </summary>
        public int Result { get; set; }
    }

    /// <summary>
    /// The answer of CFR.Sync to one request.
    /// </summary>
    public class CfrSyncHttpResult
    {
        /// <summary>
        /// Gets or sets a value indicating whether the answer was a 2xx.
        /// </summary>
        public bool Success { get; set; }

        /// <summary>
        /// Gets or sets the HTTP status code.
        /// </summary>
        public int StatusCode { get; set; }

        /// <summary>
        /// Gets or sets the outcome CFR.Sync reported in resultData.outcome, or null.
        /// </summary>
        public string? Outcome { get; set; }

        /// <summary>
        /// Gets or sets the start of the body of a refused request (cut to a fixed length), or null on success.
        /// </summary>
        public string? ErrorBody { get; set; }
    }

    /// <summary>
    /// One pushed row of a sync run (the organisation or a user).
    /// </summary>
    public class CfrSyncRowResult
    {
        /// <summary>
        /// Gets or sets the kind of row: Organization or User.
        /// </summary>
        public string EntityType { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the identifier of the row (the organisation id or the user id).
        /// </summary>
        public string Identifier { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the name shown for the row, or null.
        /// </summary>
        public string? DisplayName { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether CFR.Sync accepted the push.
        /// </summary>
        public bool Success { get; set; }

        /// <summary>
        /// Gets or sets the outcome CFR.Sync reported, or null.
        /// </summary>
        public string? Outcome { get; set; }

        /// <summary>
        /// Gets or sets the reason of a failed push, or null.
        /// </summary>
        public string? ErrorMessage { get; set; }
    }

    /// <summary>
    /// The result of one sync run: the pushed rows, how many were skipped, how many users are still to sync and the warnings.
    /// </summary>
    public class CfrSyncRunResult
    {
        /// <summary>
        /// Gets or sets the identifier shared by the audit rows of the run.
        /// </summary>
        public Guid RunId { get; set; }

        /// <summary>
        /// Gets or sets the rows that were pushed in this run.
        /// </summary>
        public List<CfrSyncRowResult> Rows { get; set; } = [];

        /// <summary>
        /// Gets or sets the number of rows that were skipped because they were already synced.
        /// </summary>
        public int SkippedAlreadySynced { get; set; }

        /// <summary>
        /// Gets or sets the number of eligible users that are still not synced after the run (more than one batch, or a refused row).
        /// </summary>
        public int RemainingToSync { get; set; }

        /// <summary>
        /// Gets or sets the warnings of the run (Title Case sentences).
        /// </summary>
        public List<string> Warnings { get; set; } = [];
    }
}
