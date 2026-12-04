namespace CatholicConnect.JobPortal.Application.Constants
{
    /// <summary>
    /// JobPortal-specific status codes returned in ResultArgs.StatusCode, in addition to the shared ErrorCodes.
    /// </summary>
    public static class JobPortalErrorCodes
    {
    }

    /// <summary>
    /// JobPortal-specific user-facing messages returned in ResultArgs.StatusMessage, in addition to the shared ErrorMessages (sentence case, rule 0.27).
    /// </summary>
    public static class JobPortalMessages
    {
        /// <summary>Validation: the CFR launch code is missing.</summary>
        public const string LaunchCodeRequired = "Launch code is required.";

        /// <summary>Validation: the CFR launch code is longer than AuthenticationLimits.LaunchCodeMaxLength.</summary>
        public const string LaunchCodeTooLong = "Launch code must be at most 200 characters.";

        /// <summary>CFR refused the launch code (used, expired or unknown).</summary>
        public const string LaunchFailed = "Sign-in from CFR failed. Open Job Portal from CFR again.";

        /// <summary>The e-mail CFR proved has no account in our system (decision JP-D2).</summary>
        public const string LaunchNoAccount = "Job Portal is open only to people who have an account in Catholic Connect.";

        /// <summary>Signed in with the only account of the e-mail.</summary>
        public const string SignedInSuccessfully = "Signed in successfully.";

        /// <summary>Signed in with the first of several accounts: the person chooses one.</summary>
        public const string ChooseAccount = "Choose the account to use in Job Portal.";

        /// <summary>The person switched to another account of their e-mail.</summary>
        public const string AccountChanged = "Account changed successfully.";

        /// <summary>Validation: no account was chosen.</summary>
        public const string AccountIdRequired = "Account is required.";

        /// <summary>The chosen account is not one of the signed-in person's accounts, or is no longer active.</summary>
        public const string AccountNotFound = "Account not found.";

        /// <summary>The account of the token is no longer active (its source account was removed or deactivated).</summary>
        public const string AccountInactive = "Your account is no longer active. Open Job Portal from CFR again.";

        /// <summary>The session of the e-mail has ended (the last CFR launch plus the token lifetime): switching the account does not extend it.</summary>
        public const string SessionEnded = "Your Job Portal session has ended. Open Job Portal from CFR again.";

        /// <summary>The rate limit of the anonymous sign-in refused the call (429).</summary>
        public const string TooManyRequests = "Too many requests. Try again in a minute.";
    }

    /// <summary>
    /// Log templates written by the JobPortal service.
    /// </summary>
    public static class JobPortalLogMessages
    {
        /// <summary>A CFR launch signed a person in.</summary>
        public const string LaunchSignedIn = "Job Portal launch signed in account {AccountId} ({AccountCount} accounts for the e-mail).";

        /// <summary>A CFR launch was refused.</summary>
        public const string LaunchRefused = "Job Portal launch refused with status {StatusCode}.";

        /// <summary>A CFR launch failed with an exception.</summary>
        public const string LaunchSignInFailed = "Job Portal launch sign-in failed.";

        /// <summary>Reading the session failed with an exception.</summary>
        public const string GetSessionFailed = "Reading the Job Portal session of account {AccountId} failed.";

        /// <summary>Reading the accounts of the e-mail failed with an exception.</summary>
        public const string GetAccountsFailed = "Reading the Job Portal accounts of account {AccountId} failed.";

        /// <summary>Switching the account failed with an exception.</summary>
        public const string ChooseAccountFailed = "Switching Job Portal account {AccountId} to account {ChosenAccountId} failed.";
    }
}
