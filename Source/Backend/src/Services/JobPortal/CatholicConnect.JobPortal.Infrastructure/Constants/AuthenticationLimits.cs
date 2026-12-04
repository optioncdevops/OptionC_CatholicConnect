namespace CatholicConnect.JobPortal.Infrastructure.Constants
{
    /// <summary>
    /// Field limits of the Job Portal sign-in, shared by the validators and the service (rule 0.20).
    /// </summary>
    public static class AuthenticationLimits
    {
        /// <summary>The longest CFR launch code accepted (the same limit as the Diocese, Donor and Event launch).</summary>
        public const int LaunchCodeMaxLength = 200;

        /// <summary>The longest e-mail matched against the accounts (JobPortal.Account.Email, dbo.UserDetails.Email).</summary>
        public const int EmailMaxLength = 255;
    }
}
