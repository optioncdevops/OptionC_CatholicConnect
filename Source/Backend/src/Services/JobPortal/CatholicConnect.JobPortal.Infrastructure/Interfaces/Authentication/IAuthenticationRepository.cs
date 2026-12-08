namespace CatholicConnect.JobPortal.Infrastructure.Interfaces.Authentication
{
    /// <summary>
    /// Data access of the Job Portal sign-in: the organization users of the Donor and Event database (read only), JobPortal.usp_Account_Manage (script 674), and the
    /// password sign-in and reset procedures (scripts 699, 700).
    /// </summary>
    public interface IAuthenticationRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the organization users of an e-mail from the Donor and Event database (optionccom_ed), read only.
        /// </summary>
        /// <param name="email">The e-mail CFR proved.</param>
        /// <returns>The organization users of the e-mail; empty when there is none.</returns>
        Task<List<OrganizationUserResult>> GetOrganizationUsersAsync(string email);

        /// <summary>
        /// Reads one active Job Portal account (ActionId 2).
        /// </summary>
        /// <param name="accountId">The Job Portal account id.</param>
        /// <returns>The account, or null when it does not exist or is inactive.</returns>
        Task<AccountResult?> GetAccountByIdAsync(int accountId);

        /// <summary>
        /// Reads the active accounts that share the e-mail of an active account (ActionId 3).
        /// </summary>
        /// <param name="accountId">The Job Portal account id whose e-mail is used.</param>
        /// <returns>The accounts of the e-mail, Poster roles first; empty when the account is inactive or unknown.</returns>
        Task<List<AccountResult>> GetAccountsSharingEmailAsync(int accountId);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Inserts or refreshes every account of an e-mail and returns the active ones (ActionId 1).
        /// </summary>
        /// <param name="email">The e-mail CFR proved.</param>
        /// <param name="organizationUsersJson">The organization users of the e-mail as a JSON array.</param>
        /// <returns>The active accounts of the e-mail, Poster roles first; empty when the e-mail has no account in our system.</returns>
        Task<List<AccountResult>> SyncAccountsAsync(string email, string organizationUsersJson);

        /// <summary>
        /// Checks a password for an e-mail and counts a failure toward the lockout (JobPortal.usp_Authentication_SignIn, script 699).
        /// </summary>
        /// <param name="input">The e-mail (trimmed) and the password as typed.</param>
        /// <returns>The outcome (a PasswordSignInOutcome value: 1 matched, 0 refused, -1 the e-mail is locked) and, when it matched, the dbo.UserDetails id.</returns>
        Task<PasswordCheckResult> CheckPasswordAsync(PasswordSignInDTO input);

        /// <summary>
        /// Inserts or refreshes the one account of a dbo.UserDetails user whose password matched, and starts its session (JobPortal.usp_Account_PasswordSignIn,
        /// script 702). The other accounts of the e-mail are neither returned nor switched off.
        /// </summary>
        /// <param name="userId">The dbo.UserDetails id the password check answered.</param>
        /// <returns>The account, or null when the user may not sign in.</returns>
        Task<AccountResult?> SyncPasswordAccountAsync(int userId);

        /// <summary>
        /// Creates a reset token for an e-mail (JobPortal.usp_PasswordReset_Manage ActionId 1).
        /// </summary>
        /// <param name="email">The e-mail address, trimmed.</param>
        /// <param name="tokenHash">The SHA-256 hash of the new token as lower-case hexadecimal.</param>
        /// <returns>The user the mail is for, or null when there is no live user or its request limit is reached.</returns>
        Task<PasswordResetUserResult?> CreateResetTokenAsync(string email, string tokenHash);

        /// <summary>
        /// Replaces the password of the user of a reset token and consumes the token (JobPortal.usp_PasswordReset_Manage ActionId 2).
        /// </summary>
        /// <param name="tokenHash">The SHA-256 hash of the token as lower-case hexadecimal.</param>
        /// <param name="newPassword">The new password; the procedure encrypts it.</param>
        /// <returns>1 when the password was replaced, 0 when the token is unknown, used or expired.</returns>
        Task<int> ResetPasswordAsync(string tokenHash, string newPassword);

        #endregion POST Methods
    }
}
