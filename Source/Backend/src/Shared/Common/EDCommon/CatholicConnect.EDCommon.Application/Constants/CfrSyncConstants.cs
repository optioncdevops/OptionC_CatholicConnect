namespace CatholicConnect.EDCommon.Application.Constants
{
    /// <summary>
    /// The outcome codes of the set-enabled action of dbo.usp_CfrSync_Manage (1 is done).
    /// </summary>
    public enum CfrSyncSaveStatus
    {
        /// <summary>The organisation does not exist.</summary>
        OrganizationNotFound = -1
    }

    /// <summary>
    /// Entity names, statuses, CFR.Sync paths and limits of the CFR sync shared by the Event and Donor services.
    /// </summary>
    public static class CfrSyncConstants
    {
        /// <summary>The audit row of an organisation.</summary>
        public const string OrganizationEntity = "Organization";

        /// <summary>The audit row of a user.</summary>
        public const string UserEntity = "User";

        /// <summary>Overall status: the organisation and its primary administrator were accepted.</summary>
        public const string SuccessStatus = "Success";

        /// <summary>Overall status: the latest push of a row was refused.</summary>
        public const string FailedStatus = "Failed";

        /// <summary>Overall status: nothing was pushed yet.</summary>
        public const string NotSyncedStatus = "Not Synced";

        /// <summary>The name of the HttpClient of the CFR.Sync calls.</summary>
        public const string HttpClientName = "CfrSync";

        /// <summary>CFR.Sync sign-in path.</summary>
        public const string LoginPath = "/api/v1/Auth/Login";

        /// <summary>CFR path that exchanges the one-time code of an app hub launch.</summary>
        public const string ExchangeTokenPath = "/api/v1/CFRLaunch/ExchangeToken";

        /// <summary>The launch page of the Event and Donor apps (CFR sends a person here with a code; the other app is sent here with a transfer).</summary>
        public const string LaunchPagePath = "/sso/authorization";

        /// <summary>The query parameter of the launch page that carries the hand-over token to the other app.</summary>
        public const string TransferQueryName = "transfer";

        /// <summary>CFR.Sync path that creates or updates an organisation.</summary>
        public const string UpsertOrganizationPath = "/api/v1/Organizations/UpsertOrganization";

        /// <summary>CFR.Sync path that creates a user.</summary>
        public const string CreateUserPath = "/api/v1/Users/CreateUser";

        /// <summary>CFR.Sync path that updates a user (the external user id is appended).</summary>
        public const string UpdateUserPath = "/api/v1/Users/UpdateUser?externalUserId=";

        /// <summary>
        /// The CFR role every eligible account is sent with. The accounts sent are the staff of the organisation, a Donor Admin (DMSRoleId 2) or an Event Manager (EMSRoleId 2); both
        /// administer their organisation, so they get the role the other products send for an administrator.
        /// </summary>
        public const int AdministratorRoleId = 9;

        /// <summary>How many users one Sync Users run sends (the rest follow in the next run).</summary>
        public const int SyncBatchSize = CfrSyncLimits.MaxUserIdsPerRun;

        /// <summary>How many characters of the body of a refused request are kept in the audit row.</summary>
        public const int ErrorBodyMaxLength = 300;

        /// <summary>The seconds the CFR.Sync calls may take.</summary>
        public const int TimeoutSeconds = 60;

        /// <summary>
        /// The CFR products every organisation and user push goes to, in this order (owner 2026-12-03: Event and Donor are two products in CFR that share one database and one
        /// sync). The value of each is the ProductId of its dbo.CfrSyncAudit rows.
        /// </summary>
        public static readonly IReadOnlyList<EDApp> Products = [EDApp.Event, EDApp.Donor];

        /// <summary>Separates the products' messages in the ErrorMessage of a combined push row (the same text dbo.fn_CfrSyncRow uses).</summary>
        public const string ProductErrorSeparator = " | ";
    }
}
