namespace CatholicConnect.ParishAcutis.Infrastructure.Interfaces.CongregationUser
{
    /// <summary>
    /// Data access of the portal accounts of a congregation from the Acutis portal (dbo.usp_CongregationUser_Manage): the onboarding of Provincials and the management of every
    /// account of a congregation.
    /// </summary>
    public interface ICongregationUserRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the portal accounts of a congregation.
        /// </summary>
        /// <param name="query">The congregation, paging, search, sort, role and status values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<CongregationUserResult>> GetUserListAsync(CongregationUserQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Creates a Provincial of a congregation (or of one of its provinces).
        /// </summary>
        /// <param name="input">The congregation, names, e-mail, province and password.</param>
        /// <returns>The new account id, or a negative CongregationUserOutcome.</returns>
        Task<int> AddUserAsync(CongregationUserDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a portal account of a congregation.
        /// </summary>
        /// <param name="input">The account and its new values.</param>
        /// <returns>A CongregationUserOutcome.</returns>
        Task<int> UpdateUserAsync(CongregationUserUpdateDTO input);

        /// <summary>
        /// Deactivates a portal account of a congregation.
        /// </summary>
        /// <param name="input">The account and its congregation.</param>
        /// <returns>A CongregationUserOutcome.</returns>
        Task<int> DeactivateUserAsync(CongregationUserKeyDTO input);

        /// <summary>
        /// Sets a new password of a portal account of a congregation.
        /// </summary>
        /// <param name="input">The account, its congregation and the new password.</param>
        /// <returns>A CongregationUserOutcome.</returns>
        Task<int> ResetUserPasswordAsync(CongregationUserPasswordDTO input);

        #endregion PUT Methods
    }
}
