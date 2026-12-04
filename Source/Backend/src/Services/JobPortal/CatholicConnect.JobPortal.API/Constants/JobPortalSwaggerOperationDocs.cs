namespace CatholicConnect.JobPortal.API.Constants
{
    /// <summary>
    /// Swagger text of the JobPortal microservice, grouped per feature. The controller description is used in [SwaggerTag(...)] on the controller; the operation
    /// summary and description pair in [SwaggerOperation(...)] on every action (rule 0.22).
    /// </summary>
    public static class JobPortalSwaggerOperationDocs
    {
        /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
        public const string JobPortalControllerDescription = "Endpoints for JobPortal operations.";

        /// <summary>
        /// Swagger text of AuthenticationController.
        /// </summary>
        public static class Authentication
        {
            /// <summary>Text shown under the controller name.</summary>
            public const string ControllerDescription = "Sign-in to Job Portal from the CFR app hub, the signed-in account and the switch between the accounts of one e-mail.";

            /// <summary>Summary of AuthenticateLaunch.</summary>
            public const string AuthenticateLaunchSummary = "Sign in from CFR";

            /// <summary>Description of AuthenticateLaunch.</summary>
            public const string AuthenticateLaunchDescription = "Exchanges a one-time CFR launch code for the person's e-mail and signs them in when the e-mail belongs to an account of Catholic Connect.";

            /// <summary>Summary of GetSession.</summary>
            public const string GetSessionSummary = "Signed-in account";

            /// <summary>Description of GetSession.</summary>
            public const string GetSessionDescription = "Returns the signed-in account with its role and place, as the database holds them now.";

            /// <summary>Summary of GetAccounts.</summary>
            public const string GetAccountsSummary = "Accounts of my e-mail";

            /// <summary>Description of GetAccounts.</summary>
            public const string GetAccountsDescription = "Returns every active account of the signed-in person's e-mail, for Choose Your Account.";

            /// <summary>Summary of ChooseAccount.</summary>
            public const string ChooseAccountSummary = "Switch account";

            /// <summary>Description of ChooseAccount.</summary>
            public const string ChooseAccountDescription = "Issues a token for another account of the signed-in person's e-mail.";
        }
    }
}
