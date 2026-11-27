namespace CatholicConnect.Congregation.Application.Contracts.User
{
    /// <summary>
    /// The accounts a Provincial manages in the Congregation portal: the Local Superiors of the houses in scope.
    /// </summary>
    public interface IUserService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the accounts in the Provincial's scope.
        /// </summary>
        /// <param name="query">The paging, search, sort, role and status values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetUserListAsync(UserQueryDTO query);

        /// <summary>
        /// Returns one account in the Provincial's scope.
        /// </summary>
        /// <param name="id">The account identifier.</param>
        /// <returns>ResultArgs containing the account.</returns>
        Task<ResultArgs> GetUserByIdAsync(int id);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Invites a Local Superior of a house: creates the account and mails the invite link.
        /// </summary>
        /// <param name="input">The names, e-mail and house.</param>
        /// <returns>ResultArgs with the new id.</returns>
        Task<ResultArgs> AddUserAsync(UserBaseDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a Local Superior.
        /// </summary>
        /// <param name="input">The account and its new values.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateUserAsync(UserDTO input);

        /// <summary>
        /// Deactivates a Local Superior.
        /// </summary>
        /// <param name="input">The account.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeactivateUserAsync(UserIdDTO input);

        /// <summary>
        /// Mails a new password reset link to a Local Superior.
        /// </summary>
        /// <param name="input">The account.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> ResetUserPasswordAsync(UserIdDTO input);

        #endregion PUT Methods
    }
}
