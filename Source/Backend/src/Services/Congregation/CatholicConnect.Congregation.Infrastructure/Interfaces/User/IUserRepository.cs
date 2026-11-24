namespace CatholicConnect.Congregation.Infrastructure.Interfaces.User
{
    /// <summary>
    /// Data access of the accounts a Provincial manages (dbo.usp_CongregationUser_Manage): the scope (congregation, province) and the managed role (Local Superior) come from the
    /// token and the server, never from the request.
    /// </summary>
    public interface IUserRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the accounts in the Provincial's scope.
        /// </summary>
        /// <param name="query">The paging, search, sort, role and status values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<UserResult>> GetUserListAsync(UserQueryDTO query);

        /// <summary>
        /// Reads one account in the Provincial's scope.
        /// </summary>
        /// <param name="id">The account identifier.</param>
        /// <returns>The account, or null when it is not in scope.</returns>
        Task<UserResult?> GetUserByIdAsync(int id);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Creates a Local Superior account with a random password and stores the hash of its invite token.
        /// </summary>
        /// <param name="input">The names, e-mail and house.</param>
        /// <param name="password">The random starting password (nobody knows it).</param>
        /// <param name="tokenHash">The SHA-256 hash of the invite token.</param>
        /// <returns>The new account id, or a negative CongregationUserOutcome.</returns>
        Task<int> AddUserAsync(UserBaseDTO input, string password, string tokenHash);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a Local Superior account in the Provincial's scope.
        /// </summary>
        /// <param name="input">The account and its new values.</param>
        /// <returns>A CongregationUserOutcome.</returns>
        Task<int> UpdateUserAsync(UserDTO input);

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
