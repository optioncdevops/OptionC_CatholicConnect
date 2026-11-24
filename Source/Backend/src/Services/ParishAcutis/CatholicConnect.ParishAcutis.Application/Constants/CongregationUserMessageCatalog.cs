namespace CatholicConnect.ParishAcutis.Application.Constants
{
    /// <summary>
    /// The user-facing messages of the Users tab of the Acutis congregation form (the portal accounts of a congregation, Religious Congregations RC6). Title Case, ending with a period.
    /// </summary>
    public static class CongregationUserMessages
    {
        /// <summary>Another account uses the e-mail.</summary>
        public const string EmailExists = "An Account With This Email Already Exists.";

        /// <summary>The province is missing (the congregation has provinces) or not of the congregation.</summary>
        public const string ProvinceInvalid = "Select A Province Of This Congregation.";

        /// <summary>An account was deactivated.</summary>
        public const string UserDeactivated = "User Deactivated Successfully.";

        /// <summary>The congregation of the request is missing.</summary>
        public const string CongregationRequired = "Congregation Is Required.";

        /// <summary>The account identifier is missing.</summary>
        public const string UserIdRequired = "User Is Required.";

        /// <summary>The province is not a positive id.</summary>
        public const string ProvinceIdInvalid = "The Province Is Not Valid.";

        /// <summary>The role filter is not 1 or 2.</summary>
        public const string RoleInvalid = "Role Must Be Provincial Or Local Superior.";

        /// <summary>The starting password breaks the length rule.</summary>
        public const string PasswordTooShort = "Password Must Be At Least 8 Characters.";

        /// <summary>The starting password breaks the strength rule.</summary>
        public const string PasswordWeak = "Password Must Contain An Upper-Case Letter, A Lower-Case Letter, A Digit And A Special Character.";

        /// <summary>The two typed passwords differ.</summary>
        public const string PasswordsDoNotMatch = "Password And Confirm Password Do Not Match.";
    }

    /// <summary>
    /// The log templates of the Users tab of the Acutis congregation form (named placeholders; AppLogger).
    /// </summary>
    public static class CongregationUserLogMessages
    {
        /// <summary>The list could not be read.</summary>
        public const string GetUsersFailed = "Error while reading the portal accounts of congregation {CongregationId}";

        /// <summary>The add failed with an exception.</summary>
        public const string SaveUserFailed = "Error while adding a Provincial to congregation {CongregationId} by user {UserId}";

        /// <summary>The update failed with an exception.</summary>
        public const string UpdateUserFailed = "Error while updating the portal account {Id} by user {UserId}";

        /// <summary>The deactivation failed with an exception.</summary>
        public const string DeactivateUserFailed = "Error while deactivating the portal account {Id} by user {UserId}";

        /// <summary>The password reset failed with an exception.</summary>
        public const string ResetUserPasswordFailed = "Error while setting a new password of the portal account {Id} by user {UserId}";
    }
}
