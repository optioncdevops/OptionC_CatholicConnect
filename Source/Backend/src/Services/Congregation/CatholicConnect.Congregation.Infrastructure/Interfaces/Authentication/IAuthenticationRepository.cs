namespace CatholicConnect.Congregation.Infrastructure.Interfaces.Authentication
{
    /// <summary>
    /// Data access of the sign-in, profile, password change and forgot / reset password of the Congregation portal (Congregation.usp_Authentication_Manage,
    /// Congregation.usp_PasswordReset_Manage). Passwords are compared and encrypted in SQL Server.
    /// </summary>
    public interface IAuthenticationRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads a congregation account by its e-mail with the outcome of the password check.
        /// </summary>
        /// <param name="email">The e-mail typed on the sign-in form.</param>
        /// <param name="password">The password typed on the sign-in form.</param>
        /// <returns>The account, or null when no congregation account has the e-mail.</returns>
        Task<AccountCredentialResult?> GetAccountByEmailAsync(string email, string password);

        /// <summary>
        /// Reads a congregation account by its identifier (no password check).
        /// </summary>
        /// <param name="userId">The account identifier.</param>
        /// <returns>The account, or null when it is not a congregation account.</returns>
        Task<AccountCredentialResult?> GetAccountByIdAsync(int userId);

        /// <summary>
        /// Reads the right of a portal role on a menu feature (the congregation's row, else the default row, else 0 Deny).
        /// </summary>
        /// <param name="congregationId">The congregation of the account.</param>
        /// <param name="portalRole">The portal role of the account (1 Provincial, 2 Local Superior).</param>
        /// <param name="featureId">The feature (CongregationFeature).</param>
        /// <returns>The access right: 1 Read/Write, 2 Read Only, 0 Deny.</returns>
        Task<int> GetAccessRightAsync(int congregationId, int portalRole, int featureId);

        /// <summary>
        /// Reads the menu of a portal role: the active features with Read/Write or Read Only, ordered for the sidebar.
        /// </summary>
        /// <param name="congregationId">The congregation of the account.</param>
        /// <param name="portalRole">The portal role of the account.</param>
        /// <returns>The menu entries.</returns>
        Task<List<MenuFeatureResult>> GetMenuAsync(int congregationId, int portalRole);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Writes the time of a successful sign-in.
        /// </summary>
        /// <param name="userId">The account identifier.</param>
        /// <returns>The number of rows changed.</returns>
        Task<int> RecordSignInAsync(int userId);

        /// <summary>
        /// Replaces the signed-in account's password when the current one is right.
        /// </summary>
        /// <param name="input">The current and the new password.</param>
        /// <returns>1 changed, 0 the current password is wrong.</returns>
        Task<int> ChangePasswordAsync(ChangePasswordDTO input);

        /// <summary>
        /// Stores the hash of a new reset token for the account of an e-mail when it may sign in and is under its request limit.
        /// </summary>
        /// <param name="email">The e-mail address.</param>
        /// <param name="tokenHash">The SHA-256 hash of the token.</param>
        /// <returns>The account to mail, or null.</returns>
        Task<ResetUserResult?> CreateResetTokenAsync(string email, string tokenHash);

        /// <summary>
        /// Consumes a reset or invite token and sets the new password in one transaction.
        /// </summary>
        /// <param name="tokenHash">The SHA-256 hash of the token.</param>
        /// <param name="newPassword">The new password.</param>
        /// <returns>1 reset, 0 the token is unknown, used or expired.</returns>
        Task<int> ResetPasswordAsync(string tokenHash, string newPassword);

        #endregion POST Methods
    }
}
