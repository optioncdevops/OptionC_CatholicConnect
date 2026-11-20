namespace CatholicConnect.Diocese.Infrastructure.Interfaces.CongregationPortal
{
    /// <summary>
    /// Data access of the sign-in, profile, password change and forgot / reset password of the Congregation portal (dbo.usp_CongregationAuthentication_Manage,
    /// dbo.usp_CongregationPasswordReset_Manage). Passwords are compared and encrypted in SQL Server.
    /// </summary>
    public interface ICongregationAuthenticationRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads a congregation account by its e-mail with the outcome of the password check.
        /// </summary>
        /// <param name="email">The e-mail typed on the sign-in form.</param>
        /// <param name="password">The password typed on the sign-in form.</param>
        /// <returns>The account, or null when no congregation account has the e-mail.</returns>
        Task<CongregationCredentialResult?> GetAccountByEmailAsync(string email, string password);

        /// <summary>
        /// Reads a congregation account by its identifier (no password check).
        /// </summary>
        /// <param name="userId">The account identifier.</param>
        /// <returns>The account, or null when it is not a congregation account.</returns>
        Task<CongregationCredentialResult?> GetAccountByIdAsync(int userId);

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
        Task<CongregationResetUserResult?> CreateResetTokenAsync(string email, string tokenHash);

        /// <summary>
        /// Consumes a reset or invite token and sets the new password in one transaction.
        /// </summary>
        /// <param name="tokenHash">The SHA-256 hash of the token.</param>
        /// <param name="newPassword">The new password.</param>
        /// <returns>1 reset, 0 the token is unknown, used or expired.</returns>
        Task<int> ResetPasswordAsync(string tokenHash, string newPassword);

        #endregion POST Methods
    }

    /// <summary>
    /// Data access of the read-only screens of the Congregation portal (dbo.usp_CongregationPortal_Manage): dashboard, presences and the house picker, always in the token's scope.
    /// </summary>
    public interface ICongregationPortalRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the dashboard counts in the token's scope.
        /// </summary>
        /// <returns>The counts.</returns>
        Task<PortalDashboardResult> GetDashboardAsync();

        /// <summary>
        /// Reads one page of the presences in the token's scope.
        /// </summary>
        /// <param name="query">The paging, search, sort and status values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<PortalPresenceListResult>> GetPresenceListAsync(PortalPresenceQueryDTO query);

        /// <summary>
        /// Reads one presence in the token's scope.
        /// </summary>
        /// <param name="id">The presence identifier.</param>
        /// <returns>The presence, or null when it is not in scope.</returns>
        Task<PortalPresenceResult?> GetPresenceByIdAsync(int id);

        /// <summary>
        /// Reads the house types, the houses in scope and the parishes of a presence's diocese.
        /// </summary>
        /// <param name="query">The optional presence and parish name prefix.</param>
        /// <returns>The three lists.</returns>
        Task<PortalHouseOptionsResult> GetHouseOptionsAsync(PortalHouseOptionQueryDTO query);

        #endregion GET Methods
    }

    /// <summary>
    /// Data access of the accounts a Provincial manages (dbo.usp_CongregationUser_Manage): the scope (congregation, province) and the managed role (Local Superior) come from the
    /// token and the server, never from the request.
    /// </summary>
    public interface IPortalUserRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the accounts in the Provincial's scope.
        /// </summary>
        /// <param name="query">The paging, search, sort, role and status values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<PortalUserResult>> GetUserListAsync(PortalUserQueryDTO query);

        /// <summary>
        /// Reads one account in the Provincial's scope.
        /// </summary>
        /// <param name="id">The account identifier.</param>
        /// <returns>The account, or null when it is not in scope.</returns>
        Task<PortalUserResult?> GetUserByIdAsync(int id);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Creates a Local Superior account with a random password and stores the hash of its invite token.
        /// </summary>
        /// <param name="input">The names, e-mail and house.</param>
        /// <param name="password">The random starting password (nobody knows it).</param>
        /// <param name="tokenHash">The SHA-256 hash of the invite token.</param>
        /// <returns>The new account id, or a negative CongregationUserOutcome.</returns>
        Task<int> AddUserAsync(PortalUserBaseDTO input, string password, string tokenHash);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a Local Superior account in the Provincial's scope.
        /// </summary>
        /// <param name="input">The account and its new values.</param>
        /// <returns>A CongregationUserOutcome.</returns>
        Task<int> UpdateUserAsync(PortalUserDTO input);

        /// <summary>
        /// Deactivates a Local Superior account in the Provincial's scope.
        /// </summary>
        /// <param name="id">The account identifier.</param>
        /// <returns>A CongregationUserOutcome.</returns>
        Task<int> DeactivateUserAsync(int id);

        /// <summary>
        /// Stores a new reset token for a Local Superior account in the Provincial's scope (the earlier unused tokens are spent).
        /// </summary>
        /// <param name="id">The account identifier.</param>
        /// <param name="tokenHash">The SHA-256 hash of the token.</param>
        /// <returns>A CongregationUserOutcome.</returns>
        Task<int> ResetUserPasswordAsync(int id, string tokenHash);

        #endregion PUT Methods
    }
}
