namespace CatholicConnect.ParishAcutis.Infrastructure
{
    /// <summary>
    /// Stored procedure names of the ParishAcutis microservice (SQL Server). A repository runs them through IDapperHandler with
    /// CommandType.StoredProcedure and the parameters named in Params.cs. Only procedure names (and the names of the table types a procedure takes) live here.
    /// Rules:
    /// - The value is the schema-qualified procedure name. A procedure of this service is in the ParishAcutis schema (ParishAcutis.usp_{Feature}_Manage);
    ///   a procedure common to all services is in dbo (dbo.usp_{Feature}_{Purpose}). Never the sp_ prefix.
    /// - The read/write procedure of a feature is ParishAcutis.usp_{Feature}_Manage and takes @ActionId first (a DefaultNumber member); a procedure
    ///   for a distinct job is ParishAcutis.usp_{Feature}_{Purpose}.
    /// - One constant per procedure, named {Feature}Manage or {Feature}{Purpose} (for example ParishAcutisManage), with the feature's XML doc that lists the
    ///   ActionId values it handles.
    /// - The procedure itself is a numbered script in Source/Database/2.Script.
    /// </summary>
    /// <example>
    /// <code>
    /// /// &lt;summary&gt;ParishAcutis operations selected by @ActionId (1 insert, 2 update, 3 delete, 4 get by id, 5 get list).&lt;/summary&gt;
    /// public const string ParishAcutisManage = "ParishAcutis.usp_ParishAcutis_Manage";
    /// // in the repository: await dapperHandler.QueryAsync&lt;ParishAcutisResult&gt;(StoredProcedure.ParishAcutisManage, parameters, CommandType.StoredProcedure);
    /// </code>
    /// </example>
    public static class StoredProcedure
    {
        /// <summary>One Acutis account (by e-mail or id) with PasswordMatches and the menu of its role, two result sets. Parameters: @Email, @UserId, @Password.</summary>
        public const string AuthenticationGetUser = "ParishAcutis.usp_Authentication_GetUser";

        /// <summary>The profile of the signed-in Acutis user (names, contact data, role name, photo file name), one row. Parameter: @UserId.</summary>
        public const string AuthenticationGetProfile = "ParishAcutis.usp_Authentication_GetProfile";

        /// <summary>Replaces the password when the current one is right (encrypted in SQL). Parameters: @UserId, @CurrentPassword, @NewPassword, @UpdatedBy. Returns RowsAffected.</summary>
        public const string AuthenticationChangePassword = "ParishAcutis.usp_Authentication_ChangePassword";

        /// <summary>Records a successful sign-in: one ParishAcutis.UserLoginHistory row and ParishAcutis.UserDetails.LastLoginOn, in one transaction. Parameters: @UserId, @IpAddress, @Browser. Returns Result (1 recorded, 0 user not found).</summary>
        public const string AuthenticationRecordLogin = "ParishAcutis.usp_Authentication_RecordLogin";

        /// <summary>The access of the signed-in user to one feature (0 Deny, 1 Read/Write, 2 Read Only). Parameters: @UserId, @RoleId, @FeatureId.</summary>
        public const string ModuleRightGetAccess = "ParishAcutis.usp_ModuleRight_GetAccess";

        /// <summary>Forgot / reset password: create a token, read a token, reset the password (script 075).</summary>
        public const string PasswordResetManage = "ParishAcutis.usp_PasswordReset_Manage";

        /// <summary>Sign-in-as transfers shared by the Acutis, Diocese and Parish APIs: create for a diocese, create for a parish, consume (script 076, dbo).</summary>
        public const string LoginTransferManage = "dbo.usp_LoginTransfer_Manage";

        /// <summary>
        /// Acutis user operations selected by @ActionId (1 insert, 2 update, 3 delete, 4 get by id, 5 get list, 6 roles, 7 photo file name).
        /// Parameters: @ActionId, @Id, @Email, @Password, @FirstName, @MiddleName, @LastName, @Gender, @HomePhone, @CellPhone, @OfficePhone,
        /// @Address1, @Address2, @City, @StateId, @CountryId, @ZipCode, @RoleId, @IsActive, @PhotoFileName, @RemovePhoto, @CreatedBy, @UpdatedBy and the paging parameters.
        /// </summary>
        public const string UserManage = "ParishAcutis.usp_User_Manage";

        /// <summary>Dashboard counts selected by @ActionId (1 summary: the dioceses and the parishes by Customers Type). Parameters: @ActionId.</summary>
        public const string DashboardManage = "ParishAcutis.usp_Dashboard_Manage";

