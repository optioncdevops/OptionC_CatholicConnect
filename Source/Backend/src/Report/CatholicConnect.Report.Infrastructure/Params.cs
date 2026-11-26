namespace CatholicConnect.Report.Infrastructure
{
    /// <summary>
    /// SQL parameter names of the Report microservice, used by the stored procedures of the reports (StoredProcedure.cs). Only parameter names live here:
    /// no SQL text, no procedure names. The names are grouped in nested static classes, the way the message catalog groups its texts:
    /// - Common: the parameters every procedure of the service can take (ActionId and the paging parameters).
    /// - Report: the parameters of the ReportController's procedures, among them the scope parameters the engine adds to every report query.
    /// Rules:
    /// - The value is the parameter name exactly as it is written in SQL Server, with the leading @.
    /// - One constant per parameter, named after it without the @.
    /// - A report's own parameters are declared by its definition (ReportParameterResult.Name) and passed with the same name plus @.
    /// </summary>
    public static class Params
    {
        /// <summary>
        /// Parameters shared by every controller of the Report microservice: the action selector and the server-side list parameters (the fields of PagedQueryDTO).
        /// </summary>
        public static class Common
        {
            /// <summary>The action the stored procedure performs; pass a DefaultNumber member, for example (int)DefaultNumber.One.</summary>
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
        /// Parameters of the ReportController's procedures: the scope parameters, one per ReportScope value. The engine adds the one of the report's
        /// scope to every report query, with the value of the signed-in user's token.
        /// </summary>
        public static class Report
        {
            /// <summary>The diocese of the signed-in user (ReportScope.Diocese, DioceseId claim).</summary>
            public const string DioceseId = "@DioceseId";

            /// <summary>The parish of the signed-in user (ReportScope.Parish, ParishId claim).</summary>
            public const string ParishId = "@ParishId";

            /// <summary>The organisation of the signed-in user (ReportScope.Organization, OrganizationId claim).</summary>
            public const string OrganizationId = "@OrganizationId";

            /// <summary>The most rows the procedure may return (Report:MaxRows + 1, so the engine can tell that the limit was passed); the procedure applies TOP (@MaxRows).</summary>
            public const string MaxRows = "@MaxRows";
        }
    }
}
