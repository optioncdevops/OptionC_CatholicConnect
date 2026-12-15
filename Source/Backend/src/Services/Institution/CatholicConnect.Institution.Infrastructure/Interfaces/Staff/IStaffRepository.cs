namespace CatholicConnect.Institution.Infrastructure.Interfaces.Staff
{
    /// <summary>
    /// Data access of the Staff page of the Institution portal (decisions IN10, IN25, Institutions phase IN3) through Institution.usp_Staff_Manage (script 827). The institution
    /// and the caller always come from UserContextData; a write answers the procedure's Result (StaffOutcome, or a positive staff id / 1).
    /// </summary>
    public interface IStaffRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the institution's staff (ActionId 5).
        /// </summary>
        /// <param name="query">Paging, search, sort and the filters.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<StaffListResult>> GetStaffListAsync(StaffQueryDTO query);

        /// <summary>
        /// Reads one staff row of the institution and the person's role history here (ActionId 4).
        /// </summary>
        /// <param name="id">The staff row.</param>
        /// <returns>The row and its history, or null when it is not in the institution.</returns>
        Task<StaffDetailResult?> GetStaffAsync(int id);

        /// <summary>
        /// Searches the members, pastors or religious of the institution's diocese for the picker (ActionId 10).
        /// </summary>
        /// <param name="query">The kind of person, the search text and the page.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<StaffPersonResult>> SearchPeopleAsync(StaffPersonQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a staff row (ActionId 1).
        /// </summary>
        /// <param name="input">The person and the row's fields.</param>
        /// <returns>The new staff id or a StaffOutcome, with the holder's name for StaffOutcome.HeadRoleTaken.</returns>
        Task<StaffSaveResult> AddStaffAsync(StaffDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a current staff row; a different job role ends it and adds a new one (ActionId 2).
        /// </summary>
        /// <param name="input">The row and its fields.</param>
        /// <returns>The id of the current row or a StaffOutcome, with the holder's name for StaffOutcome.HeadRoleTaken.</returns>
        Task<StaffSaveResult> UpdateStaffAsync(StaffUpdateDTO input);

        /// <summary>
        /// Ends a current staff row (ActionId 6).
        /// </summary>
        /// <param name="input">The row and its last day.</param>
        /// <returns>1, or a StaffOutcome.</returns>
        Task<int> EndStaffAsync(StaffEndDTO input);

        /// <summary>
        /// Makes a staff row ready for the invitation of Can Sign In (ActionId 7).
        /// </summary>
        /// <param name="id">The staff row.</param>
        /// <returns>The staff id to invite, or a StaffOutcome (AlreadySignedIn: nothing to invite).</returns>
        Task<int> PrepareSignInAsync(int id);

        /// <summary>
        /// Switches the login of a staff row's person in the institution off (ActionId 8).
        /// </summary>
        /// <param name="id">The staff row.</param>
        /// <returns>1, or a StaffOutcome.</returns>
        Task<int> RevokeSignInAsync(int id);

        /// <summary>
        /// Marks or unmarks a staff row as Admin and keeps the login's portal role in step (ActionId 9).
        /// </summary>
        /// <param name="input">The row and the flag.</param>
        /// <returns>1, or a StaffOutcome.</returns>
        Task<int> SetAdminAsync(StaffAdminDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Soft-deletes a staff row (ActionId 3).
        /// </summary>
        /// <param name="id">The staff row.</param>
        /// <returns>1, or a StaffOutcome.</returns>
        Task<int> DeleteStaffAsync(int id);

        #endregion DELETE Methods
    }
}
