namespace CatholicConnect.Institution.Application.Contracts.Staff
{
    /// <summary>
    /// The Staff page of the Institution portal (feature 3; decisions IN10, IN15, IN25, IN29; Institutions phase IN3 item IN3-4): list, add, edit (a role change keeps the
    /// history), end, delete, Can Sign In (account and invitation) and the Admin flag. The institution and the caller come from the token.
    /// </summary>
    public interface IStaffService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the institution's staff.
        /// </summary>
        /// <param name="query">Paging, search, sort and the filters.</param>
        /// <returns>ResultArgs containing a PagedResult of StaffListResult.</returns>
        Task<ResultArgs> GetStaffListAsync(StaffQueryDTO query);

        /// <summary>
        /// Returns one staff row and the person's role history here.
        /// </summary>
        /// <param name="id">The staff row.</param>
        /// <returns>ResultArgs containing a StaffDetailResult.</returns>
        Task<ResultArgs> GetStaffAsync(int id);

        /// <summary>
        /// Searches the members, pastors or religious of the institution's diocese for the staff form.
        /// </summary>
        /// <param name="query">The kind of person, the search text and the page.</param>
        /// <returns>ResultArgs containing a PagedResult of StaffPersonResult.</returns>
        Task<ResultArgs> SearchPeopleAsync(StaffPersonQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a staff row.
        /// </summary>
        /// <param name="input">The person and the row's fields.</param>
        /// <returns>ResultArgs containing the new staff id.</returns>
        Task<ResultArgs> AddStaffAsync(StaffDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a current staff row; a different job role ends it and starts a new one.
        /// </summary>
        /// <param name="input">The row and its fields.</param>
        /// <returns>ResultArgs containing the id of the current row.</returns>
        Task<ResultArgs> UpdateStaffAsync(StaffUpdateDTO input);

        /// <summary>
        /// Ends a current staff row.
        /// </summary>
        /// <param name="input">The row and its last day.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> EndStaffAsync(StaffEndDTO input);

        /// <summary>
        /// Switches Can Sign In of a staff row on (account and invitation) or off (Admin only).
        /// </summary>
        /// <param name="input">The row and the switch.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SetStaffSignInAsync(StaffSignInDTO input);

        /// <summary>
        /// Marks or unmarks a staff row as Admin (Admin only).
        /// </summary>
        /// <param name="input">The row and the flag.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SetStaffAdminAsync(StaffAdminDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a staff row entered by mistake.
        /// </summary>
        /// <param name="id">The staff row.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteStaffAsync(int id);

        #endregion DELETE Methods
    }
}
