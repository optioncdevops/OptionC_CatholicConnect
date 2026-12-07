namespace CatholicConnect.AIAssistant.Infrastructure
{
    /// <summary>
    /// Stored procedure names of the AIAssistant microservice (SQL Server). A repository runs them through IDapperHandler with
    /// CommandType.StoredProcedure and the parameters named in Params.cs. Only procedure names live here.
    /// Rules:
    /// - The value is the schema-qualified procedure name. A procedure of this service is in the AIAssistant schema (AIAssistant.usp_{Feature}_Manage);
    ///   a procedure common to all services is in dbo (dbo.usp_{Feature}_{Purpose}). Never the sp_ prefix.
    /// - The read/write procedure of a feature is AIAssistant.usp_{Feature}_Manage and takes @ActionId first (a DefaultNumber member); a procedure
    ///   for a distinct job is AIAssistant.usp_{Feature}_{Purpose}.
    /// - One constant per procedure, named {Feature}Manage or {Feature}{Purpose}, with the feature's XML doc that lists the ActionId values it handles.
    /// - The procedures are the numbered scripts of Source/Database/AIAssistant (their own number sequence, run after Source/Database/2.Script).
    /// </summary>
    public static class StoredProcedure
    {
        /// <summary>AI Customers (a diocese or parish with the module) selected by @ActionId: 1 insert, 2 update, 3 reserved (never used), 4 get one (five result sets), 5 list (page, then the total count), 6 exists check.</summary>
        public const string TenantAccountManage = "AIAssistant.usp_TenantAccount_Manage";

        /// <summary>The users of an AI Customer selected by @ActionId: 1 allow or stop one user, 2 replace the allowed set, 3 reserved (never used), 4 allowed ids, 5 candidate list (page, then the total count).</summary>
        public const string TenantUserManage = "AIAssistant.usp_TenantUser_Manage";

        /// <summary>The right of an Acutis staff user to one AI Integration page (one row, AccessRight 0, 1 or 2).</summary>
        public const string StaffAccessCheck = "AIAssistant.usp_StaffAccess_Check";
    }
}
