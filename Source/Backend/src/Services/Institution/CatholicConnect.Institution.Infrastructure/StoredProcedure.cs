namespace CatholicConnect.Institution.Infrastructure
{
    /// <summary>
    /// Stored procedure names of the Institution microservice (SQL Server). A repository runs them through IDapperHandler with
    /// CommandType.StoredProcedure and the parameters named in Params.cs. Only procedure names live here.
    /// Rules:
    /// - The value is the schema-qualified procedure name. A procedure of this service is in the Institution schema (Institution.usp_{Feature}_Manage);
    ///   a procedure common to all services is in dbo (dbo.usp_{Feature}_{Purpose}). Never the sp_ prefix.
    /// - The read/write procedure of a feature is Institution.usp_{Feature}_Manage and takes @ActionId first (a DefaultNumber member); a procedure
    ///   for a distinct job is Institution.usp_{Feature}_{Purpose}.
    /// - One constant per procedure, named {Feature}Manage or {Feature}{Purpose} (for example InstitutionManage), with the feature's XML doc that lists the
    ///   ActionId values it handles.
    /// - The procedure itself is a numbered script in Source/Database/2.Script.
    /// </summary>
    /// <example>
    /// <code>
    /// /// &lt;summary&gt;Institution operations selected by @ActionId (1 insert, 2 update, 3 delete, 4 get by id, 5 get list).&lt;/summary&gt;
    /// public const string InstitutionManage = "Institution.usp_Institution_Manage";
    /// // in the repository: await dapperHandler.QueryAsync&lt;InstitutionResult&gt;(StoredProcedure.InstitutionManage, parameters, CommandType.StoredProcedure);
    /// </code>
    /// </example>
    public static class StoredProcedure
    {
        /// <summary>
        /// Sign-in and session of the Institution portal (script 819), selected by @ActionId: 1 account by id or e-mail (password checked in SQL Server), 2 institutions of the
        /// account, 3 account in one institution, 4 record a sign-in, 5 change password, 6 CFR launch account by e-mail.
        /// </summary>
        public const string AuthenticationManage = "Institution.usp_Authentication_Manage";

        /// <summary>
        /// Forgot / set password of the Institution portal (script 820), selected by @ActionId: 1 create a token for an e-mail, 2 set the password with a token.
        /// </summary>
        public const string PasswordResetManage = "Institution.usp_PasswordReset_Manage";

        /// <summary>
        /// My Profile of the Institution portal (script 821), selected by @ActionId: 1 get, 2 update the names.
        /// </summary>
        public const string ProfileManage = "Institution.usp_Profile_Manage";

        /// <summary>
        /// Rights and menu of the Institution portal (script 818), selected by @ActionId: 1 effective access right of a feature, 2 menu.
        /// </summary>
        public const string ModuleRightManage = "Institution.usp_ModuleRight_Manage";

        /// <summary>
        /// Institution Profile of the Institution portal (script 824), selected by @ActionId: 1 get (profile, supporting parishes), 2 update the institution's own fields and
        /// logo, 3 countries and states, 4 logo file name.
        /// </summary>
        public const string InstitutionProfileManage = "Institution.usp_InstitutionProfile_Manage";

        /// <summary>
        /// Job Roles of the Institution portal (script 825), selected by @ActionId: 1 insert, 2 update, 3 delete, 4 get by id, 5 list, 6 active options, 7 categories.
        /// </summary>
        public const string JobRoleManage = "Institution.usp_JobRole_Manage";

        /// <summary>
        /// Documents of the Institution portal (script 826), selected by @ActionId: 1 insert, 2 update, 3 delete, 4 get by id, 5 list, 6 file, 7 types.
        /// </summary>
        public const string InstitutionDocumentManage = "Institution.usp_InstitutionDocument_Manage";

        /// <summary>
        /// Staff of the Institution portal (script 827), selected by @ActionId: 1 insert, 2 update (a role change ends the row and adds a new one), 3 delete, 4 get by id with the
        /// role history, 5 list, 6 end, 7 Can Sign In on (prepares the row for the invitation), 8 Can Sign In off, 9 Admin flag, 10 person search.
        /// </summary>
        public const string StaffManage = "Institution.usp_Staff_Manage";

        /// <summary>
        /// The Access tab of a staff person (script 828), selected by @ActionId: 1 get, 2 save.
        /// </summary>
        public const string StaffAccessManage = "Institution.usp_StaffAccess_Manage";

        /// <summary>
        /// Import Staff (script 829), selected by @ActionId: 1 check, 2 commit.
        /// </summary>
        public const string StaffImportManage = "Institution.usp_StaffImport_Manage";

        /// <summary>
        /// The counts of the Dashboard (script 830; one purpose, no @ActionId).
        /// </summary>
        public const string DashboardGet = "Institution.usp_Dashboard_Get";

        /// <summary>
        /// Safe Environment tab (script 841, phase IN5), selected by @ActionId: 1 insert, 2 update, 3 delete, 4 get the person's record and status, 5 file.
        /// </summary>
        public const string SafeEnvironmentManage = "Institution.usp_SafeEnvironment_Manage";

        /// <summary>
        /// Licences And Certifications and Catechist Certification tabs (script 842, phase IN5), selected by @ActionId: 1 insert, 2 update, 3 delete, 4 get by id, 5 list,
        /// 6 file, 7 types.
        /// </summary>
        public const string StaffCredentialManage = "Institution.usp_StaffCredential_Manage";

        /// <summary>
        /// Role History and Recognition tabs (script 843, phase IN5), selected by @ActionId: 1 insert, 2 update, 3 delete, 4 get by id, 5 list, 6 service record.
        /// </summary>
        public const string StaffRecognitionManage = "Institution.usp_StaffRecognition_Manage";

        /// <summary>
        /// Compliance Renewals page and dashboard card (script 845, phase IN5), selected by @ActionId: 1 list, 2 summary.
        /// </summary>
        public const string ComplianceRenewalManage = "Institution.usp_ComplianceRenewal_Manage";

        /// <summary>
        /// The reminder e-mails of the daily job (script 846, phase IN5), selected by @ActionId: 1 due items, 2 recipients, 3 record sent.
        /// </summary>
        public const string ComplianceReminderManage = "Institution.usp_ComplianceReminder_Manage";

        /// <summary>
        /// The Exit tab of Staff Details (script 844, phase IN5), selected by @ActionId: 1 insert (ends the person's current rows and the login), 2 update, 3 get, 4 reasons.
        /// </summary>
        public const string StaffExitManage = "Institution.usp_StaffExit_Manage";
    }
}
