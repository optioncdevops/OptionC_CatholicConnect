namespace CatholicConnect.Donor.Infrastructure
{
    /// <summary>
    /// Stored procedure names of the Donor microservice (SQL Server). A repository runs them through IDapperHandler with
    /// CommandType.StoredProcedure and the parameters named in Params.cs. Only procedure names live here.
    /// Rules:
    /// - The value is the schema-qualified procedure name. A procedure of this service is in the Donor schema (Donor.usp_{Feature}_Manage);
    ///   a procedure common to all services is in dbo (dbo.usp_{Feature}_{Purpose}). Never the sp_ prefix.
    /// - The read/write procedure of a feature is Donor.usp_{Feature}_Manage and takes @ActionId first (a DefaultNumber member); a procedure
    ///   for a distinct job is Donor.usp_{Feature}_{Purpose}.
    /// - One constant per procedure, named {Feature}Manage or {Feature}{Purpose} (for example DonorManage), with the feature's XML doc that lists the
    ///   ActionId values it handles.
    /// - The procedure itself is a numbered script in Source/Database/Optionccom_ed (the Donor database optionccom_ed).
    /// </summary>
    /// <example>
    /// <code>
    /// /// &lt;summary&gt;Donor operations selected by @ActionId (1 insert, 2 update, 3 delete, 4 get by id, 5 get list).&lt;/summary&gt;
    /// public const string DonorManage = "Donor.usp_Donor_Manage";
    /// // in the repository: await dapperHandler.QueryAsync&lt;DonorResult&gt;(StoredProcedure.DonorManage, parameters, CommandType.StoredProcedure);
    /// </code>
    /// </example>
    public static class StoredProcedure
    {
        /// <summary>One account with its held roles, the organisations to choose from and the menu of the active role, in four result sets (script 005).</summary>
        public const string AuthenticationGetUser = "Donor.usp_Authentication_GetUser";

        /// <summary>Whether the signed-in user still holds the role of the token in the organisation of the token with an active licence (script 005).</summary>
        public const string AuthenticationGetAccess = "Donor.usp_Authentication_GetAccess";

        /// <summary>Changes the signed-in user's password when the current one matches (script 005).</summary>
        public const string AuthenticationChangePassword = "Donor.usp_Authentication_ChangePassword";

        /// <summary>Forgot / reset password selected by @ActionId: 1 create a token, 2 read a token, 3 reset the password (script 004).</summary>
        public const string PasswordResetManage = "Donor.usp_PasswordReset_Manage";

        /// <summary>Public sign-up selected by @ActionId: 1 organisations open for sign-up, 2 check an e-mail, 3 sign up (script 005).</summary>
        public const string RegistrationManage = "Donor.usp_Registration_Manage";
    }
}