        /// <summary>Country and state lists selected by @ActionId (1 countries, 2 states of a country). Parameters: @ActionId, @CountryId.</summary>
        public const string LookupManage = "ParishAcutis.usp_Lookup_Manage";

        /// <summary>
        /// Acutis role operations (Role Details page) selected by @ActionId (1 insert, 2 update, 3 delete, 4 get by id, 5 get list).
        /// Parameters: @ActionId, @Id, @Name, @CreatedBy, @UpdatedBy and the paging parameters.
        /// </summary>
        public const string RoleManage = "ParishAcutis.usp_Role_Manage";

        /// <summary>
        /// Data Acquisition operations selected by @ActionId (1 insert, 2 update, 3 delete, 4 get by id, 5 get list, 6 country options) over the node
        /// @SupportDataId (1 Diocese Role, 2 Parish Role, 3 Country, 4 State).
        /// Parameters: @ActionId, @SupportDataId, @Id, @Name, @CountryId, @CreatedBy, @UpdatedBy and the paging parameters.
        /// </summary>
        public const string SupportDataManage = "ParishAcutis.usp_SupportData_Manage";

        /// <summary>
        /// Diocese administration selected by @ActionId (1 insert, 2 update, 3 delete, 4 get by id, 5 get list, 6 form options, 7 users of a diocese, 8 logo file name).
        /// Parameters: @ActionId, @Id, @Code, @Name, @Motto, @StartedOn, @EstablishedOn, @AddressLine1, @AddressLine2, @City, @StateId, @ZipCode, @CountryId, @Email,
        /// @Mobile, @Phone, @Fax, @Website, @IsClosed, @LogoFileName, @RemoveLogo, @AdminEmail, @AdminFirstName, @AdminLastName, @AdminGender, @Password, @CreatedBy,
        /// @UpdatedBy and the paging parameters.
        /// </summary>
        public const string DioceseManage = "ParishAcutis.usp_Diocese_Manage";

        /// <summary>
        /// Parish administration across the dioceses selected by @ActionId (1 insert, 2 update, 3 delete, 4 get by id, 5 get list, 6 form options, 7 users of a parish, 8 logo file name).
        /// Parameters: @ActionId, @Id, @DioceseId, @Code, @Name, @Patron, @StartedOn, @EstablishedOn, @AddressLine1, @AddressLine2, @City, @StateId, @ZipCode, @CountryId, @Mobile,
        /// @Landline, @Email, @Website, @IsMemberRegistrationEnabled, @LogoFileName, @RemoveLogo, @PastorId, @AssociatePastorIds, @AssistantPastorIds, @AdminEmail, @AdminFirstName,
        /// @AdminLastName, @AdminGender, @Password, @CreatedBy, @UpdatedBy, the paging parameters and @PastorIds (version 6, script 616).
        /// </summary>
        public const string ParishManage = "ParishAcutis.usp_Parish_Manage";

        /// <summary>
        /// CFR data sync operations selected by @ActionId (1 status counts, 2 paged list, 3 next batch of source rows, 4 write an audit row, 5 audit history of an entity), script 158.
        /// Parameters: @ActionId, @Kind, @Scope, @EntityTypeId, @EntityId, @IncludeUsers, @UsersOnly (script 602), @BatchSize, @AfterStage, @AfterOrgId, @AfterEntityId, @StatusId, @RunId, @ParentDioceseId, @Identifier, @DisplayName,
        /// @Success, @Outcome, @ErrorCode, @ErrorMessage, @DryRun, @TriggeredBy and the paging, search and sort parameters. ActionId 3 is the only place a password is read.
        /// </summary>
        public const string CfrSyncManage = "ParishAcutis.usp_CfrSync_Manage";

        /// <summary>
        /// CFR sync queue operations selected by @ActionId (1 add a parish, 2 add every parish not yet synced, 3 claim due rows, 4 complete a row, 5 fail a row, 6 paged list, 7 requeue a given-up row), script 601.
        /// Parameters: @ActionId, @ParishId, @Id, @Version, @RequestedBy, @MaxRows, @LockSeconds, @Reason, @DelayMinutes, @GiveUp, @StatusId and the paging, search and sort parameters.
        /// </summary>
        public const string CfrSyncQueueManage = "ParishAcutis.usp_CfrSyncQueue_Manage";

