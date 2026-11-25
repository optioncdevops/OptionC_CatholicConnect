namespace CatholicConnect.Donor.Application.Contracts.Donor
{
    /// <summary>
    /// Service contract of the donors of the Admin's organisation (legacy donor-list, donor-add, profile?isAdmin=true, donor-access).
    /// Acts as the business-logic layer between DonorController and IDonorRepository. The organisation is always the one of the token.
    /// </summary>
    public interface IDonorService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the donor list.
        /// </summary>
        /// <remarks>
        /// Purpose: The Individual Donors tab of the donor list.
        /// Request Flow: DonorController.GetList() -> IDonorService.GetListAsync() -> IDonorRepository.GetListAsync().
        /// Validation Details: DonorListQueryDTOValidator ran before the action.
        /// Business Logic: Members of the token organisation.
        /// Repository Interaction: Calls IDonorRepository.GetListAsync().
        /// Response Details: ResultArgs with a PagedResult, or InternalServerError.
        /// </remarks>
        /// <param name="query">Paging, search, sort and the join-date filter.</param>
        /// <returns>ResultArgs with the page.</returns>
        Task<ResultArgs> GetListAsync(DonorListQueryDTO query);

        /// <summary>
        /// Returns the profile of a member.
        /// </summary>
        /// <remarks>
        /// Purpose: The detail view and the edit form.
        /// Request Flow: DonorController.GetById() -> IDonorService.GetByIdAsync() -> IDonorRepository.GetByIdAsync().
        /// Validation Details: None.
        /// Business Logic: A user who is not a member of the token organisation is NotFound.
        /// Repository Interaction: Calls IDonorRepository.GetByIdAsync().
        /// Response Details: ResultArgs with the profile, NotFound or InternalServerError.
        /// </remarks>
        /// <param name="donorId">The member.</param>
        /// <returns>ResultArgs with the profile.</returns>
        Task<ResultArgs> GetByIdAsync(int donorId);

        /// <summary>
        /// Returns the photo of a member as a file.
        /// </summary>
        /// <remarks>
        /// Purpose: Show a member's photo; the browser never receives a path.
        /// Request Flow: DonorController.GetPhoto() -> IDonorService.GetPhotoAsync() -> IDonorRepository.GetPhotoFileNameAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: None.
        /// Business Logic: Not a member, no photo or a missing file is NotFound.
        /// Repository Interaction: Calls IDonorRepository.GetPhotoFileNameAsync().
        /// Response Details: ResultArgs with a FileDownloadResult, NotFound or InternalServerError.
        /// </remarks>
        /// <param name="donorId">The member.</param>
        /// <returns>ResultArgs with the file.</returns>
        Task<ResultArgs> GetPhotoAsync(int donorId);

        /// <summary>
        /// Returns one page of the groups of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The Group Donors tab of the donor list.
        /// Request Flow: DonorController.GetGroups() -> IDonorService.GetGroupsAsync() -> IDonorRepository.GetGroupsAsync().
        /// Validation Details: DonorQueryDTOValidator ran before the action.
        /// Business Logic: Groups of the token organisation.
        /// Repository Interaction: Calls IDonorRepository.GetGroupsAsync().
        /// Response Details: ResultArgs with a PagedResult, or InternalServerError.
        /// </remarks>
        /// <param name="query">Paging, search and sort.</param>
        /// <returns>ResultArgs with the page.</returns>
        Task<ResultArgs> GetGroupsAsync(DonorQueryDTO query);

        /// <summary>
        /// Returns the members of a group of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The group members modal.
        /// Request Flow: DonorController.GetGroupMembers() -> IDonorService.GetGroupMembersAsync() -> IDonorRepository.GetGroupMembersAsync().
        /// Validation Details: None.
        /// Business Logic: A group of another organisation is NotFound.
        /// Repository Interaction: Calls IDonorRepository.GetGroupMembersAsync().
        /// Response Details: ResultArgs with the members, NotFound or InternalServerError.
        /// </remarks>
        /// <param name="groupId">The group.</param>
        /// <returns>ResultArgs with the members.</returns>
        Task<ResultArgs> GetGroupMembersAsync(int groupId);

        /// <summary>
        /// Returns one page of the donor access rights.
        /// </summary>
        /// <remarks>
        /// Purpose: The Donor Rights page.
        /// Request Flow: DonorController.GetRights() -> IDonorService.GetRightsAsync() -> IDonorRepository.GetRightsAsync().
        /// Validation Details: DonorQueryDTOValidator ran before the action.
        /// Business Logic: Role-3 members who signed in once.
        /// Repository Interaction: Calls IDonorRepository.GetRightsAsync().
        /// Response Details: ResultArgs with a PagedResult, or InternalServerError.
        /// </remarks>
        /// <param name="query">Paging, search and sort.</param>
        /// <returns>ResultArgs with the page.</returns>
        Task<ResultArgs> GetRightsAsync(DonorQueryDTO query);

        /// <summary>
        /// Returns the default date range of the donor list.
        /// </summary>
        /// <remarks>
        /// Purpose: The default Date From / Date To of the donor list's join-date filter.
        /// Request Flow: DonorController.GetDateRange() -> IDonorService.GetDateRangeAsync() -> IDonorRepository.GetDateRangeAsync().
        /// Validation Details: None.
        /// Business Logic: None beyond the procedure; no listed member is a success with both dates null.
        /// Repository Interaction: Calls IDonorRepository.GetDateRangeAsync().
        /// Response Details: ResultArgs with the range, or InternalServerError.
        /// </remarks>
        /// <returns>ResultArgs with the range.</returns>
        Task<ResultArgs> GetDateRangeAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a donor to the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Add Donor.
        /// Request Flow: DonorController.Create() -> IDonorService.CreateAsync() -> IDonorRepository.CreateAsync().
        /// Validation Details: DonorCreateDTOValidator ran before the action.
        /// Business Logic: The outcome of the procedure decides the answer.
        /// Repository Interaction: Calls IDonorRepository.CreateAsync().
        /// Response Details: ResultArgs with Created, Success, Conflict, UnprocessableEntity or InternalServerError.
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> CreateAsync(DonorCreateDTO input);

        /// <summary>
        /// Stores the photo of a member, replacing the previous one.
        /// </summary>
        /// <remarks>
        /// Purpose: The photo upload of the Admin's donor edit.
        /// Request Flow: DonorController.UploadPhoto() -> IDonorService.UploadPhotoAsync() -> IFileHandlerService.SaveFileAsAsync() and IDonorRepository.SetPhotoAsync().
        /// Validation Details: DonorPhotoDTOValidator ran before the action.
        /// Business Logic: Server-generated file name; the old file is deleted only after the new one is recorded.
        /// Repository Interaction: Calls IDonorRepository.SetPhotoAsync().
        /// Response Details: ResultArgs with Success, NotFound or InternalServerError.
        /// </remarks>
        /// <param name="input">The member and the image.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UploadPhotoAsync(DonorPhotoDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates the profile of a member.
        /// </summary>
        /// <remarks>
        /// Purpose: The Admin's donor edit.
        /// Request Flow: DonorController.Update() -> IDonorService.UpdateAsync() -> IDonorRepository.UpdateAsync().
        /// Validation Details: DonorUpdateDTOValidator ran before the action.
        /// Business Logic: The outcome of the procedure decides the answer.
        /// Repository Interaction: Calls IDonorRepository.UpdateAsync().
        /// Response Details: ResultArgs with Success, NotFound, UnprocessableEntity or InternalServerError.
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateAsync(DonorUpdateDTO input);

        /// <summary>
        /// Sets the password of a donor.
        /// </summary>
        /// <remarks>
        /// Purpose: The Set Password dialog.
        /// Request Flow: DonorController.SetPassword() -> IDonorService.SetPasswordAsync() -> IDonorRepository.SetPasswordAsync().
        /// Validation Details: DonorPasswordDTOValidator ran before the action.
        /// Business Logic: The outcome of the procedure decides the answer.
        /// Repository Interaction: Calls IDonorRepository.SetPasswordAsync().
        /// Response Details: ResultArgs with Success, NotFound, UnprocessableEntity or InternalServerError.
        /// </remarks>
        /// <param name="input">The donor and the new password.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SetPasswordAsync(DonorPasswordDTO input);

        /// <summary>
        /// Promotes a donor or demotes an Admin.
        /// </summary>
        /// <remarks>
        /// Purpose: Promote / Demote of the donor list.
        /// Request Flow: DonorController.ChangeRole() -> IDonorService.ChangeRoleAsync() -> IDonorRepository.ChangeRoleAsync().
        /// Validation Details: DonorRoleDTOValidator ran before the action.
        /// Business Logic: The outcome of the procedure decides the answer.
        /// Repository Interaction: Calls IDonorRepository.ChangeRoleAsync().
        /// Response Details: ResultArgs with Success, NotFound, UnprocessableEntity or InternalServerError.
        /// </remarks>
        /// <param name="input">The member and the new role.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> ChangeRoleAsync(DonorRoleDTO input);

        /// <summary>
        /// Saves the donor access rights of one page.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of Donor Rights.
        /// Request Flow: DonorController.SaveRights() -> IDonorService.SaveRightsAsync() -> IDonorRepository.SaveRightsAsync().
        /// Validation Details: DonorAccessDTOValidator ran before the action.
        /// Business Logic: Only role-3 members of the token organisation are changed.
        /// Repository Interaction: Calls IDonorRepository.SaveRightsAsync().
        /// Response Details: ResultArgs with Success or InternalServerError.
        /// </remarks>
        /// <param name="input">The rows.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SaveRightsAsync(DonorAccessDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Removes a donor from the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Delete of the donor list.
        /// Request Flow: DonorController.Delete() -> IDonorService.DeleteAsync() -> IDonorRepository.DeleteAsync().
        /// Validation Details: None.
        /// Business Logic: The outcome of the procedure decides the answer.
        /// Repository Interaction: Calls IDonorRepository.DeleteAsync().
        /// Response Details: ResultArgs with Success, NotFound, UnprocessableEntity or InternalServerError.
        /// </remarks>
        /// <param name="donorId">The member.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteAsync(int donorId);

        #endregion DELETE Methods
    }
}
