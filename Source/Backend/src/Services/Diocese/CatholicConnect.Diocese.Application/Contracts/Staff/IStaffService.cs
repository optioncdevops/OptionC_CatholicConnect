namespace CatholicConnect.Diocese.Application.Contracts.Staff
{
    /// <summary>
    /// Service contract for the Staff screens of the Diocese microservice.
    /// Service Responsibility:
    /// - Declares the use cases of the staff list, the add and edit form, the delete and the photo of a staff member; every method answers a ResultArgs.
    /// </summary>
    public interface IStaffService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the diocese's staff directory: every diocese-portal account (the administrator and the staff) with the role.
        /// </summary>
        /// <remarks>
        /// Purpose: The Staff Details list.
        /// Request Flow: StaffController.GetStaffMembers() -> IStaffService.GetStaffListAsync() -> IStaffRepository.GetStaffListAsync().
        /// Validation Details: StaffQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes paging, search and sort on as given.
        /// Repository Interaction: Calls IStaffRepository.GetStaffListAsync().
        /// Response Details: Success with the page; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="query">Paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetStaffListAsync(StaffQueryDTO query);

        /// <summary>
        /// Returns one staff member with the role ids.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Edit Staff form.
        /// Request Flow: StaffController.GetStaff() -> IStaffService.GetStaffByIdAsync() -> IStaffRepository.GetStaffByIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A staff member of another diocese answers NotFound; the password is never part of the answer.
        /// Repository Interaction: Calls IStaffRepository.GetStaffByIdAsync().
        /// Response Details: Success with the staff member; UnAuthorized; NotFound; InternalServerError.
        /// </remarks>
        /// <param name="id">The account id of the staff member.</param>
        /// <returns>ResultArgs containing the staff member.</returns>
        Task<ResultArgs> GetStaffByIdAsync(int id);

        /// <summary>
        /// Returns the lists of the Add and Edit Staff form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the selects of the form.
        /// Request Flow: StaffController.GetStaffOptions() -> IStaffService.GetStaffOptionsAsync() -> IStaffRepository.GetStaffOptionsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: None.
        /// Repository Interaction: Calls IStaffRepository.GetStaffOptionsAsync().
        /// Response Details: Success with the lists; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <returns>ResultArgs containing the lists.</returns>
        Task<ResultArgs> GetStaffOptionsAsync();

        /// <summary>
        /// Returns the photo of a staff member.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the photo on the form.
        /// Request Flow: StaffController.GetStaffPhoto() -> IStaffService.GetPhotoAsync() -> IStaffRepository.GetPhotoNameAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Reads the file under ApplicationFilePath:Doc_BasePath by the stored name; the browser never receives a path.
        /// Repository Interaction: Calls IStaffRepository.GetPhotoNameAsync().
        /// Response Details: Success with a FileDownloadResult; UnAuthorized; NotFound (no staff member, no photo, or the file is missing); InternalServerError.
        /// </remarks>
        /// <param name="id">The account id of the staff member.</param>
        /// <returns>ResultArgs containing the image.</returns>
        Task<ResultArgs> GetPhotoAsync(int id);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a staff member.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save of the Add Staff form.
        /// Request Flow: StaffController.SaveStaff() -> IStaffService.AddStaffAsync() -> IStaffRepository.AddStaffAsync().
        /// Validation Details: StaffDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The procedure checks the roles, the code, the e-mails, the parish and the state; the service maps its code to a status and a catalog message.
        /// Repository Interaction: Calls IStaffRepository.AddStaffAsync().
        /// Response Details: Created with the new id; Conflict for a duplicate; UnprocessableEntity for an invalid role, parish or state; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="input">The staff member to add.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> AddStaffAsync(StaffDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a staff member.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save of the Edit Staff form.
        /// Request Flow: StaffController.UpdateStaff() -> IStaffService.UpdateStaffAsync() -> IStaffRepository.UpdateStaffAsync().
        /// Validation Details: StaffUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: An empty password keeps the current one; the code and the photo are not changed; a caller cannot lock or disable their own account.
        /// Repository Interaction: Calls IStaffRepository.UpdateStaffAsync().
        /// Response Details: Success; NotFound; Conflict; UnprocessableEntity; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="input">The staff member to update.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateStaffAsync(StaffUpdateDTO input);

        /// <summary>
        /// Stores the photo of a staff member.
        /// </summary>
        /// <remarks>
        /// Purpose: The photo upload on the form.
        /// Request Flow: StaffController.SaveStaffPhoto() -> IStaffService.SavePhotoAsync() -> IFileHandlerService.SaveFileAsAsync() and IStaffRepository.SavePhotoNameAsync().
        /// Validation Details: StaffPhotoDTOValidator ran before the action (PNG or JPEG, at most 1 MB).
        /// Business Logic: Saves the file under a server-chosen name in ApplicationFilePath:Doc_BasePath, records the name and removes the file it replaces (or the new file when the staff member is not found).
        /// Repository Interaction: Calls IStaffRepository.SavePhotoNameAsync().
        /// Response Details: Success; BadRequest when no image came; NotFound; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="input">The staff member and the image.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SavePhotoAsync(StaffPhotoDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a staff member.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete of the Staff Details list.
        /// Request Flow: StaffController.DeleteStaff() -> IStaffService.DeleteStaffAsync() -> IStaffRepository.DeleteStaffAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: The staff member, the person and the account are soft deleted; a caller cannot delete their own account.
        /// Repository Interaction: Calls IStaffRepository.DeleteStaffAsync().
        /// Response Details: Success; NotFound; Conflict for the caller's own account; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="id">The account id of the staff member.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteStaffAsync(int id);

        /// <summary>
        /// Removes the photo of a staff member.
        /// </summary>
        /// <remarks>
        /// Purpose: The photo delete on the form.
        /// Request Flow: StaffController.DeleteStaffPhoto() -> IStaffService.DeletePhotoAsync() -> IStaffRepository.ClearPhotoNameAsync() and IFileHandlerService.DeleteFile().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Clears the recorded name, then removes the file; a file that cannot be removed is logged, not reported.
        /// Repository Interaction: Calls IStaffRepository.ClearPhotoNameAsync().
        /// Response Details: Success; NotFound when there is nothing to remove; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="id">The account id of the staff member.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeletePhotoAsync(int id);

        #endregion DELETE Methods
    }
}
