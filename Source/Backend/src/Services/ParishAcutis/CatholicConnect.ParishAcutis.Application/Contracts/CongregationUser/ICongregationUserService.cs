namespace CatholicConnect.ParishAcutis.Application.Contracts.CongregationUser
{
    /// <summary>
    /// The portal accounts of a congregation from the Acutis portal (the Users tab of the congregation form, feature 10): the onboarding of the first Provincial of a congregation
    /// or province, and the edit, deactivation and password reset of any account of the congregation.
    /// </summary>
    public interface ICongregationUserService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the portal accounts of a congregation.
        /// </summary>
        /// <param name="query">The congregation, paging, search, sort, role and status values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetUserListAsync(CongregationUserQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a Provincial of a congregation or province.
        /// </summary>
        /// <param name="input">The congregation, names, e-mail, province and password.</param>
        /// <returns>ResultArgs with the new id.</returns>
        Task<ResultArgs> AddUserAsync(CongregationUserDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a portal account of a congregation.
        /// </summary>
        /// <param name="input">The account and its new values.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateUserAsync(CongregationUserUpdateDTO input);

        /// <summary>
        /// Deactivates a portal account of a congregation.
        /// </summary>
        /// <param name="input">The account and its congregation.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeactivateUserAsync(CongregationUserKeyDTO input);

        /// <summary>
        /// Sets a new password of a portal account of a congregation.
        /// </summary>
        /// <param name="input">The account, its congregation and the new password.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> ResetUserPasswordAsync(CongregationUserPasswordDTO input);

        #endregion PUT Methods
    }
}
