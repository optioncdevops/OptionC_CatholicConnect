namespace CatholicConnect.Diocese.Infrastructure
{
    /// <summary>
    /// Stored procedure names of the Diocese microservice (SQL Server). A repository runs them through IDapperHandler with
    /// CommandType.StoredProcedure and the parameters named in Params.cs. Only procedure names live here.
    /// Rules:
    /// - The value is the schema-qualified procedure name. A procedure of this service is in the Diocese schema (Diocese.usp_{Feature}_Manage);
    ///   a procedure common to all services is in dbo (dbo.usp_{Feature}_{Purpose}). Never the sp_ prefix.
    /// - The read/write procedure of a feature is Diocese.usp_{Feature}_Manage and takes @ActionId first (a DefaultNumber member); a procedure
    ///   for a distinct job is Diocese.usp_{Feature}_{Purpose}.
    /// - One constant per procedure, named {Feature}Manage or {Feature}{Purpose} (for example DioceseManage), with the feature's XML doc that lists the
    ///   ActionId values it handles.
    /// - The procedure itself is a numbered script in Source/Database/2.Script.
    /// </summary>
    /// <example>
    /// <code>
    /// /// &lt;summary&gt;Diocese operations selected by @ActionId (1 insert, 2 update, 3 delete, 4 get by id, 5 get list).&lt;/summary&gt;
    /// public const string DioceseManage = "Diocese.usp_Diocese_Manage";
    /// // in the repository: await dapperHandler.QueryAsync&lt;DioceseResult&gt;(StoredProcedure.DioceseManage, parameters, CommandType.StoredProcedure);
    /// </code>
    /// </example>
    public static class StoredProcedure
    {
        /// <summary>One account (by e-mail or id) with PasswordMatches, its held roles and its menu, three result sets. Parameters: @Email, @UserId, @RoleId, @Password.</summary>
        public const string AuthenticationGetUser = "Diocese.usp_Authentication_GetUser";

        /// <summary>Replaces the password when the current one is right (encrypted in SQL). Parameters: @UserId, @CurrentPassword, @NewPassword, @UpdatedBy. Returns RowsAffected.</summary>
        public const string AuthenticationChangePassword = "Diocese.usp_Authentication_ChangePassword";

        /// <summary>The access of the signed-in user to one feature (0 Deny, 1 Read/Write, 2 Read Only). Parameters: @DioceseId, @UserId, @RoleId, @FeatureId.</summary>
        public const string ModuleRightGetAccess = "Diocese.usp_ModuleRight_GetAccess";

        /// <summary>Consumes a sign-in-as transfer made by an Acutis administrator (dbo.usp_LoginTransfer_Manage ActionId 3; script 076, shared by the Acutis, Diocese and Parish APIs).</summary>
        public const string LoginTransferManage = "dbo.usp_LoginTransfer_Manage";

        /// <summary>The diocese row. Parameters: @DioceseId.</summary>
        public const string DioceseGetProfile = "Diocese.usp_Diocese_GetProfile";

        /// <summary>The lists of the diocese form: bishops, priests, countries, states (four result sets). Parameters: @DioceseId.</summary>
        public const string DioceseGetOptions = "Diocese.usp_Diocese_GetOptions";

        /// <summary>Updates the diocese (Result 1 updated, 0 not found, -2 invalid person, -3 state not in country). Parameters: @DioceseId, the form fields, @UpdatedBy.</summary>
        public const string DioceseUpdateProfile = "Diocese.usp_Diocese_UpdateProfile";

        /// <summary>
        /// Vicariate operations selected by @ActionId: 1 insert, 2 update, 3 delete, 4 get by id, 5 get list (page + total count),
        /// 6 form lists (vicars + code setting). Parameters: @ActionId, @DioceseId, @Id, the form fields, @CreatedBy, @UpdatedBy and the paging parameters.
        /// </summary>
        public const string VicariateManage = "Diocese.usp_Vicariate_Manage";

        /// <summary>
        /// Parish operations selected by @ActionId: 1 insert (with the administrator account and clergy), 2 update, 3 delete, 4 get by id (parish,
        /// mission parishes, administrator, clergy), 5 get list, 6 form lists. Parameters: @ActionId, @DioceseId, @Id, the form fields and the paging parameters.
        /// </summary>
        public const string ParishManage = "Diocese.usp_Parish_Manage";

        /// <summary>
        /// Mission parish operations selected by @ActionId: 1 insert, 2 update, 3 delete, 4 get by id, 5 get list, 6 form lists.
        /// Parameters: @ActionId, @DioceseId, @Id, @MainParishId, the form fields and the paging parameters.
        /// </summary>
        public const string MissionParishManage = "Diocese.usp_MissionParish_Manage";
    }
}