        /// <summary>
        /// The platform admin's read-only view of the institution register (dbo.Institution) across every diocese, selected by @ActionId (1 paged list: page + total count,
        /// 2 get by id: the institution then its supporting parishes, 3 options: dioceses, types, owner kinds, 4 summary: totals, per owner kind, top dioceses), script 835.
        /// Parameters: @ActionId, @Id, @DioceseId, @SponsorKind, @InstitutionTypeId, @IsActive, @TopCount and the paging, search and sort parameters.
        /// </summary>
        public const string InstitutionGet = "ParishAcutis.usp_Institution_Get";

        /// <summary>
        /// CFR user worker operations selected by @ActionId (1 list the users to push, 2 record the result of a push), script 606.
        /// Parameters: @ActionId, @Kind, @BatchSize, @MaxAttempts, @EntityTypeId, @EntityId, @Success, @Attempts, @DelayMinutes.
        /// </summary>
        public const string CfrSyncUserManage = "ParishAcutis.usp_CfrSyncUser_Manage";

        /// <summary>
        /// User Rights operations of the Acutis and Diocese portals selected by @ActionId (1 roles of a portal, 2 get the rights of a role, 3 save the rights of a role, 4 dioceses).
        /// Parameters: @ActionId, @PortalId, @RoleId, @DioceseId, @Rights (table type <see cref="UserRightType"/>), @UpdatedBy, @CreatedBy, @PageNumber, @PageSize, @Search.
        /// </summary>
        public const string UserRightManage = "ParishAcutis.usp_UserRight_Manage";

        /// <summary>
        /// Liturgy Calendar operations selected by @ActionId (1 insert, 2 update, 3 delete, 4 get by id, 5 get list, 6 calendar window).
        /// Parameters: @ActionId, @Id, @LiturgyDate, @LiturgyTitle, @FirstReading, @Psalms, @SecondReading, @Alleluia, @Gospel, @DayOfSpecial, @Notes, @FromDate, @ToDate, @CreatedBy,
        /// @UpdatedBy and the paging parameters.
        /// </summary>
        public const string LiturgyReadingManage = "ParishAcutis.usp_LiturgyReading_Manage";

        /// <summary>
        /// The Excel import of the liturgy readings (distinct job), selected by @ActionId: 1 existing dates among the rows of @Rows, 2 commit all rows in one transaction. Parameters: @ActionId, @Rows, @CreatedBy.
        /// </summary>
        public const string LiturgyReadingImport = "ParishAcutis.usp_LiturgyReading_Import";

        /// <summary>
        /// The congregation master (dbo, written only by this service, Religious Congregations RC2) selected by @ActionId (1 insert, 2 update, 3 delete, 4 get by id, 5 get list,
        /// 6 options, 7 set logo, 8 clear logo); scripts 143 and 148. Parameters: @ActionId, @Id, @CongregationType, @Name, @Abbreviation, @CanonicalRight, @InstituteForm, @IsClerical,
        /// @HomeDioceseId, @Founder, @FoundedPlace, @FoundedYear, @Charism, @FeastDay, @GeneralateAddress, @GeneralateCity, @GeneralateCountryId, @Website, @IsActive, @LogoFileName,
        /// @CreatedBy, @UpdatedBy and the paging parameters.
        /// </summary>
        public const string CongregationManage = "dbo.usp_Congregation_Manage";

        /// <summary>
        /// The provinces of a congregation selected by @ActionId (1 insert, 2 update, 3 delete, 4 get by id, 5 get list, 6 options); script 143. Parameters: @ActionId, @Id,
        /// @CongregationId, @Name, @AddressLine1, @AddressLine2, @City, @StateId, @ZipCode, @CountryId, @ProvincialSuperior, @Email, @Phone, @Website, @IsActive, @CreatedBy,
        /// @UpdatedBy and the paging parameters.
        /// </summary>
        public const string CongregationProvinceManage = "dbo.usp_CongregationProvince_Manage";

        /// <summary>
        /// The requests of the dioceses for a new congregation, shared with the Diocese API (DPCommon), selected by @ActionId (1 insert, 2 withdraw, 3 approve, 4 reject,
        /// 5 get list, 6 get by id); scripts 144 and 147. This service calls 3, 4, 5 and 6. Parameters: @ActionId, @Id, @DioceseId, @CongregationType, @Status, @CongregationId,
        /// @ReviewNote, @UpdatedBy and the paging parameters.
        /// </summary>
        public const string CongregationRequestManage = "dbo.usp_CongregationRequest_Manage";

