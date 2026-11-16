namespace CatholicConnect.Donor.Application.Constants
{
    /// <summary>
    /// Donor-specific status codes returned in ResultArgs.StatusCode, in addition to the shared ErrorCodes.
    /// </summary>
    public static class DonorErrorCodes
    {
    }

    /// <summary>
    /// Donor-specific user-facing messages returned in ResultArgs.StatusMessage, in addition to the shared ErrorMessages. Title Case (rule 0.27).
    /// </summary>
    public static class DonorMessages
    {
        /// <summary>Sign-in refused: the same text for an unknown e-mail and a wrong password, so an e-mail cannot be probed.</summary>
        public const string SignInFailed = "Invalid Email Or Password.";

        /// <summary>Sign-in succeeded.</summary>
        public const string SignedInSuccessfully = "Signed In Successfully.";

        /// <summary>Sign-in succeeded for an Admin of several organisations, who must choose one first.</summary>
        public const string ChooseOrganization = "Choose The Organization To Work With.";

        /// <summary>The account has every access switched off (the legacy text, in Title Case).</summary>
        public const string AccountDeactivated = "Your Account Has Been Deactivated, Please Contact Administrator.";

        /// <summary>The account has no organisation with an active Donor licence.</summary>
        public const string LicenceInactive = "Your Organization Does Not Have An Active Donor Licence, Please Contact Administrator.";

        /// <summary>The organisation was chosen.</summary>
        public const string OrganizationSelected = "Organization Selected Successfully.";

        /// <summary>The organisation asked for is not an active organisation where the user is Admin.</summary>
        public const string OrganizationNotAllowed = "You Are Not An Administrator Of This Organization.";

        /// <summary>The role asked for is not one the user holds.</summary>
        public const string RoleNotHeld = "You Do Not Hold This Role.";

        /// <summary>The role was changed.</summary>
        public const string RoleChanged = "Role Changed Successfully.";

        /// <summary>The current password given for a change is wrong.</summary>
        public const string CurrentPasswordIncorrect = "The Current Password Is Incorrect.";

        /// <summary>The password was changed.</summary>
        public const string PasswordChanged = "Password Changed Successfully.";

        /// <summary>The neutral answer of the forgot-password form, whatever the e-mail.</summary>
        public const string ForgotPasswordNeutral = "If The Email Belongs To An Account, A Password Reset Link Has Been Sent To It.";

        /// <summary>The reset link is unknown, used or expired.</summary>
        public const string ResetLinkInvalid = "This Password Reset Link Is Invalid Or Has Expired.";

        /// <summary>The password was reset.</summary>
        public const string PasswordResetSuccessful = "Password Reset Successfully.";

        /// <summary>A new account was created by the sign-up.</summary>
        public const string SignedUpSuccessfully = "Signed Up Successfully. Please Sign In.";

        /// <summary>An existing account joined the organisation.</summary>
        public const string JoinedSuccessfully = "You Have Joined The Organization. Please Sign In.";

        /// <summary>The account is already a member of the organisation.</summary>
        public const string AlreadyMember = "You Are Already A Member Of This Organization.";

        /// <summary>The existing account's password is wrong at sign-up.</summary>
        public const string ExistingAccountPasswordIncorrect = "An Account With This Email Exists. Enter Its Password To Join.";

        /// <summary>The organisation is not open for sign-up.</summary>
        public const string OrganizationNotOpen = "This Organization Is Not Open For Sign Up.";

        /// <summary>The account with this e-mail is deleted.</summary>
        public const string AccountUnavailable = "This Account Cannot Be Used, Please Contact Administrator.";

        /// <summary>The membership in the organisation was removed by the organisation.</summary>
        public const string MembershipRemoved = "Your Membership In This Organization Was Removed, Please Contact The Organization.";

        /// <summary>Validation: e-mail missing.</summary>
        public const string EmailRequired = "Email Is Required.";

        /// <summary>Validation: e-mail not valid.</summary>
        public const string EmailInvalid = "Enter A Valid Email Address.";

        /// <summary>Validation: e-mail too long.</summary>
        public const string EmailTooLong = "Email Must Be At Most 50 Characters.";

        /// <summary>Validation: password missing.</summary>
        public const string PasswordRequired = "Password Is Required.";

        /// <summary>Validation: password too long.</summary>
        public const string PasswordTooLong = "Password Must Be At Most 50 Characters.";

        /// <summary>Validation: current password missing.</summary>
        public const string CurrentPasswordRequired = "Current Password Is Required.";

        /// <summary>Validation: new password missing.</summary>
        public const string NewPasswordRequired = "New Password Is Required.";

        /// <summary>Validation: new password too short.</summary>
        public const string NewPasswordTooShort = "Password Must Be At Least 8 Characters.";

        /// <summary>Validation: new password does not follow the strength rule.</summary>
        public const string NewPasswordWeak = "Password Must Contain An Upper-Case Letter, A Lower-Case Letter, A Number And One Of !@#$%&.";

        /// <summary>Validation: role missing or not a Donor role.</summary>
        public const string RoleRequired = "Role Is Required.";

        /// <summary>Validation: organisation missing.</summary>
        public const string OrganizationRequired = "Organization Is Required.";

        /// <summary>Validation: reset token missing.</summary>
        public const string TokenRequired = "Reset Token Is Required.";

        /// <summary>Validation: reset token too long.</summary>
        public const string TokenTooLong = "Reset Token Is Too Long.";

        /// <summary>Validation: first name missing.</summary>
        public const string FirstNameRequired = "First Name Is Required.";

        /// <summary>Validation: first name too long.</summary>
        public const string FirstNameTooLong = "First Name Must Be At Most 50 Characters.";

        /// <summary>Validation: last name missing.</summary>
        public const string LastNameRequired = "Last Name Is Required.";

        /// <summary>Validation: last name too long.</summary>
        public const string LastNameTooLong = "Last Name Must Be At Most 50 Characters.";
    }

    /// <summary>
    /// Log templates written by the Donor service (named placeholders, used with AppLogger).
    /// </summary>
    public static class DonorLogMessages
    {
        /// <summary>The sign-in failed with an exception.</summary>
        public const string SignInFailed = "Donor sign-in failed.";

        /// <summary>The session could not be read.</summary>
        public const string GetSessionFailed = "Reading the Donor session of user {UserId} failed.";

        /// <summary>The organisation choice failed with an exception.</summary>
        public const string SelectOrganizationFailed = "Choosing organisation {OrganizationId} for user {UserId} failed.";

        /// <summary>The role switch failed with an exception.</summary>
        public const string SwitchRoleFailed = "Switching the role of user {UserId} failed.";

        /// <summary>The password change failed with an exception.</summary>
        public const string ChangePasswordFailed = "Changing the password of user {UserId} failed.";

        /// <summary>The access check failed with an exception.</summary>
        public const string AccessCheckFailed = "The Donor access check of user {UserId} failed.";

        /// <summary>A guarded action was refused.</summary>
        public const string AccessDenied = "Donor access denied: user {UserId}, role {RoleId}, organisation {OrganizationId}.";

        /// <summary>The forgot-password flow failed with an exception.</summary>
        public const string ForgotPasswordFailed = "The Donor forgot-password request failed.";

        /// <summary>The reset URL setting is empty, so no link can be built.</summary>
        public const string PasswordResetUrlMissing = "PasswordReset:ResetUrl is not configured; no reset link was built.";

        /// <summary>The reset mail was not sent (mail is off or not configured): the flow logs that it would send.</summary>
        public const string PasswordResetMailNotSent = "A password reset mail for user {UserId} would be sent, but mail is off.";

        /// <summary>Development only: the reset link, so the flow can be tried without mail.</summary>
        public const string PasswordResetLinkDevelopment = "Development only: password reset link for user {UserId}: {ResetLink}";

        /// <summary>The reset mail failed with an exception.</summary>
        public const string PasswordResetMailFailed = "Sending the password reset mail to user {UserId} failed.";

        /// <summary>A reset was refused (unknown, used or expired token).</summary>
        public const string ResetTokenRefused = "A Donor password reset was refused: the token is unknown, used or expired.";

        /// <summary>The reset failed with an exception.</summary>
        public const string ResetPasswordFailed = "The Donor password reset failed.";

        /// <summary>The organisation list of the sign-up failed with an exception.</summary>
        public const string GetOrganizationsFailed = "Reading the organisations open for sign-up failed.";

        /// <summary>The e-mail check of the sign-up failed with an exception.</summary>
        public const string CheckEmailFailed = "The sign-up e-mail check for organisation {OrganizationId} failed.";

        /// <summary>The sign-up failed with an exception.</summary>
        public const string SignUpFailed = "The sign-up to organisation {OrganizationId} failed.";

        /// <summary>A sign-up created or joined an account.</summary>
        public const string SignedUp = "Sign-up to organisation {OrganizationId} succeeded with outcome {Outcome}.";
    }
}
