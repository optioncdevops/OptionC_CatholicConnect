namespace CatholicConnect.EDCommon.Infrastructure
{
    /// <summary>
    /// Stored procedure names of the EDCommon library (SQL Server), shared by the Event and Donor services. A repository runs them through IDapperHandler with
    /// CommandType.StoredProcedure and the parameters named in Params.cs. Only procedure names live here.
    /// Rules:
    /// - The value is the schema-qualified procedure name; never the sp_ prefix. The schema of the objects of this library is an open item
    ///   (Platform database note); settle it before the first procedure is added.
    /// - The read/write procedure of a feature is {Schema}.usp_{Feature}_Manage and takes @ActionId first (a DefaultNumber member); a procedure
    ///   for a distinct job is {Schema}.usp_{Feature}_{Purpose}.
    /// - One constant per procedure, named {Feature}Manage or {Feature}{Purpose}, with the feature's XML doc that lists the ActionId values it handles.
    /// - The procedure itself is a numbered script in Source/Database/2.Script.
    /// </summary>
    public static class StoredProcedure
    {
        /// <summary>
        /// CFR sync operations selected by @ActionId: 1 status, 2 set enabled, 3 source data of a push, 4 write an audit row, 5 list the organisation and its users with their status
        /// (script Optionccom_ed/040, in dbo because both ED services use the one store). Parameters: @ActionId, @OrganizationId, @UserId, @TargetUserId, @PrimaryOnly, @BatchSize, @IsEnabled,
        /// @RunId, @EntityType, @Identifier, @DisplayName, @Success, @Outcome, @ErrorMessage, @PageNumber, @PageSize, @Search, @SortBy, @SortDescending.
        /// </summary>
        public const string CfrSyncManage = "dbo.usp_CfrSync_Manage";

        /// <summary>
        /// Which of the two ED apps a person signed in to last, selected by @ActionId: 1 last app, 2 record a sign-in (script Optionccom_ed/043, in dbo because both ED services use the one account).
        /// Parameters: @ActionId, @UserId, @AppId.
        /// </summary>
        public const string UserLastAppManage = "dbo.usp_UserLastApp_Manage";

        /// <summary>
        /// The hand-over of a person from one ED app to the other after a CFR launch, selected by @ActionId: 1 create, 2 redeem (script Optionccom_ed/044, in dbo).
        /// Parameters: @ActionId, @Email, @CfrUserId, @CfrLaunchToken, @CfrProductId, @TransferToken.
        /// </summary>
        public const string CfrLaunchTransferManage = "dbo.usp_CfrLaunchTransfer_Manage";
    }
}
