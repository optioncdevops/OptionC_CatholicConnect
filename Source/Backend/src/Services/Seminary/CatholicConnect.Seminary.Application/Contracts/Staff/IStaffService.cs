namespace CatholicConnect.Seminary.Application.Contracts.Staff
{
    /// <summary>
    /// Administration > Staff And Rights of the Seminary Portal (URD 3.3.1, 4.2, 7.11): the staff, their roles, permission groups and dates, the User Rights matrix and the first
    /// password the Admin types (owner decision 2026-11-30).
    /// </summary>
    public interface IStaffService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the staff of the entered seminary.
        /// </summary>
        /// <remarks>
        /// Purpose: The staff list.
        /// Request Flow: StaffController.GetStaffList() -> IStaffService.GetListAsync() -> IStaffRepository.GetListAsync().
        /// Validation Details: StaffQueryDTOValidator ran before the action.
        /// Business Logic: Server-side paging, search and sort.
        /// Repository Interaction: GetListAsync.
        /// Response Details: Success with the page; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="query">The paging, search and sort.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetListAsync(StaffQueryDTO query);

        /// <summary>
        /// Returns one staff member of the entered seminary.
        /// </summary>
        /// <remarks>
        /// Purpose: The Edit Staff form.
        /// Request Flow: StaffController.GetStaff() -> IStaffService.GetByIdAsync() -> IStaffRepository.GetByIdAsync().
        /// Validation Details: The caller has entered a seminary.
        /// Business Logic: Another seminary's staff member answers NotFound.
        /// Repository Interaction: GetByIdAsync.
        /// Response Details: Success; NotFound; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="id">The Seminary.Staff identifier.</param>
        /// <returns>ResultArgs containing a StaffResult.</returns>
        Task<ResultArgs> GetByIdAsync(int id);

        /// <summary>
        /// Returns the User Rights matrix of the entered seminary.
        /// </summary>
        /// <remarks>
        /// Purpose: Staff And Rights > User Rights.
        /// Request Flow: StaffController.GetUserRights() -> IStaffService.GetRightsAsync() -> IStaffRepository.GetRightsAsync().
        /// Validation Details: The caller has entered a seminary.
        /// Business Logic: Read only.
        /// Repository Interaction: GetRightsAsync.
        /// Response Details: Success with the rows; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <returns>ResultArgs containing the rows.</returns>
        Task<ResultArgs> GetRightsAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a staff member.
        /// </summary>
        /// <remarks>
        /// Purpose: Add Staff.
        /// Request Flow: StaffController.SaveStaff() -> IStaffService.AddAsync() -> IStaffRepository.AddAsync().
        /// Validation Details: StaffDTOValidator ran before the action; the Administration group was checked by FeatureAccessFilter.
        /// Business Logic: An existing account is reused; a new one needs the password.
        /// Repository Interaction: AddAsync.
        /// Response Details: Created with the new id; Conflict; UnprocessableEntity; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="input">The staff member.</param>
        /// <returns>ResultArgs containing the new id.</returns>
        Task<ResultArgs> AddAsync(StaffDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Changes a staff member.
        /// </summary>
        /// <remarks>
        /// Purpose: Edit Staff.
        /// Request Flow: StaffController.UpdateStaff() -> IStaffService.UpdateAsync() -> IStaffRepository.UpdateAsync().
        /// Validation Details: StaffUpdateDTOValidator ran before the action.
        /// Business Logic: The Administrator and the caller's own Administration group are protected.
        /// Repository Interaction: UpdateAsync.
        /// Response Details: Success; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="input">The staff member.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateAsync(StaffUpdateDTO input);

        /// <summary>
        /// Ends the access of a staff member today.
        /// </summary>
        /// <remarks>
        /// Purpose: End Access.
        /// Request Flow: StaffController.EndStaffAccess() -> IStaffService.EndAccessAsync() -> IStaffRepository.EndAccessAsync().
        /// Validation Details: StaffIdDTOValidator ran before the action.
        /// Business Logic: Not the Administrator, not the caller.
        /// Repository Interaction: EndAccessAsync.
        /// Response Details: Success; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="input">The staff member.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> EndAccessAsync(StaffIdDTO input);

        /// <summary>
        /// Saves the User Rights matrix.
        /// </summary>
        /// <remarks>
        /// Purpose: User Rights > Save (applies at the next sign-in).
        /// Request Flow: StaffController.SaveUserRights() -> IStaffService.SaveRightsAsync() -> IStaffRepository.SaveRightsAsync().
        /// Validation Details: UserRightsDTOValidator ran before the action.
        /// Business Logic: The Administrator's row is never changed.
        /// Repository Interaction: SaveRightsAsync.
        /// Response Details: Success; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="input">The rows.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SaveRightsAsync(UserRightsDTO input);

        /// <summary>
        /// Replaces the password of a staff member's account.
        /// </summary>
        /// <remarks>
        /// Purpose: Set Password.
        /// Request Flow: StaffController.SetStaffPassword() -> IStaffService.SetPasswordAsync() -> IStaffRepository.SetPasswordAsync().
        /// Validation Details: StaffPasswordDTOValidator ran before the action.
        /// Business Logic: Encrypted in SQL Server; never logged.
        /// Repository Interaction: SetPasswordAsync.
        /// Response Details: Success; NotFound; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="input">The staff member and the password.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SetPasswordAsync(StaffPasswordDTO input);

        #endregion PUT Methods
    }
}