        /// <summary>
        /// The portal accounts of a congregation (dbo, Religious Congregations RC6, script 353) selected by @ActionId: 1 insert, 2 update, 3 deactivate, 4 get by id, 5 get list
        /// (page + total count), 6 reset password. This service onboards Provincials (@PortalRole 1) with no portal scope; the Diocese API (Congregation portal) calls it for the
        /// Local Superiors. Parameters: @ActionId, @CongregationId, @Id, @PortalRole, @ProvinceId, @FirstName, @LastName, @Email, @Password, @IsActive, @Role, @CreatedBy,
        /// @UpdatedBy and the paging parameters.
        /// </summary>
        public const string CongregationUserManage = "dbo.usp_CongregationUser_Manage";

        /// <summary>
        /// Acutis &gt; Seminaries (Seminary schema, script 636) selected by @ActionId: 1 get list (page + total count; filters @OwnerType and @IsActive), 2 get by id (the seminary,
        /// its stage ids, its ownership transfers), 3 add with the first Administrator (owner from the form; the new id, or -1, -2, -3, -6), 4 update (1, -1, -3, -4), 5 set status
        /// (1, -4), 6 transfer ownership (1, -4, -5, -6), 7 form options (dioceses, congregations, provinces, states, countries). @UserId is written to CreatedBy / UpdatedBy only.
        /// </summary>
        public const string AcutisSeminaryManage = "Seminary.usp_AcutisSeminary_Manage";

        /// <summary>The table type of the @Rows parameter of <see cref="LiturgyReadingImport"/>: one row per reading of the import file (RowNumber, LiturgyDate and the eight reading columns). A table type is named here because only a procedure call uses it.</summary>
        public const string LiturgyReadingImportType = "ParishAcutis.LiturgyReadingImportType";

        /// <summary>The table type of the @Rights parameter of <see cref="UserRightManage"/>: one row per feature (FeatureId int, AccessRight tinyint). A table type is named here because only a procedure call uses it.</summary>
        public const string UserRightType = "ParishAcutis.UserRightType";

        /// <summary>Legacy sync (dbo, script 156, owner decisions O16 and O17): the values a legacy diocese is created or updated from and its link (@DioceseId).</summary>
        public const string LegacySyncGetDiocese = "dbo.usp_LegacySync_GetDiocese";

        /// <summary>Legacy sync: stores the link of a live, unlinked diocese and its administrator's legacy login (@DioceseId, @LegacyDioceseId, @LegacySiteLoginId, @LegacyUserId); LinkResult 1, 0 or -1.</summary>
        public const string LegacySyncSetDioceseLink = "dbo.usp_LegacySync_SetDioceseLink";

        /// <summary>Legacy sync queue (script 157, owner decision O18): asks for a copy by the background worker of the Diocese API (@Kind, @EntityId); RowsAffected.</summary>
        public const string LegacySyncQueueAdd = "dbo.usp_LegacySyncQueue_Add";

        /// <summary>Legacy sync queue: a parish row for every live main parish of a diocese without a link and without a waiting row (@DioceseId); RowsAffected.</summary>
        public const string LegacySyncQueueAddPendingParishes = "dbo.usp_LegacySyncQueue_AddPendingParishes";

        /// <summary>
        /// The Donor and Event organisations, in the database <b>optionccom_ed</b> (run it through IEdDapperHandler, never IDapperHandler), selected by @ActionId (5 get list:
        /// page + total count, 4 get by id, 1 create with the first Admin account, 2 update, 6 access-rights list: page + total count, 7 save access rights, 8 form options:
        /// states then countries; 3 is not used); scripts Optionccom_ed/062 to 064 (the rows a save adds are created by -1, the legacy "EDV Super Admin"; the logo file name
        /// is read and written by QueryText.OrganizationLogo*, not by this procedure). Parameters: @ActionId, @OrganizationId and the paging parameters.
        /// </summary>
        public const string OrganizationManage = "ParishAcutis.usp_Organization_Manage";

        /// <summary>The table type of the @AccessList parameter of <see cref="OrganizationManage"/> (optionccom_ed): OrganizationId, IsDMSAccess, IsEMSAccess.</summary>
        public const string OrganizationAccessRightType = "ParishAcutis.OrganizationAccessRightList";

        /// <summary>
        /// The MattMoney payment settings of the Donor and Event organisations, in the database <b>optionccom_ed</b> (run it through IEdDapperHandler), a common object of the
        /// Acutis portal (writes) and the Donor service (reads the keys), selected by @ActionId (1 the decrypted keys, Donor only; 2 the settings without a key; 3 save); script
        /// Optionccom_ed/071. The keys are encrypted and decrypted in SQL Server with the passphrase passed in @EncryptionKey.
        /// </summary>
        public const string OrganizationPaymentManage = "dbo.usp_OrganizationPayment_Manage";
    }
}
