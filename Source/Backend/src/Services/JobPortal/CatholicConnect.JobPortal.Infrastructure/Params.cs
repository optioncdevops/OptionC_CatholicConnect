namespace CatholicConnect.JobPortal.Infrastructure
{
    /// <summary>
    /// SQL parameter names of the JobPortal microservice, used by the SQL texts (QueryText.cs) and the stored procedures
    /// (StoredProcedure.cs). Only parameter names live here: no SQL text, no procedure names.
    /// The names are grouped in nested static classes, the way the message catalog groups its texts:
    /// - Common: the parameters every procedure of every controller of this service can take (ActionId and the paging parameters), and any
    ///   parameter that two or more controllers of this service use. Use it as Params.Common.ActionId.
    /// - One class per API controller, named like the controller without the Controller suffix (JobPortal for JobPortalController), that holds the
    ///   parameters only that controller's procedures take. Use it as Params.JobPortal.Id. Add a class when a controller is added.
    /// Rules:
    /// - The value is the parameter name exactly as it is written in SQL Server, with the leading @.
    /// - One constant per parameter, named after it without the @ (for example Id, Status, PageNumber).
    /// - A parameter is declared once: in Common when two or more controllers use it, otherwise in the class of its controller.
    /// - ActionId is the first parameter of every procedure that serves more than one action; its value is always a DefaultNumber
    ///   member (CatholicConnect.Unified.Enums), never a literal number.
    /// </summary>
    /// <example>
    /// <code>
    /// // in the repository:
    /// var parameters = new DynamicParameters();
    /// parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
    /// parameters.Add(Params.JobPortal.Id, id, DbType.Int32);
    /// </code>
    /// </example>
    public static class Params
    {
        /// <summary>
        /// Parameters shared by every controller of the JobPortal microservice: the action selector and the server-side list parameters
        /// (the fields of PagedQueryDTO).
        /// </summary>
        public static class Common
        {
            /// <summary>The action the stored procedure performs; pass a DefaultNumber member, for example (int)DefaultNumber.One for an insert.</summary>
            public const string ActionId = "@ActionId";

            /// <summary>The page to return, starting at 1 (PagedQueryDTO.PageNumber).</summary>
            public const string PageNumber = "@PageNumber";

            /// <summary>The number of rows in a page (PagedQueryDTO.PageSize).</summary>
            public const string PageSize = "@PageSize";

            /// <summary>The search text, or NULL for no search (PagedQueryDTO.Search).</summary>
            public const string Search = "@Search";

            /// <summary>The sort column name, matched against a whitelist in the procedure (PagedQueryDTO.SortBy).</summary>
            public const string SortBy = "@SortBy";

            /// <summary>1 for a descending sort, 0 for ascending (PagedQueryDTO.SortDescending).</summary>
            public const string SortDescending = "@SortDescending";
        }

        /// <summary>
        /// Parameters of the JobPortalController procedures that no other controller uses; constants are added per feature.
        /// </summary>
        public static class JobPortal
        {
        }

        /// <summary>
        /// Parameters of the AuthenticationController procedures and queries (JobPortal.usp_Account_Manage, QueryText.OrganizationUsersByEmail).
        /// </summary>
        public static class Authentication
        {
            /// <summary>The Job Portal account id (JobPortal.Account.Id).</summary>
            public const string Id = "@Id";

            /// <summary>The e-mail CFR proved.</summary>
            public const string Email = "@Email";

            /// <summary>The organization users of the e-mail read from optionccom_ed, as a JSON array (ActionId 1).</summary>
            public const string OrganizationUsers = "@OrganizationUsers";
        }
    }
}
