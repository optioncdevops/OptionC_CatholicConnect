namespace CatholicConnect.Donor.API.Constants
{
    /// <summary>
    /// Swagger text of the Donor microservice, grouped per controller. The controller description is used in
    /// <c>[SwaggerTag(DonorSwaggerOperationDocs.{Feature}.ControllerDescription)]</c> on the controller; the operation summary and description
    /// are used in <c>[SwaggerOperation(Summary = DonorSwaggerOperationDocs.{Feature}.{Action}Summary, Description = DonorSwaggerOperationDocs.{Feature}.{Action}Description)]</c>
    /// on every action. Operation constants come in pairs per endpoint, named after the action: <c>{Action}Summary</c> (a few words) and
    /// <c>{Action}Description</c> (one sentence).
    /// </summary>
    public static class DonorSwaggerOperationDocs
    {
        /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
        public const string DonorControllerDescription = "Endpoints for Donor operations.";

        /// <summary>
        /// Swagger text of AuthenticationController.
        /// </summary>
        public static class Authentication
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "Sign-in of donor-app users: access token, organisation choice, role switch, session, password change and the forgot / reset password flow.";

            /// <summary>Summary of SignIn.</summary>
            public const string SignInSummary = "Sign in";

            /// <summary>Description of SignIn.</summary>
            public const string SignInDescription = "Checks the e-mail and password and returns the access token, the user, the roles and the menu, or the organisations an Admin must choose from.";

            /// <summary>Summary of SelectOrganization.</summary>
            public const string SelectOrganizationSummary = "Select organization";

            /// <summary>Description of SelectOrganization.</summary>
            public const string SelectOrganizationDescription = "Chooses the organisation an Admin works in and returns a new access token, the user, the roles and the menu.";

            /// <summary>Summary of SwitchRole.</summary>
            public const string SwitchRoleSummary = "Switch role";

            /// <summary>Description of SwitchRole.</summary>
            public const string SwitchRoleDescription = "Switches the signed-in user to another role the user holds and returns a new access token and the menu of that role.";

            /// <summary>Summary of GetSession.</summary>
            public const string GetSessionSummary = "Get session";

            /// <summary>Description of GetSession.</summary>
            public const string GetSessionDescription = "Returns the signed-in user, the roles the user holds and the menu of the current role.";

            /// <summary>Summary of ChangePassword.</summary>
            public const string ChangePasswordSummary = "Change password";

            /// <summary>Description of ChangePassword.</summary>
            public const string ChangePasswordDescription = "Changes the signed-in user's password after checking the current password.";

            /// <summary>Summary of ForgotPassword.</summary>
            public const string ForgotPasswordSummary = "Forgot password";

            /// <summary>Description of ForgotPassword.</summary>
            public const string ForgotPasswordDescription = "Sends a one-time password reset link to the e-mail of an account; the answer is the same whatever the e-mail.";

            /// <summary>Summary of ResetPassword.</summary>
            public const string ResetPasswordSummary = "Reset password";

            /// <summary>Description of ResetPassword.</summary>
            public const string ResetPasswordDescription = "Sets a new password with the one-time token of a reset link.";
        }

        /// <summary>
        /// Swagger text of RegistrationController.
        /// </summary>
        public static class Registration
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "Public sign-up of donors to an organisation: the organisations open for sign-up, the e-mail check and the sign-up.";

            /// <summary>Summary of GetOrganizations.</summary>
            public const string GetOrganizationsSummary = "Get organizations";

            /// <summary>Description of GetOrganizations.</summary>
            public const string GetOrganizationsDescription = "Returns the organisations with an active Donor licence that a donor can sign up to.";

            /// <summary>Summary of CheckEmail.</summary>
            public const string CheckEmailSummary = "Check email";

            /// <summary>Description of CheckEmail.</summary>
            public const string CheckEmailDescription = "Tells whether an e-mail is new, belongs to an existing account or is already a member of the organisation.";

            /// <summary>Summary of SignUp.</summary>
            public const string SignUpSummary = "Sign up";

            /// <summary>Description of SignUp.</summary>
            public const string SignUpDescription = "Creates a donor account in the organisation, or adds an existing account to it after checking its password; the role is always Donor.";
        }
    }
}
