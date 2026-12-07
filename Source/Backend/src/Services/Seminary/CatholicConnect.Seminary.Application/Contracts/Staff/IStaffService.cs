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

        /// <summary>
        /// Returns the lists of the Add Staff and Edit Staff form.
        /// </summary>
        /// <remarks>
        /// Purpose: The Role, Prefix, Country and State dropdowns.
        /// Request Flow: StaffController.GetStaffOptions() -> IStaffService.GetOptionsAsync() -> IStaffRepository.GetOptionsAsync().
        /// Validation Details: The caller has entered a seminary.
        /// Business Logic: Read only; the roles are defined in Seminary.usp_Staff_Manage.
        /// Repository Interaction: GetOptionsAsync.
        /// Response Details: Success with the lists; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <returns>ResultArgs containing the lists.</returns>
        Task<ResultArgs> GetOptionsAsync();

        /// <summary>
        /// Returns the photo of a staff member.
        /// </summary>
        /// <remarks>
        /// Purpose: The photo shown on the staff form.
        /// Request Flow: StaffController.GetStaffPhoto() -> IStaffService.GetPhotoAsync() -> IStaffRepository.GetPhotoNameAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: The caller has entered a seminary.
        /// Business Logic: Read only; the file is read from the StaffPhotos folder under Doc_BasePath.
        /// Repository Interaction: GetPhotoNameAsync.
        /// Response Details: Success with a FileDownloadResult; NotFound without a photo; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="id">The Seminary.Staff identifier.</param>
        /// <returns>ResultArgs containing the file.</returns>
        Task<ResultArgs> GetPhotoAsync(int id);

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

        /// <summary>
        /// Saves the photo of a staff member.
        /// </summary>
        /// <remarks>
        /// Purpose: Add Staff and Edit Staff, the photo.
        /// Request Flow: StaffController.SaveStaffPhoto() -> IStaffService.SavePhotoAsync() -> IFileHandlerService and IStaffRepository.SetPhotoAsync().
        /// Validation Details: StaffPhotoDTOValidator ran before the action (file present, at most 1 MB); the type is found from the first bytes.
        /// Business Logic: The stored name is a new GUID with the extension of the type found; the replaced file is deleted.
        /// Repository Interaction: SetPhotoAsync.
        /// Response Details: Success; BadRequest; UnsupportedMediaType; NotFound; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="input">The staff member and the image.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SavePhotoAsync(StaffPhotoDTO input);

        /// <summary>
        /// Makes the sign-in account of a staff member active or inactive.
        /// </summary>
        /// <remarks>
        /// Purpose: The Active switch of the staff list.
        /// Request Flow: StaffController.SetStaffActive() -> IStaffService.SetActiveAsync() -> IStaffRepository.SetActiveAsync().
        /// Validation Details: StaffActiveDTOValidator ran before the action; the caller has entered a seminary.
        /// Business Logic: -6 NotFound; -7 UnprocessableEntity (the Administrator and the caller cannot be made inactive).
        /// Repository Interaction: SetActiveAsync.
        /// Response Details: Success with "Updated Successfully."; UnprocessableEntity; NotFound; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="input">The staff member and the value.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SetActiveAsync(StaffActiveDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Removes the photo of a staff member.
        /// </summary>
        /// <remarks>
        /// Purpose: Edit Staff, remove the photo.
        /// Request Flow: StaffController.DeleteStaffPhoto() -> IStaffService.DeletePhotoAsync() -> IStaffRepository.SetPhotoAsync() and IFileHandlerService.DeleteFile().
        /// Validation Details: StaffIdDTOValidator ran before the action.
        /// Business Logic: The stored name is cleared and the file is deleted.
        /// Repository Interaction: SetPhotoAsync with no file name.
        /// Response Details: Success; NotFound; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="input">The staff member.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeletePhotoAsync(StaffIdDTO input);

        #endregion DELETE Methods
    }
}
