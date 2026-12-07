namespace CatholicConnect.EDCommon.Application.Constants
{
    /// <summary>
    /// Status codes of the EDCommon library returned in ResultArgs.StatusCode, in addition to the shared ErrorCodes.
    /// </summary>
    public static class EDCommonErrorCodes
    {
    }

    /// <summary>
    /// User-facing messages of the EDCommon library returned in ResultArgs.StatusMessage, in addition to the shared ErrorMessages.
    /// </summary>
    public static class EDCommonMessages
    {
        /// <summary>Validation: the CFR sync organisation is missing or not a positive id.</summary>
        public const string CfrSyncOrganizationInvalid = "Select a valid organization.";

        /// <summary>Validation: the status tab of the CFR sync list is not Success, Failed or Yet To Sync.</summary>
        public const string CfrSyncStatusInvalid = "Select a valid status.";

        /// <summary>Validation: the product of Enable CFR is not Event (1) or Donor (2).</summary>
        public const string CfrSyncProductInvalid = "Select a valid product.";

        /// <summary>Validation: a user of the Sync Users request is not a positive id, or there are too many.</summary>
        public const string CfrSyncUsersInvalid = "Select between 1 and 50 valid users.";

        /// <summary>CFR.Sync is not configured (base URL, client id or client secret missing).</summary>
        public const string CfrSyncNotConfigured = "CFR sync is not configured.";

        /// <summary>The organisation has no staff account with an e-mail address, so it cannot be pushed to CFR.</summary>
        public const string CfrSyncAdminRequired = "An admin account with an email address is required before CFR sync can be enabled.";

        /// <summary>Event CFR was switched on for an organisation without Event access.</summary>
        public const string CfrSyncEventAccessRequired = "Turn on Event access for this organization before enabling Event CFR.";

        /// <summary>Donor CFR was switched on for an organisation without DMS access.</summary>
        public const string CfrSyncDonorAccessRequired = "Turn on DMS access for this organization before enabling Donor CFR.";

        /// <summary>A sync run was asked for while Enable CFR is off.</summary>
        public const string CfrSyncNotEnabled = "Enable CFR before running the sync.";

        /// <summary>The sync ran without a refused row.</summary>
        public const string CfrSyncCompleted = "Synced with CFR successfully.";

        /// <summary>The enable switch was saved but a push was refused or could not be made.</summary>
        public const string CfrSyncSavedIncomplete = "Saved, but the CFR sync did not complete. Use retry.";

        /// <summary>A sync run was refused or could not be made.</summary>
        public const string CfrSyncIncomplete = "The CFR sync did not complete. Check the status and try again.";

        /// <summary>Nothing had to be pushed: every row is already synced.</summary>
        public const string CfrSyncAlreadySynced = "Already synced with CFR.";

        /// <summary>The users were asked for before the organisation itself was synced.</summary>
        public const string CfrSyncOrganizationNotSynced = "Sync the organization with CFR before syncing its users.";

        /// <summary>Warning of a run: some chosen users cannot be sent (not staff of the organisation, deleted or without an e-mail). Placeholder: how many.</summary>
        public static readonly System.Text.CompositeFormat CfrSyncUsersNotEligible = System.Text.CompositeFormat.Parse("{0} of the selected users cannot be sent to CFR.");

        /// <summary>Audit text: CFR.Sync refused a request. Placeholders: status code, start of the body.</summary>
        public static readonly System.Text.CompositeFormat CfrSyncHttpFailed = System.Text.CompositeFormat.Parse("CFR refused the request. Status {0}: {1}");

        /// <summary>Audit text: a user has no first or last name, which CFR.Sync requires, so nothing was sent.</summary>
        public const string CfrSyncUserNameRequired = "A first name and a last name are required to send a user to CFR. Update the user, then use retry.";

        /// <summary>Audit text: the request to CFR.Sync could not be made.</summary>
        public const string CfrSyncRequestFailed = "The request to CFR failed. Try again later.";

        /// <summary>Result text of a push that one CFR product refused: the product, then its own message. Placeholders: product name (Event or Donor), message.</summary>
        public static readonly System.Text.CompositeFormat CfrSyncProductFailed = System.Text.CompositeFormat.Parse("{0}: {1}");
    }

    /// <summary>
    /// Log templates written by the EDCommon library.
    /// </summary>
    public static class EDCommonLogMessages
    {
        /// <summary>Deciding which app a CFR launch opens failed with an exception; the person stays in the app they opened.</summary>
        public const string LaunchRoutingFailed = "Error while choosing the app of a CFR launch for user {UserId}.";

        /// <summary>Recording the app of a sign-in failed with an exception.</summary>
        public const string RecordLastAppFailed = "Error while recording the last app of user {UserId}.";

        /// <summary>Storing the hand-over of a person who has no access in the app they opened failed with an exception.</summary>
        public const string LaunchHandOverFailed = "Error while handing a CFR launch over to the other app.";

        /// <summary>Redeeming the hand-over token of a CFR launch failed with an exception.</summary>
        public const string RedeemTransferFailed = "Error while redeeming the hand-over token of a CFR launch.";

        /// <summary>Reading the CFR sync status failed with an exception.</summary>
        public const string GetCfrSyncStatusFailed = "Error while reading the CFR sync status of organisation {OrganizationId}.";

        /// <summary>Reading the CFR sync list failed with an exception.</summary>
        public const string GetCfrSyncListFailed = "Error while reading the CFR sync list of organisation {OrganizationId}.";

        /// <summary>Saving Enable CFR failed with an exception.</summary>
        public const string UpdateCfrEnabledFailed = "Error while saving Enable CFR of organisation {OrganizationId} by user {UserId}.";

        /// <summary>A CFR sync run failed with an exception.</summary>
        public const string RunCfrSyncFailed = "Error while running the CFR sync of organisation {OrganizationId}.";

        /// <summary>A push to CFR.Sync threw an exception.</summary>
        public const string PushCfrFailed = "Error while pushing {EntityType} {Identifier} of organisation {OrganizationId} to CFR.";

        /// <summary>The audit row of a push could not be written.</summary>
        public const string WriteCfrAuditFailed = "Error while writing the CFR audit row of organisation {OrganizationId}.";

        /// <summary>A saved user was not sent because CFR.Sync is not configured.</summary>
        public const string SyncSavedCfrUserNotConfigured = "User {UserId} of organisation {OrganizationId} was not sent to CFR: CFR.Sync is not configured.";

        /// <summary>A saved user was not sent because the organisation is not migrated to CFR.</summary>
        public const string SyncSavedCfrUserOrganizationNotMigrated = "User {UserId} of organisation {OrganizationId} was not sent to CFR: the organisation is not migrated.";

        /// <summary>A saved user was not sent because it is not eligible for CFR.</summary>
        public const string SyncSavedCfrUserNotEligible = "User {UserId} of organisation {OrganizationId} was not sent to CFR: the user is not eligible.";

        /// <summary>CFR.Sync refused a saved user. Placeholder 3: the reason.</summary>
        public const string PushSavedCfrUserRejected = "CFR refused user {UserId} of organisation {OrganizationId}: {Reason}.";

        /// <summary>Sending a saved user failed with an exception.</summary>
        public const string SyncSavedCfrUserFailed = "Error while sending the saved user {UserId} of organisation {OrganizationId} to CFR.";
    }
}
