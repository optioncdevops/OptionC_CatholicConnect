namespace CatholicConnect.JobPortal.Infrastructure
{
    /// <summary>
    /// Stored procedure names of the JobPortal microservice (SQL Server). A repository runs them through IDapperHandler with
    /// CommandType.StoredProcedure and the parameters named in Params.cs. Only procedure names live here.
    /// Rules:
    /// - The value is the schema-qualified procedure name. A procedure of this service is in the JobPortal schema (JobPortal.usp_{Feature}_Manage);
    ///   a procedure common to all services is in dbo (dbo.usp_{Feature}_{Purpose}). Never the sp_ prefix.
    /// - The read/write procedure of a feature is JobPortal.usp_{Feature}_Manage and takes @ActionId first (a DefaultNumber member); a procedure
    ///   for a distinct job is JobPortal.usp_{Feature}_{Purpose}.
    /// - One constant per procedure, named {Feature}Manage or {Feature}{Purpose} (for example JobPortalManage), with the feature's XML doc that lists the
    ///   ActionId values it handles.
    /// - The procedure itself is a numbered script in Source/Database/2.Script.
    /// </summary>
    /// <example>
    /// <code>
    /// /// &lt;summary&gt;JobPortal operations selected by @ActionId (1 insert, 2 update, 3 delete, 4 get by id, 5 get list).&lt;/summary&gt;
    /// public const string JobPortalManage = "JobPortal.usp_JobPortal_Manage";
    /// // in the repository: await dapperHandler.QueryAsync&lt;JobPortalResult&gt;(StoredProcedure.JobPortalManage, parameters, CommandType.StoredProcedure);
    /// </code>
    /// </example>
    public static class StoredProcedure
    {
        /// <summary>
        /// Job Portal accounts (script 674), selected by @ActionId: 1 sign-in sync of every account of an e-mail, 2 get one active account,
        /// 3 the active accounts sharing the e-mail of an account, 4 record the sign-in.
        /// </summary>
        public const string AccountManage = "JobPortal.usp_Account_Manage";
    }
}
