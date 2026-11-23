namespace CatholicConnect.Congregation.Infrastructure
{
    /// <summary>
    /// Stored procedure names of the Congregation microservice (SQL Server). A repository runs them through IDapperHandler with CommandType.StoredProcedure and the
    /// parameters named in Params.cs. Only procedure names live here.
    /// Rules:
    /// - The value is the schema-qualified procedure name. A procedure only this service calls is in the Congregation schema (Congregation.usp_{Feature}_Manage,
    ///   moved from dbo by scripts 443 to 453 in RC10); a procedure two services call stays in dbo (dbo.usp_CongregationUser_Manage, also called by ParishAcutis;
    ///   dbo.usp_CongregationReport_Get, called through DPCommon). Never the sp_ prefix.
    /// - The read/write procedure of a feature takes @ActionId first (a DefaultNumber member).
    /// - The procedure itself is a numbered script in Source/Database/2.Script.
    /// </summary>
    public static class StoredProcedure
    {
        /// <summary>
        /// The accounts of the Congregation portal (Religious Congregations RC6, script 352) selected by @ActionId: 1 get the account (by @UserId or @Email, with PasswordMatches for
        /// @Password), 2 record a sign-in, 3 change password (@CurrentPassword, @NewPassword; returns RowsAffected).
        /// </summary>
        public const string AuthenticationManage = "Congregation.usp_Authentication_Manage";

        /// <summary>
        /// Forgot / reset password of the Congregation portal (scripts 352 and 355) selected by @ActionId: 1 create a token for an e-mail (@Email, @TokenHash, @ExpiryMinutes,
        /// @MaxRequests, @WindowMinutes; the account or no row), 2 reset the password (@TokenHash, @NewPassword; RowsAffected).
        /// </summary>
        public const string PasswordResetManage = "Congregation.usp_PasswordReset_Manage";

        /// <summary>
        /// The read-only screens of the Congregation portal (script 354) selected by @ActionId: 1 dashboard, 2 presence list (page + total count), 3 presence get, 4 house
        /// options (house types, houses, parishes). Scope from the token: @CongregationId, @ProvinceId, @HouseId.
        /// </summary>
        public const string PortalManage = "Congregation.usp_Portal_Manage";

        /// <summary>
        /// The houses of the Congregation portal (script 393) selected by @ActionId: 1 insert, 2 update, 3 delete, 4 get (through dbo.usp_CongregationHouse_Manage with the
        /// presence's diocese and type), 5 list (page + total count). Scope from the token: @CongregationId, @ProvinceId, @HouseId.
        /// </summary>
        public const string HouseManage = "Congregation.usp_House_Manage";

        /// <summary>
        /// The members of the Congregation portal (scripts 394 and 402) selected by @ActionId: 1 insert (person and membership), 2 update, 3 delete (unlink), 4 get, 5 list,
        /// 6 transfer to another presence (RC18), 7 transfer history. Scope from the token: @CongregationId, @ProvinceId, @HouseId.
        /// </summary>
        public const string MemberManage = "Congregation.usp_Member_Manage";

        /// <summary>
        /// The formation of the Congregation portal (script 395) selected by @ActionId: 1 list, 2 member history (two result sets), 3 stage options, 4 save a formation row,
        /// 5 delete a formation row. Scope from the token: @CongregationId, @ProvinceId, @HouseId.
        /// </summary>
        public const string FormationManage = "Congregation.usp_Formation_Manage";

        /// <summary>
        /// The assignments of the Congregation portal (script 396) selected by @ActionId: 1 insert (kinds 3 to 5 Pending), 2 update, 3 end, 4 delete, 5 get, 6 list, 7 target
        /// options (three result sets). Scope from the token: @CongregationId, @ProvinceId, @HouseId.
        /// </summary>
        public const string AssignmentManage = "Congregation.usp_Assignment_Manage";

        /// <summary>
        /// The away and abroad records of the Congregation portal (script 397) selected by @ActionId: 1 insert, 2 update, 3 record return, 4 delete, 5 get, 6 list, 7 options
        /// (three result sets). Scope from the token: @CongregationId, @ProvinceId, @HouseId.
        /// </summary>
        public const string AbsenceManage = "Congregation.usp_Absence_Manage";

        /// <summary>
        /// The works of the Congregation portal (script 398) selected by @ActionId: 1 insert, 2 update, 3 delete, 4 get, 5 list, 6 options (two result sets). Scope from
        /// the token: @CongregationId, @ProvinceId (a Local Superior reaches nothing).
        /// </summary>
        public const string WorkManage = "Congregation.usp_Work_Manage";

        /// <summary>
        /// The parish links of the Congregation portal (script 399) selected by @ActionId: 1 list, 2 propose (Pending, RC19). Scope from the token: @CongregationId,
        /// @ProvinceId (a Local Superior reaches nothing).
        /// </summary>
        public const string ParishManage = "Congregation.usp_Parish_Manage";

        /// <summary>
        /// The accounts of a congregation (dbo, script 353) selected by @ActionId: 1 insert, 2 update, 3 deactivate, 4 get by id, 5 get list (page + total count), 6 reset password.
        /// Scope parameters from the server: @CongregationId, @ScopeProvinceId, @ManagedRole. The ParishAcutis service calls the same procedure for the onboarding.
        /// </summary>
        public const string CongregationUserManage = "dbo.usp_CongregationUser_Manage";

        /// <summary>
        /// The rights and the menu of the Congregation portal (Congregation schema, RC10, script 442) selected by @ActionId: 1 the access right of @PortalRole on @FeatureId
        /// (the @CongregationId row, else the default row, else 0), 2 the menu of the role (active features with Read/Write or Read Only).
        /// </summary>
        public const string ModuleRightManage = "Congregation.usp_ModuleRight_Manage";
    }
}
