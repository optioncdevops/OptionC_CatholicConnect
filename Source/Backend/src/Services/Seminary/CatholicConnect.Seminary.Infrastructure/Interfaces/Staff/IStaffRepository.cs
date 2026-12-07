namespace CatholicConnect.Seminary.Infrastructure.Interfaces.Staff
{
    /// <summary>
    /// Data access of Administration > Staff And Rights (Seminary.usp_Staff_Manage, script 628). The seminary and the caller always come from UserContextData.
    /// </summary>
    public interface IStaffRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the staff of the entered seminary.
        /// </summary>
        /// <remarks>
        /// Purpose: The staff list.
        /// Request Flow: StaffService.GetListAsync() -> IStaffRepository.GetListAsync() -> SQL Server.
        /// Validation Details: StaffQueryDTOValidator ran before the action.
        /// Business Logic: Paged, searched and sorted in SQL Server.
        /// Repository Interaction: StoredProcedure.StaffManage, ActionId DefaultNumber.Five.
        /// Response Details: The page and the total count.
        /// </remarks>
        /// <param name="query">The paging, search and sort.</param>
        /// <returns>The page.</returns>
        Task<PagedResult<StaffListResult>> GetListAsync(StaffQueryDTO query);

        /// <summary>
        /// Reads one staff member of the entered seminary.
        /// </summary>
        /// <remarks>
        /// Purpose: The Edit Staff form.
        /// Request Flow: StaffService.GetByIdAsync() -> IStaffRepository.GetByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Seminary scope in SQL Server.
        /// Repository Interaction: StoredProcedure.StaffManage, ActionId DefaultNumber.Four.
        /// Response Details: The staff member, or null.
        /// </remarks>
        /// <param name="id">The Seminary.Staff identifier.</param>
        /// <returns>The staff member, or null.</returns>
        Task<StaffResult?> GetByIdAsync(int id);

        /// <summary>
        /// Reads the User Rights matrix of the entered seminary.
        /// </summary>
        /// <remarks>
        /// Purpose: Staff And Rights > User Rights.
        /// Request Flow: StaffService.GetRightsAsync() -> IStaffRepository.GetRightsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Every staff member whose access has not ended, with the ticks.
        /// Repository Interaction: StoredProcedure.StaffManage, ActionId DefaultNumber.Six.
        /// Response Details: The rows.
        /// </remarks>
        /// <returns>The rows.</returns>
        Task<List<UserRightResult>> GetRightsAsync();

        /// <summary>
        /// Reads the lists of the Add Staff and Edit Staff form.
        /// </summary>
        /// <remarks>
        /// Purpose: The Role, Prefix, Country and State dropdowns.
        /// Request Flow: StaffService.GetOptionsAsync() -> IStaffRepository.GetOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The roles are defined in Seminary.usp_Staff_Manage (script 647); the rest are the active dbo lists.
        /// Repository Interaction: StoredProcedure.StaffManage, ActionId DefaultNumber.Nine.
        /// Response Details: The four lists.
        /// </remarks>
        /// <returns>The lists.</returns>
        Task<StaffOptionsResult> GetOptionsAsync();

        /// <summary>
        /// Reads the stored file name of a staff member's photo.
        /// </summary>
        /// <remarks>
        /// Purpose: The photo shown on the staff form.
        /// Request Flow: StaffService.GetPhotoAsync() -> IStaffRepository.GetPhotoNameAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Seminary scope in SQL Server.
        /// Repository Interaction: StoredProcedure.StaffManage, ActionId DefaultNumber.Ten.
        /// Response Details: The stored file name, or null without a photo.
        /// </remarks>
        /// <param name="id">The Seminary.Staff identifier.</param>
        /// <returns>The stored file name, or null.</returns>
        Task<string?> GetPhotoNameAsync(int id);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a staff member (and the person's account when it does not exist yet).
        /// </summary>
        /// <remarks>
        /// Purpose: Add Staff.
        /// Request Flow: StaffService.AddAsync() -> IStaffRepository.AddAsync() -> SQL Server.
        /// Validation Details: StaffDTOValidator ran before the action.
        /// Business Logic: In SQL Server: the account is found by e-mail or created with the password; the default rights of the roles are set.
        /// Repository Interaction: StoredProcedure.StaffManage, ActionId DefaultNumber.One.
        /// Response Details: The new id, or a negative result code.
        /// </remarks>
        /// <param name="input">The staff member.</param>
        /// <returns>The new id or a negative result code.</returns>
        Task<int> AddAsync(StaffDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Changes a staff member of the entered seminary.
        /// </summary>
        /// <remarks>
        /// Purpose: Edit Staff.
        /// Request Flow: StaffService.UpdateAsync() -> IStaffRepository.UpdateAsync() -> SQL Server.
        /// Validation Details: StaffUpdateDTOValidator ran before the action.
        /// Business Logic: In SQL Server: the Administrator and the caller's own Administration group are protected; a change of roles resets the rights.
        /// Repository Interaction: StoredProcedure.StaffManage, ActionId DefaultNumber.Two.
        /// Response Details: 1, or a negative result code.
        /// </remarks>
        /// <param name="input">The staff member.</param>
        /// <returns>1 or a negative result code.</returns>
        Task<int> UpdateAsync(StaffUpdateDTO input);

        /// <summary>
        /// Ends the access of a staff member today.
        /// </summary>
        /// <remarks>
        /// Purpose: End Access.
        /// Request Flow: StaffService.EndAccessAsync() -> IStaffRepository.EndAccessAsync() -> SQL Server.
        /// Validation Details: StaffIdDTOValidator ran before the action.
        /// Business Logic: In SQL Server: not the Administrator, not the caller.
        /// Repository Interaction: StoredProcedure.StaffManage, ActionId DefaultNumber.Three.
        /// Response Details: 1, or a negative result code.
        /// </remarks>
        /// <param name="id">The Seminary.Staff identifier.</param>
        /// <returns>1 or a negative result code.</returns>
        Task<int> EndAccessAsync(int id);

        /// <summary>
        /// Saves the User Rights matrix.
        /// </summary>
        /// <remarks>
        /// Purpose: User Rights > Save.
        /// Request Flow: StaffService.SaveRightsAsync() -> IStaffRepository.SaveRightsAsync() -> SQL Server.
        /// Validation Details: UserRightsDTOValidator ran before the action.
        /// Business Logic: The rows travel as JSON; the Administrator's row and staff of other seminaries are skipped in SQL Server.
        /// Repository Interaction: StoredProcedure.StaffManage, ActionId DefaultNumber.Seven.
        /// Response Details: The number of rows saved.
        /// </remarks>
        /// <param name="input">The rows.</param>
        /// <returns>The number of rows saved.</returns>
        Task<int> SaveRightsAsync(UserRightsDTO input);

        /// <summary>
        /// Replaces the password of a staff member's account.
        /// </summary>
        /// <remarks>
        /// Purpose: Set Password (the Admin types it and tells the person).
        /// Request Flow: StaffService.SetPasswordAsync() -> IStaffRepository.SetPasswordAsync() -> SQL Server.
        /// Validation Details: StaffPasswordDTOValidator ran before the action.
        /// Business Logic: Encrypted in SQL Server.
        /// Repository Interaction: StoredProcedure.StaffManage, ActionId DefaultNumber.Eight.
        /// Response Details: 1, or a negative result code.
        /// </remarks>
        /// <param name="input">The staff member and the password.</param>
        /// <returns>1 or a negative result code.</returns>
        Task<int> SetPasswordAsync(StaffPasswordDTO input);

        /// <summary>
        /// Stores or removes the photo file name of a staff member.
        /// </summary>
        /// <remarks>
        /// Purpose: Save and remove the staff photo.
        /// Request Flow: StaffService.SavePhotoAsync() and DeletePhotoAsync() -> IStaffRepository.SetPhotoAsync() -> SQL Server.
        /// Validation Details: The file was checked before.
        /// Business Logic: The procedure answers the file name it replaced.
        /// Repository Interaction: StoredProcedure.StaffManage, ActionId DefaultNumber.Eleven.
        /// Response Details: 1 with the replaced file name, or -6 not found.
        /// </remarks>
        /// <param name="id">The Seminary.Staff identifier.</param>
        /// <param name="fileName">The new stored file name, or null to remove the photo.</param>
        /// <returns>The result code and the replaced file name.</returns>
        Task<StaffPhotoSetResult> SetPhotoAsync(int id, string? fileName);

        /// <summary>
        /// Makes the sign-in account of a staff member active or inactive.
        /// </summary>
        /// <remarks>
        /// Purpose: The Active switch of the staff list.
        /// Request Flow: StaffService.SetActiveAsync() -> IStaffRepository.SetActiveAsync() -> SQL Server.
        /// Validation Details: StaffActiveDTOValidator ran before the action.
        /// Business Logic: Only the account's IsActive changes.
        /// Repository Interaction: StoredProcedure.StaffManage, ActionId DefaultNumber.Twelve.
        /// Response Details: 1, or a negative result code.
        /// </remarks>
        /// <param name="input">The staff member and the value.</param>
        /// <returns>1 or a negative result code.</returns>
        Task<int> SetActiveAsync(StaffActiveDTO input);

        #endregion PUT Methods
    }
}
