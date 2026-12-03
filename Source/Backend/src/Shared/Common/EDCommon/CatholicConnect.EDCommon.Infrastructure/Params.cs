namespace CatholicConnect.EDCommon.Infrastructure
{
    /// <summary>
    /// SQL parameter names of the EDCommon library, used by the SQL texts (QueryText.cs) and the stored procedures
    /// (StoredProcedure.cs). Only parameter names live here: no SQL text, no procedure names.
    /// The names are grouped in nested static classes, the way the message catalog groups its texts:
    /// - Common: the parameters every procedure of the library can take (ActionId and the paging parameters), and any parameter that two or more
    ///   features of the library use. Use it as Params.Common.ActionId.
    /// - One class per feature of the library, named after the feature, that holds the parameters only that feature's procedures take.
    ///   Add a class when a feature is added.
    /// Rules:
    /// - The value is the parameter name exactly as it is written in SQL Server, with the leading @.
    /// - One constant per parameter, named after it without the @ (for example Id, Status, PageNumber).
    /// - A parameter is declared once: in Common when two or more features use it, otherwise in the class of its feature.
    /// - ActionId is the first parameter of every procedure that serves more than one action; its value is always a DefaultNumber
    ///   member (CatholicConnect.Unified.Enums), never a literal number.
    /// </summary>
    public static class Params
    {
        /// <summary>
        /// Parameters shared by every feature of the EDCommon library: the action selector and the server-side list parameters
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

            /// <summary>The organisation the call is about (dbo.Organizations.OrganizationId), named by the request or by the saved user's organisation.</summary>
            public const string OrganizationId = "@OrganizationId";

            /// <summary>The signed-in user (UserContextData.UserId), stored as UpdatedBy of the flag.</summary>
            public const string UserId = "@UserId";
        }

        /// <summary>
        /// Parameters of the CFR sync procedure (dbo.usp_CfrSync_Manage) that no other feature uses; the organisation is Params.Common.OrganizationId.
        /// </summary>
        public static class CfrSync
        {
            /// <summary>Whether Enable CFR is on.</summary>
            public const string IsEnabled = "@IsEnabled";

            /// <summary>The one user a push is about (ActionId 3), or NULL.</summary>
            public const string TargetUserId = "@TargetUserId";

            /// <summary>1 to return only the primary administrator (ActionId 3).</summary>
            public const string PrimaryOnly = "@PrimaryOnly";

            /// <summary>The most users one push returns (ActionId 3).</summary>
            public const string BatchSize = "@BatchSize";

            /// <summary>The identifier of a sync run.</summary>
            public const string RunId = "@RunId";

            /// <summary>The kind of an audit row: Organization or User.</summary>
            public const string EntityType = "@EntityType";

            /// <summary>The identifier of the pushed row.</summary>
            public const string Identifier = "@Identifier";

            /// <summary>The name shown for the audit row.</summary>
            public const string DisplayName = "@DisplayName";

            /// <summary>Whether CFR.Sync accepted the push.</summary>
            public const string Success = "@Success";

            /// <summary>The outcome CFR.Sync reported.</summary>
            public const string Outcome = "@Outcome";

            /// <summary>The reason of a failed push.</summary>
            public const string ErrorMessage = "@ErrorMessage";

            /// <summary>The status tab of the list (ActionId 5): 1 Success, 2 Failed, 3 Yet To Sync, NULL for every row.</summary>
            public const string StatusFilter = "@StatusFilter";

            /// <summary>The CFR product of an audit row (ActionId 4): 1 Event, 2 Donor (script Optionccom_ed/079).</summary>
            public const string ProductId = "@ProductId";
        }

        /// <summary>
        /// Parameters of dbo.usp_UserLastApp_Manage that no other procedure of the library uses.
        /// </summary>
        public static class UserLastApp
        {
            /// <summary>The app: 1 Event, 2 Donor.</summary>
            public const string AppId = "@AppId";
        }

        /// <summary>
        /// Parameters of dbo.usp_CfrLaunchTransfer_Manage.
        /// </summary>
        public static class CfrLaunchTransfer
        {
            /// <summary>The e-mail address CFR proved.</summary>
            public const string Email = "@Email";

            /// <summary>The identifier of the person in CFR.</summary>
            public const string CfrUserId = "@CfrUserId";

            /// <summary>The CFR user token the App Switcher widget needs.</summary>
            public const string CfrLaunchToken = "@CfrLaunchToken";

            /// <summary>The identifier of the product in CFR.</summary>
            public const string CfrProductId = "@CfrProductId";

            /// <summary>The hand-over token.</summary>
            public const string TransferToken = "@TransferToken";
        }
    }
}
