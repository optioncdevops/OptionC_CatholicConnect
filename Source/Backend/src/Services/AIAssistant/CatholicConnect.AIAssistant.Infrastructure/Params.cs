namespace CatholicConnect.AIAssistant.Infrastructure
{
    /// <summary>
    /// SQL parameter names of the AIAssistant microservice, used by the SQL texts (QueryText.cs) and the stored procedures
    /// (StoredProcedure.cs). Only parameter names live here: no SQL text, no procedure names.
    /// The names are grouped in nested static classes, the way the message catalog groups its texts:
    /// - Common: the parameters every procedure of every controller of this service can take (ActionId and the paging parameters), and any
    ///   parameter that two or more controllers of this service use. Use it as Params.Common.ActionId.
    /// - One class per API controller, named like the controller without the Controller suffix (AICustomer for AICustomerController), that holds the
    ///   parameters only that controller's procedures take. Use it as Params.AICustomer.Id. Add a class when a controller is added.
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
    /// parameters.Add(Params.AICustomer.Id, id, DbType.Int32);
    /// </code>
    /// </example>
    public static class Params
    {
        /// <summary>
        /// Parameters shared by every controller of the AIAssistant microservice: the action selector and the server-side list parameters
        /// (the fields of PagedQueryDTO), the user identifier and the parish filter that two procedures take.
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

            /// <summary>A user: the staff user whose right is checked, or the user allowed or stopped on an AI Customer.</summary>
            public const string UserId = "@UserId";

            /// <summary>A parish: the parish of a parish account, or the parish a user list is limited to.</summary>
            public const string ParishId = "@ParishId";
        }

        /// <summary>
        /// Parameters of the AICustomerController procedure (AIAssistant.usp_TenantAccount_Manage) that no other controller uses.
        /// </summary>
        public static class AICustomer
        {
            /// <summary>The account identifier.</summary>
            public const string Id = "@Id";

            /// <summary>1 diocese account, 2 parish account (also a list filter).</summary>
            public const string TenantType = "@TenantType";

            /// <summary>The diocese (also a list filter).</summary>
            public const string DioceseId = "@DioceseId";

            /// <summary>The switch of the account (also a list filter).</summary>
            public const string IsEnabled = "@IsEnabled";

            /// <summary>Whether a diocese account also serves the parishes of the diocese that have no account of their own.</summary>
            public const string ApplyToChildParishes = "@ApplyToChildParishes";

            /// <summary>The default language: en, es or auto.</summary>
            public const string DefaultLanguage = "@DefaultLanguage";

            /// <summary>The name the assistant shows.</summary>
            public const string AssistantName = "@AssistantName";

            /// <summary>The greeting text.</summary>
            public const string Greeting = "@Greeting";

            /// <summary>The tone of the answers.</summary>
            public const string Tone = "@Tone";

            /// <summary>The "contact OptionC" text in English.</summary>
            public const string SupportContactTextEn = "@SupportContactTextEn";

            /// <summary>The "contact OptionC" text in Spanish.</summary>
            public const string SupportContactTextEs = "@SupportContactTextEs";

            /// <summary>1 platform key, 2 client key.</summary>
            public const string KeyMode = "@KeyMode";

            /// <summary>The platform key the account uses.</summary>
            public const string PlatformCredentialId = "@PlatformCredentialId";

            /// <summary>Whether the platform key is used when the client key fails.</summary>
            public const string FallbackToPlatform = "@FallbackToPlatform";

            /// <summary>Whether every user of the scope may use the assistant.</summary>
            public const string AllowAllUsers = "@AllowAllUsers";

            /// <summary>The data policy version the customer accepted.</summary>
            public const string DataPolicyVersion = "@DataPolicyVersion";

            /// <summary>The provider named in the consent.</summary>
            public const string ConsentProviderId = "@ConsentProviderId";

            /// <summary>Who accepted the data policy.</summary>
            public const string AcceptedByName = "@AcceptedByName";

            /// <summary>The date it was accepted.</summary>
            public const string AcceptedOn = "@AcceptedOn";

            /// <summary>The reference of the written consent.</summary>
            public const string ConsentReference = "@ConsentReference";

            /// <summary>The list filter by status: 1 Active, 2 Warning, 3 Blocked, 4 Disabled.</summary>
            public const string StatusFilter = "@StatusFilter";

            /// <summary>The signed-in user who adds the account.</summary>
            public const string CreatedBy = "@CreatedBy";

            /// <summary>The signed-in user who updates the account.</summary>
            public const string UpdatedBy = "@UpdatedBy";
        }

        /// <summary>
        /// Parameters of the AICustomerUserController procedure (AIAssistant.usp_TenantUser_Manage) that no other controller uses.
        /// </summary>
        public static class AICustomerUser
        {
            /// <summary>The AI Customer account whose users are managed.</summary>
            public const string AccountId = "@AccountId";

            /// <summary>1 allow the user, 0 stop the user.</summary>
            public const string IsAllowed = "@IsAllowed";

            /// <summary>The language the user chats in: en, es or NULL.</summary>
            public const string Language = "@Language";

            /// <summary>The comma separated ids of the users the allowed set is replaced with.</summary>
            public const string UserIds = "@UserIds";

            /// <summary>The list filter: only the allowed users.</summary>
            public const string OnlyAllowed = "@OnlyAllowed";

            /// <summary>The signed-in user who allows a user.</summary>
            public const string GrantedBy = "@GrantedBy";

            /// <summary>The signed-in user who stops a user.</summary>
            public const string RevokedBy = "@RevokedBy";
        }

        /// <summary>
        /// Parameters of the staff right check (AIAssistant.usp_StaffAccess_Check) that no controller uses.
        /// </summary>
        public static class StaffAccess
        {
            /// <summary>The menu feature (ParishAcutis.ModuleFeature.Id) whose right is read.</summary>
            public const string FeatureId = "@FeatureId";
        }
    }
}
