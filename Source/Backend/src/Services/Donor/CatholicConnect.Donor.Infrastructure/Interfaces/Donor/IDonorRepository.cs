namespace CatholicConnect.Donor.Infrastructure.Interfaces.Donor
{
    /// <summary>
    /// Repository interface of the donors of the Admin's organisation (Donor.usp_Donor_Manage).
    /// Repository Responsibility:
    /// - Declares the procedure calls used by DonorService; the organisation is UserContextData.OrganizationId and the caller
    ///   UserContextData.UserId, never inputs, so an Admin reaches only members of the organisation of the token.
    /// </summary>
    public interface IDonorRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the donor list.
        /// </summary>
        /// <remarks>
        /// Purpose: The donor list of the Admin.
        /// Request Flow: DonorService.GetListAsync() -> IDonorRepository.GetListAsync() -> SQL Server.
        /// Validation Details: None; the query was validated before the action ran.
        /// Business Logic: Members of the token organisation; filters, paging, search and sort as given.
        /// Repository Interaction: Donor.usp_Donor_Manage ActionId DefaultNumber.Five, two result sets.
        /// Response Details: The page and the total count.
        /// </remarks>
        /// <param name="query">Paging, search, sort and the join-date filter.</param>
        /// <returns>The page.</returns>
        Task<PagedResult<DonorListResult>> GetListAsync(DonorListQueryDTO query);

        /// <summary>
        /// Returns the profile of a member.
        /// </summary>
        /// <remarks>
        /// Purpose: The detail view and the edit form of the Admin.
        /// Request Flow: DonorService.GetByIdAsync() -> IDonorRepository.GetByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Only a member of the token organisation.
        /// Repository Interaction: Donor.usp_Donor_Manage ActionId DefaultNumber.Four.
        /// Response Details: The profile, or null when not a member.
        /// </remarks>
        /// <param name="donorId">The member.</param>
        /// <returns>The profile, or null.</returns>
        Task<DonorProfileResult?> GetByIdAsync(int donorId);

        /// <summary>
        /// Returns the stored photo file name of a member.
        /// </summary>
        /// <remarks>
        /// Purpose: The photo download of the Admin.
        /// Request Flow: DonorService.GetPhotoAsync() -> IDonorRepository.GetPhotoFileNameAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Only a member of the token organisation.
        /// Repository Interaction: Donor.usp_Donor_Manage ActionId DefaultNumber.Four (column FileName).
        /// Response Details: The file name row, or null when not a member.
        /// </remarks>
        /// <param name="donorId">The member.</param>
        /// <returns>The file name row, or null.</returns>
        Task<StoredFileResult?> GetPhotoFileNameAsync(int donorId);

        /// <summary>
        /// Returns one page of the groups of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The Group Donors tab of the donor list.
        /// Request Flow: DonorService.GetGroupsAsync() -> IDonorRepository.GetGroupsAsync() -> SQL Server.
        /// Validation Details: None; the query was validated before the action ran.
        /// Business Logic: Groups of the token organisation.
        /// Repository Interaction: Donor.usp_Donor_Manage ActionId DefaultNumber.Nine, two result sets.
        /// Response Details: The page and the total count.
        /// </remarks>
        /// <param name="query">Paging, search and sort.</param>
        /// <returns>The page.</returns>
        Task<PagedResult<GroupListResult>> GetGroupsAsync(DonorQueryDTO query);

        /// <summary>
        /// Returns the members of a group of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The group members modal of the donor list.
        /// Request Flow: DonorService.GetGroupMembersAsync() -> IDonorRepository.GetGroupMembersAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Only a group of the token organisation.
        /// Repository Interaction: Donor.usp_Donor_Manage ActionId DefaultNumber.Ten, two result sets.
        /// Response Details: The members, or null when the group is not one of the organisation.
        /// </remarks>
        /// <param name="groupId">The group.</param>
        /// <returns>The members, or null.</returns>
        Task<List<GroupMemberResult>?> GetGroupMembersAsync(int groupId);

        /// <summary>
        /// Returns one page of the donor access rights.
        /// </summary>
        /// <remarks>
        /// Purpose: The Donor Rights page.
        /// Request Flow: DonorService.GetRightsAsync() -> IDonorRepository.GetRightsAsync() -> SQL Server.
        /// Validation Details: None; the query was validated before the action ran.
        /// Business Logic: Role-3 members of the token organisation who signed in once.
        /// Repository Interaction: Donor.usp_Donor_Manage ActionId DefaultNumber.Seven, two result sets.
        /// Response Details: The page and the total count.
        /// </remarks>
        /// <param name="query">Paging, search and sort.</param>
        /// <returns>The page.</returns>
        Task<PagedResult<DonorRightResult>> GetRightsAsync(DonorQueryDTO query);

        /// <summary>
        /// Returns the default date range of the donor list: the earliest and latest join date of the listed members.
        /// </summary>
        /// <remarks>
        /// Purpose: The default Date From / Date To of the donor list's join-date filter.
        /// Request Flow: DonorService.GetDateRangeAsync() -> IDonorRepository.GetDateRangeAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The rows of the list with no date or search filter (the active members of the token organisation), MemberSince.
        /// Repository Interaction: Donor.usp_Donor_Manage ActionId DefaultNumber.Thirteen.
        /// Response Details: The range; both dates null when the organisation has no listed member.
        /// </remarks>
        /// <returns>The range.</returns>
        Task<ListDateRangeResult> GetDateRangeAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a donor to the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Add Donor.
        /// Request Flow: DonorService.CreateAsync() -> IDonorRepository.CreateAsync() -> SQL Server.
        /// Validation Details: None; the DTO was validated before the action ran.
        /// Business Logic: The token organisation and the caller as the creator; the password is encrypted in SQL Server.
        /// Repository Interaction: Donor.usp_Donor_Manage ActionId DefaultNumber.One.
        /// Response Details: The outcome and the account id.
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>The outcome.</returns>
        Task<DonorSaveResult> CreateAsync(DonorCreateDTO input);

        /// <summary>
        /// Records the stored photo file name of a member.
        /// </summary>
        /// <remarks>
        /// Purpose: The photo upload of the Admin.
        /// Request Flow: DonorService.UploadPhotoAsync() -> IDonorRepository.SetPhotoAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Only a member of the token organisation.
        /// Repository Interaction: Donor.usp_Donor_Manage ActionId DefaultNumber.Eleven.
        /// Response Details: The outcome and the file name it replaced.
        /// </remarks>
        /// <param name="donorId">The member.</param>
        /// <param name="fileName">The server-generated file name.</param>
        /// <returns>The outcome.</returns>
        Task<DonorPhotoResult> SetPhotoAsync(int donorId, string fileName);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates the profile of a member.
        /// </summary>
        /// <remarks>
        /// Purpose: The Admin's donor edit.
        /// Request Flow: DonorService.UpdateAsync() -> IDonorRepository.UpdateAsync() -> SQL Server.
        /// Validation Details: None; the DTO was validated before the action ran.
        /// Business Logic: Only a member of the token organisation; the e-mail is not changed.
        /// Repository Interaction: Donor.usp_Donor_Manage ActionId DefaultNumber.Two.
        /// Response Details: The outcome.
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>The outcome.</returns>
        Task<DonorSaveResult> UpdateAsync(DonorUpdateDTO input);

        /// <summary>
        /// Sets the password of a donor.
        /// </summary>
        /// <remarks>
        /// Purpose: The Set Password dialog of the Admin's donor edit.
        /// Request Flow: DonorService.SetPasswordAsync() -> IDonorRepository.SetPasswordAsync() -> SQL Server.
        /// Validation Details: None; the DTO was validated before the action ran.
        /// Business Logic: Only a role-3 member of the token organisation; encrypted in SQL Server.
        /// Repository Interaction: Donor.usp_Donor_Manage ActionId DefaultNumber.Twelve.
        /// Response Details: The outcome.
        /// </remarks>
        /// <param name="input">The donor and the new password.</param>
        /// <returns>The outcome.</returns>
        Task<DonorSaveResult> SetPasswordAsync(DonorPasswordDTO input);

        /// <summary>
        /// Promotes a donor or demotes an Admin.
        /// </summary>
        /// <remarks>
        /// Purpose: Promote / Demote of the donor list.
        /// Request Flow: DonorService.ChangeRoleAsync() -> IDonorRepository.ChangeRoleAsync() -> SQL Server.
        /// Validation Details: None; the DTO was validated before the action ran.
        /// Business Logic: Only a member of the token organisation; the caller is never demoted.
        /// Repository Interaction: Donor.usp_Donor_Manage ActionId DefaultNumber.Six.
        /// Response Details: The outcome.
        /// </remarks>
        /// <param name="input">The member and the new role.</param>
        /// <returns>The outcome.</returns>
        Task<DonorSaveResult> ChangeRoleAsync(DonorRoleDTO input);

        /// <summary>
        /// Saves the donor access rights of one page.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of Donor Rights.
        /// Request Flow: DonorService.SaveRightsAsync() -> IDonorRepository.SaveRightsAsync() -> SQL Server.
        /// Validation Details: None; the DTO was validated before the action ran.
        /// Business Logic: Only role-3 members of the token organisation are changed; the rows travel as Donor.DonorAccessList.
        /// Repository Interaction: Donor.usp_Donor_Manage ActionId DefaultNumber.Eight.
        /// Response Details: The outcome and the rows changed.
        /// </remarks>
        /// <param name="input">The rows.</param>
        /// <returns>The outcome.</returns>
        Task<AccessSaveResult> SaveRightsAsync(DonorAccessDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Removes a donor from the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Delete of the donor list.
        /// Request Flow: DonorService.DeleteAsync() -> IDonorRepository.DeleteAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Only a role-3 member of the token organisation; a soft delete.
        /// Repository Interaction: Donor.usp_Donor_Manage ActionId DefaultNumber.Three.
        /// Response Details: The outcome.
        /// </remarks>
        /// <param name="donorId">The member.</param>
        /// <returns>The outcome.</returns>
        Task<DonorSaveResult> DeleteAsync(int donorId);

        #endregion DELETE Methods
    }
}
