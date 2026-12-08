namespace CatholicConnect.Institution.Application.Constants
{
    /// <summary>
    /// Institution-specific status codes returned in ResultArgs.StatusCode, in addition to the shared ErrorCodes; none so far (every answer uses a shared code).
    /// </summary>
    public static class InstitutionErrorCodes
    {
    }

    /// <summary>
    /// The user-facing messages of the Institution portal (Institutions phase IN2): the texts the API answers in StatusMessage and the validator messages. Title Case, ending with
    /// a period (backend-api-standards 0.27).
    /// </summary>
    public static class InstitutionMessages
    {
        /// <summary>An unknown e-mail, an account without the portal flag or a wrong password: one neutral answer.</summary>
        public const string SignInFailed = "Invalid Email Or Password.";

        /// <summary>Sign-in succeeded (also SelectInstitution and the CFR launch).</summary>
        public const string SignedInSuccessfully = "Signed In Successfully.";

        /// <summary>The account holds several institutions: the answer carries the choice token and the list (IN19).</summary>
        public const string ChooseInstitution = "Choose Your Institution To Continue.";

        /// <summary>The account is disabled.</summary>
        public const string AccountDisabled = "Your Account Is Disabled. Contact Your Administrator.";

        /// <summary>The account is locked.</summary>
        public const string AccountLocked = "Your Account Is Locked. Contact Your Administrator.";

        /// <summary>The account holds no active row of an open institution (all closed, deleted or switched off, IN21).</summary>
        public const string NoInstitutionAccess = "You Do Not Have Access To Any Active Institution.";

        /// <summary>The institution asked for (SelectInstitution, a CFR launch) is not one the account may open.</summary>
        public const string InstitutionAccessDenied = "You Do Not Have Access To This Institution.";

        /// <summary>The account in the token no longer matches the database (role changed, access removed): sign in again.</summary>
        public const string SessionOutdated = "Your Access Has Changed. Please Sign In Again.";

        /// <summary>A portal action was called with the choice token, before an institution was chosen.</summary>
        public const string InstitutionNotChosen = "Choose Your Institution First.";

        /// <summary>Forgot password: the one answer to every request, whether or not the e-mail belongs to an account.</summary>
        public const string ForgotPasswordNeutral = "If The E-Mail Belongs To An Account, A Link To Set A New Password Has Been Sent.";

        /// <summary>Set password: the new password was saved.</summary>
        public const string PasswordSet = "Password Set Successfully. You Can Now Sign In.";

        /// <summary>Set password: the one refusal for an unknown, used or expired token.</summary>
        public const string SetPasswordLinkInvalid = "The Link Is Invalid Or Has Expired.";

        /// <summary>The password was changed.</summary>
        public const string PasswordChanged = "Password Changed Successfully.";

        /// <summary>The current password given for a change is wrong.</summary>
        public const string CurrentPasswordIncorrect = "The Current Password Is Incorrect.";

        /// <summary>The CFR launch code was refused by CFR.</summary>
        public const string LaunchFailed = "Sign In From CFR Failed. Open The App From CFR Again.";

        /// <summary>No Institution portal account has the e-mail CFR proved.</summary>
        public const string LaunchAccountNotFound = "No Institution Portal Account Matches Your CFR Email. Contact Your Administrator.";

        /// <summary>The role name of an Institution Admin (portal role 1).</summary>
        public const string AdminRoleName = "Institution Admin";

        /// <summary>The role name of a Staff member (portal role 2).</summary>
        public const string StaffRoleName = "Staff";

        /// <summary>Too many calls of an anonymous credential endpoint from one address (429).</summary>
        public const string TooManyRequests = "Too Many Requests. Please Wait A Minute And Try Again.";

        /// <summary>Validation: e-mail missing.</summary>
        public const string EmailRequired = "Email Is Required.";

        /// <summary>Validation: e-mail too long.</summary>
        public const string EmailTooLong = "Email Is Too Long.";

        /// <summary>Validation: e-mail not valid.</summary>
        public const string EmailInvalid = "Enter A Valid Email Address.";

        /// <summary>Validation: password missing.</summary>
        public const string PasswordRequired = "Password Is Required.";

        /// <summary>Validation: password too long.</summary>
        public const string PasswordTooLong = "Password Is Too Long.";

        /// <summary>Validation: current password missing.</summary>
        public const string CurrentPasswordRequired = "Current Password Is Required.";

        /// <summary>Validation: new password too short.</summary>
        public const string NewPasswordTooShort = "New Password Must Be At Least 8 Characters.";

        /// <summary>Validation: new password does not follow the pattern.</summary>
        public const string NewPasswordWeak = "New Password Must Contain An Upper-Case Letter, A Lower-Case Letter, A Digit And A Special Character.";

        /// <summary>Validation: confirmation differs from the new password.</summary>
        public const string PasswordsDoNotMatch = "New Password And Confirm Password Do Not Match.";

        /// <summary>Validation: the token of the link is missing.</summary>
        public const string TokenRequired = "The Link Token Is Required.";

        /// <summary>Validation: the token is longer than any real token.</summary>
        public const string TokenTooLong = "The Link Token Is Too Long.";

        /// <summary>Validation: the institution of SelectInstitution is missing or not a positive id.</summary>
        public const string InstitutionRequired = "Institution Is Required.";

        /// <summary>Validation: the launch code is missing.</summary>
        public const string LaunchCodeRequired = "Launch Code Is Required.";

        /// <summary>Validation: the launch code is too long.</summary>
        public const string LaunchCodeTooLong = "Launch Code Is Too Long.";

        /// <summary>Validation: the entity-type hint is too long.</summary>
        public const string LaunchEntityTypeTooLong = "Entity Type Is Too Long.";

        /// <summary>Validation: the entity id of the launch is not a positive id.</summary>
        public const string LaunchEntityIdInvalid = "The Institution Of The Launch Is Not Valid.";

        /// <summary>Validation: the first name is missing.</summary>
        public const string FirstNameRequired = "First Name Is Required.";

        /// <summary>Validation: the first name is too long.</summary>
        public const string FirstNameTooLong = "First Name Must Be At Most 100 Characters.";

        /// <summary>Validation: the last name is missing.</summary>
        public const string LastNameRequired = "Last Name Is Required.";

        /// <summary>Validation: the last name is too long.</summary>
        public const string LastNameTooLong = "Last Name Must Be At Most 100 Characters.";

        /// <summary>The text of the start-up failure when JWTSetting:Audience is not an institution audience.</summary>
        public const string JwtAudienceMissing = "The JWTSetting:Audience Setting Of The Institution API Must End With \".Institution\".";
    }

    /// <summary>
    /// Log templates written by the Institution service. Identifiers only: never a password, a token or an e-mail address.
    /// </summary>
    public static class InstitutionLogMessages
    {
        /// <summary>An exception while signing in.</summary>
        public const string SignInFailed = "Error while signing in to the Institution portal";

        /// <summary>An exception while starting the session of an account.</summary>
        public const string StartSessionFailed = "Error while starting the Institution portal session of user {UserId}";

        /// <summary>An exception while reading the session, the institutions or the menu.</summary>
        public const string GetSessionFailed = "Error while reading the Institution portal session of user {UserId}";

        /// <summary>An exception while checking an access right.</summary>
        public const string AccessCheckFailed = "Error while checking the Institution portal access of user {UserId}";

        /// <summary>A token whose role or institution no longer matches the account.</summary>
        public const string SessionOutdated = "The Institution portal token of user {UserId} no longer matches institution {InstitutionId}";

        /// <summary>A feature right refused an action.</summary>
        public const string FeatureDenied = "User {UserId} with role {PortalRole} was refused feature {FeatureId} (write {RequiresWrite})";

        /// <summary>An account asked for an institution it holds no active row for.</summary>
        public const string InstitutionDenied = "User {UserId} was refused institution {InstitutionId}";

        /// <summary>An exception while changing a password.</summary>
        public const string ChangePasswordFailed = "Error while changing the password of user {UserId}";

        /// <summary>An exception in the forgot-password flow.</summary>
        public const string ForgotPasswordFailed = "Error while creating an Institution portal password link";

        /// <summary>An exception while setting a password with a token.</summary>
        public const string SetPasswordFailed = "Error while setting an Institution portal password with a link token";

        /// <summary>A token was refused (unknown, used or expired).</summary>
        public const string SetPasswordTokenRefused = "An Institution portal link token was refused";

        /// <summary>InstitutionPortal:SetPasswordUrl is empty: no link can be built.</summary>
        public const string SetPasswordUrlMissing = "InstitutionPortal:SetPasswordUrl is empty: the password link of user {UserId} was not sent";

        /// <summary>The link mail was not sent (mail switched off or refused).</summary>
        public const string LinkMailNotSent = "The Institution portal password link of user {UserId} was not sent";

        /// <summary>Sending the link mail failed with an exception.</summary>
        public const string LinkMailFailed = "Sending the Institution portal password link of user {UserId} failed";

        /// <summary>An exception while reading or saving the profile.</summary>
        public const string ProfileFailed = "Error while reading or saving the Institution portal profile of user {UserId}";

        /// <summary>An exception during a CFR launch.</summary>
        public const string LaunchSignInFailed = "Error while signing in to the Institution portal from a CFR launch";

        /// <summary>A CFR launch was refused.</summary>
        public const string LaunchRefused = "A CFR launch of the Institution portal was refused with status {StatusCode}";
    }
}
