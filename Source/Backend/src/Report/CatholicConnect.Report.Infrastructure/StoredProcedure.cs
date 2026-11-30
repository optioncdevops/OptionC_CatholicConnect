namespace CatholicConnect.Report.Infrastructure
{
    /// <summary>
    /// Stored procedure names of the Report microservice (SQL Server). A repository runs them through IDapperHandler with
    /// CommandType.StoredProcedure and the parameters named in Params.cs. Only procedure names live here.
    /// Rules:
    /// - The value is the schema-qualified procedure name. A procedure of this service is in the Report schema (Report.usp_{Feature}_Manage);
    ///   a procedure common to all services is in dbo (dbo.usp_{Feature}_{Purpose}). Never the sp_ prefix.
    /// - The read/write procedure of a feature is Report.usp_{Feature}_Manage and takes @ActionId first (a DefaultNumber member); a procedure
    ///   for a distinct job is Report.usp_{Feature}_{Purpose}.
    /// - One constant per procedure, named {Feature}Manage or {Feature}{Purpose} (for example ReportManage), with the feature's XML doc that lists the
    ///   ActionId values it handles.
    /// - The procedure itself is a numbered script in Source/Database/2.Script.
    /// </summary>
    /// <example>
    /// <code>
    /// /// &lt;summary&gt;Report operations selected by @ActionId (1 insert, 2 update, 3 delete, 4 get by id, 5 get list).&lt;/summary&gt;
    /// public const string ReportManage = "Report.usp_Report_Manage";
    /// // in the repository: await dapperHandler.QueryAsync&lt;ReportResult&gt;(StoredProcedure.ReportManage, parameters, CommandType.StoredProcedure);
    /// </code>
    /// </example>
    public static class StoredProcedure
    {
        /// <summary>
        /// The Parish Acutis diocese procedure (owned by the ParishAcutis service, reused as it is, owner decision: no report procedure of its own).
        /// The Diocese List report uses ActionId 5 (DefaultNumber.Five, get list): result set 1 the page of dioceses, 2 the total count.
        /// </summary>
        public const string DioceseManage = "ParishAcutis.usp_Diocese_Manage";

        /// <summary>
        /// The Parish Acutis access check (owned by the ParishAcutis service, reused as it is): the right of a role on a feature of the Acutis
        /// menu (0 none, 1 Read/Write, 2 Read Only) for an active, unlocked Acutis user holding that role.
        /// </summary>
        public const string ModuleRightGetAccess = "ParishAcutis.usp_ModuleRight_GetAccess";

        /// <summary>
        /// The Parish Acutis sign-in lookup (owned by the ParishAcutis service, reused as it is): finds an Acutis account by e-mail and compares the
        /// typed password with the encrypted one inside SQL Server (dbo.fn_PasswordMatches), returning only the outcome. Result set 1 the account
        /// with PasswordMatches, IsActive and IsLocked; result set 2 the menu, which the Report Portal does not read.
        /// </summary>
        public const string AuthenticationGetUser = "ParishAcutis.usp_Authentication_GetUser";

        /// <summary>
        /// The Parish access check (owned by the Parish service, reused as it is): the right of a role on a feature of the Parish menu (0 none,
        /// 1 Read/Write, 2 Read Only) for an active, unlocked user of that parish holding that role.
        /// </summary>
        public const string ParishModuleRightGetAccess = "Parish.usp_ModuleRight_GetAccess";

        /// <summary>
        /// The Parish baptism register procedure (owned by the Parish service, reused as it is). The Baptism Certificate uses ActionId 7
        /// (DefaultNumber.Seven, certificate): result set 1 the entry (scoped to the parish, and to the own family for a parishioner), 2 the parish header.
        /// </summary>
        public const string BaptismManage = "Parish.usp_Baptism_Manage";

        /// <summary>
        /// The Parish first holy communion register procedure (owned by the Parish service, reused as it is). The First Holy Communion Certificate uses
        /// ActionId 7 (DefaultNumber.Seven, certificate): result set 1 the entry (scoped to the parish, and to the own family for a parishioner), 2 the parish header.
        /// </summary>
        public const string EucharistManage = "Parish.usp_Eucharist_Manage";

        /// <summary>
        /// The Parish confirmation register procedure (owned by the Parish service, reused as it is). The Confirmation Certificate uses ActionId 7
        /// (DefaultNumber.Seven, certificate): result set 1 the entry (scoped to the parish, and to the own family for a parishioner), 2 the parish header.
        /// </summary>
        public const string ConfirmationManage = "Parish.usp_Confirmation_Manage";

        /// <summary>
        /// The Parish matrimony register procedure (owned by the Parish service, reused as it is). The Holy Matrimony Certificate uses ActionId 7
        /// (DefaultNumber.Seven, certificate): result set 1 the entry (scoped to the parish, and for a parishioner to a groom or bride of the own family), 2 the parish header.
        /// </summary>
        public const string MatrimonyManage = "Parish.usp_Matrimony_Manage";
    }
}
