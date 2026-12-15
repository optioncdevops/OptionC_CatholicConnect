namespace CatholicConnect.Report.Infrastructure
{
    /// <summary>
    /// SQL parameter names of the Report microservice, used by the SQL texts (QueryText.cs) and the stored procedures
    /// (StoredProcedure.cs). Only parameter names live here: no SQL text, no procedure names.
    /// The names are grouped in nested static classes, the way the message catalog groups its texts:
    /// - Common: the parameters every procedure of every controller of this service can take (ActionId and the paging parameters), and any
    ///   parameter that two or more controllers of this service use. Use it as Params.Common.ActionId.
    /// - One class per API controller, named like the controller without the Controller suffix (Report for ReportController), that holds the
    ///   parameters only that controller's procedures take. Use it as Params.Report.Id. Add a class when a controller is added.
    /// Rules:
    /// - The value is the parameter name exactly as it is written in SQL Server, with the leading @.
    /// - One constant per parameter, named after it without the @ (for example Id, Status, PageNumber).
    /// - A parameter is declared once: in Common when two or more controllers use it, otherwise in the class of its controller.
    /// - ActionId is the first parameter of every procedure that serves more than one action; its value is always a DefaultNumber
    ///   member (Common/Enums), never a literal number.
    /// </summary>
    /// <example>
    /// <code>
    /// // in the repository:
    /// var parameters = new DynamicParameters();
    /// parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
    /// parameters.Add(Params.Report.Id, id, DbType.Int32);
    /// </code>
    /// </example>
    public static class Params
    {
        /// <summary>
        /// Parameters shared by every controller of the Report microservice: the action selector and the server-side list parameters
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
        /// Parameters of the report procedures (the reports shown through ReportViewerController) and of the certificate template layouts the viewer and the
        /// designer (CertificateDesignerController) read and save, that the paging set does not hold.
        /// </summary>
        public static class Report
        {
            /// <summary>The signed-in user, from UserContextData (never the request).</summary>
            public const string UserId = "@UserId";

            /// <summary>The role of the signed-in user, from UserContextData (never the request).</summary>
            public const string RoleId = "@RoleId";

            /// <summary>The Parish menu feature whose right is checked (Parish.usp_ModuleRight_GetAccess; ParishFeature).</summary>
            public const string FeatureId = "@FeatureId";

            /// <summary>The parish of the signed-in user, from UserContextData (never the request): the scope of the Parish procedures.</summary>
            public const string ParishId = "@ParishId";

            /// <summary>The identifier of the record a report prints (the register entry of a sacrament certificate).</summary>
            public const string Id = "@Id";

            /// <summary>The sacrament of a certificate template (tinyint: 1 Baptism, 2 First Holy Communion, 3 Confirmation, 4 Matrimony; Parish.CertificateTemplate.SacramentType).</summary>
            public const string SacramentType = "@SacramentType";

            /// <summary>The code of a parish certificate template (varchar(30), "Custom" + Id; the report URL's "template" parameter).</summary>
            public const string Code = "@Code";

            /// <summary>The DevExpress layout (REPX XML) of a parish certificate template (varbinary(max)).</summary>
            public const string Layout = "@Layout";

            /// <summary>The signed-in user who saves a layout, from UserContextData (never the request).</summary>
            public const string UpdatedBy = "@UpdatedBy";

            /// <summary>The single-use view ticket of a certificate a member views once (uniqueidentifier; the report URL's "ticket" parameter).</summary>
            public const string TicketId = "@TicketId";

            /// <summary>The kind of certificate the report URL names (tinyint: 1 Baptism, 2 First Holy Communion, 3 Confirmation, 4 Matrimony); a ticket of another kind is refused.</summary>
            public const string Kind = "@Kind";

            /// <summary>The signed-in user's diocese (UserContextData.DioceseId): the diocese access check and the diocese certificate templates (a diocese token has no parish).</summary>
            public const string DioceseId = "@DioceseId";
        }
    }
}
