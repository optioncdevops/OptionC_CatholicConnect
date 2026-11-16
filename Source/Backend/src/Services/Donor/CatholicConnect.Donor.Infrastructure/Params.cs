namespace CatholicConnect.Donor.Infrastructure
{
    /// <summary>
    /// SQL parameter names of the Donor microservice, used by the SQL texts (QueryText.cs) and the stored procedures
    /// (StoredProcedure.cs). Only parameter names live here: no SQL text, no procedure names.
    /// The names are grouped in nested static classes, the way the message catalog groups its texts:
    /// - Common: the parameters every procedure of every controller of this service can take (ActionId and the paging parameters), and any
    ///   parameter that two or more controllers of this service use. Use it as Params.Common.ActionId.
    /// - One class per API controller, named like the controller without the Controller suffix (Donor for DonorController), that holds the
    ///   parameters only that controller's procedures take. Use it as Params.Donor.Id. Add a class when a controller is added.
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
    /// parameters.Add(Params.Donor.Id, id, DbType.Int32);
    /// </code>
    /// </example>
    public static class Params
    {
        /// <summary>
        /// Parameters shared by every controller of the Donor microservice: the action selector, the server-side list parameters
        /// (the fields of PagedQueryDTO), and the e-mail, password and organisation that the Authentication and Registration procedures both take.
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

            /// <summary>The e-mail address of an account (varchar(50)).</summary>
            public const string Email = "@Email";

            /// <summary>The password typed by the user (nvarchar(50)); encrypted and compared in SQL Server, never stored as given.</summary>
            public const string Password = "@Password";

            /// <summary>The organisation (dbo.Organizations.OrganizationId).</summary>
            public const string OrgId = "@OrgId";
        }

        /// <summary>
        /// Parameters of the AuthenticationController procedures (Donor.usp_Authentication_GetUser, _GetAccess, _ChangePassword and
        /// Donor.usp_PasswordReset_Manage) that no other controller uses.
        /// </summary>
        public static class Authentication
        {
            /// <summary>The account (dbo.UserDetails.UserId).</summary>
            public const string UserId = "@UserId";

            /// <summary>The role: 1 SuperAdmin, 2 Admin, 3 Donor.</summary>
            public const string RoleId = "@RoleId";

            /// <summary>The current password of a password change.</summary>
            public const string CurrentPassword = "@CurrentPassword";

            /// <summary>The new password of a password change or reset.</summary>
            public const string NewPassword = "@NewPassword";

            /// <summary>The SHA-256 of a reset token as lower-case hexadecimal (char(64)).</summary>
            public const string TokenHash = "@TokenHash";

            /// <summary>Minutes a reset token stays valid (PasswordResetLimits.ExpiryMinutes).</summary>
            public const string ExpiryMinutes = "@ExpiryMinutes";

            /// <summary>The most reset requests in the window (PasswordResetLimits.MaxRequests).</summary>
            public const string MaxRequests = "@MaxRequests";

            /// <summary>The window of the reset rate limit in minutes (PasswordResetLimits.WindowMinutes).</summary>
            public const string WindowMinutes = "@WindowMinutes";
        }

        /// <summary>
        /// Parameters of the RegistrationController procedure (Donor.usp_Registration_Manage) that no other controller uses.
        /// </summary>
        public static class Registration
        {
            /// <summary>The first name of a new account (varchar(50)).</summary>
            public const string FirstName = "@FirstName";

            /// <summary>The last name of a new account (varchar(50)).</summary>
            public const string LastName = "@LastName";
        }

        /// <summary>
        /// Parameters of the DonorController procedures that no other controller uses; constants are added per feature.
        /// </summary>
        public static class Donor
        {
        }
    }
}
