namespace CatholicConnect.Diocese.Application.Contracts.Profile
{
    /// <summary>
    /// Service contract for the My Profile page of the Diocese microservice (the contact details and the photo of the signed-in user).
    /// Acts as the business-logic layer between ProfileController and IProfileRepository.
    /// Responsibility:
    /// - Declares the read, upload, contact and remove methods and wraps every outcome in ResultArgs with an explicit status code and message; the user is always the signed-in user.
    /// </summary>
    public interface IProfileService
    {
        #region GET Methods

        /// <summary>
        /// Returns the profile of the signed-in user.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the page: the account, the contact details and whether a photo is stored.
        /// Request Flow: ProfileController.GetProfile() -> IProfileService.GetProfileAsync() -> IProfileRepository.GetProfileAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: The user and the diocese come from the token, never from the request.
        /// Repository Interaction: Calls IProfileRepository.GetProfileAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the profile; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the profile.</returns>
        Task<ResultArgs> GetProfileAsync();

        /// <summary>
        /// Returns the countries and states of the Contact Details dialog.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the country and state selects.
        /// Request Flow: ProfileController.GetOptions() -> IProfileService.GetOptionsAsync() -> IProfileRepository.GetOptionsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Two bounded lookup lists returned whole.
        /// Repository Interaction: Calls IProfileRepository.GetOptionsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the options; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the options.</returns>
        Task<ResultArgs> GetOptionsAsync();

        /// <summary>
        /// Returns the photo of the signed-in user.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the photo on the page.
        /// Request Flow: ProfileController.GetPhoto() -> IProfileService.GetPhotoAsync() -> IProfileRepository.GetPhotoFileAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Reads the file under the service file root only, in the folder of the pastor pages for a pastor role and of the staff page for every other account; a user without a photo, or a missing file, answers NotFound.
        /// Repository Interaction: Calls IProfileRepository.GetPhotoFileAsync().
        /// Response Details: Success with a FileDownloadResult (image/png or image/jpeg); UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the file.</returns>
        Task<ResultArgs> GetPhotoAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Stores an uploaded photo and records it for the signed-in user.
        /// </summary>
        /// <remarks>
        /// Purpose: The photo upload of the page.
        /// Request Flow: ProfileController.UploadPhoto() -> IProfileService.UploadPhotoAsync() -> IFileHandlerService.SaveFileAsAsync() and IProfileRepository.SetPhotoAsync().
        /// Validation Details: ProfilePhotoDTOValidator ran before the action (PNG or JPEG, at most 1 MB); the request must carry a user.
        /// Business Logic: Stores the file under a server-chosen name in the folder of the account's role (the same folder the pastor or staff form uses), records it and removes the file it replaces; the new file of a failed save is removed.
        /// Repository Interaction: Calls IProfileRepository.GetPhotoFileAsync() and IProfileRepository.SetPhotoAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; BadRequest; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The uploaded image.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UploadPhotoAsync(ProfilePhotoDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Saves the contact details of the signed-in user.
        /// </summary>
        /// <remarks>
        /// Purpose: The Contact Details dialog.
        /// Request Flow: ProfileController.UpdateContact() -> IProfileService.UpdateContactAsync() -> IProfileRepository.UpdateContactAsync().
        /// Validation Details: ContactDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome: Success with "Updated Successfully.", NotFound, or UnprocessableEntity for a country that is not valid, a state that is not in the country or a state that is required.
        /// Repository Interaction: Calls IProfileRepository.UpdateContactAsync().
        /// Response Details: Success; UnAuthorized; NotFound; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The contact details.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateContactAsync(ContactDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Removes the photo of the signed-in user.
        /// </summary>
        /// <remarks>
        /// Purpose: The Remove Photo button.
        /// Request Flow: ProfileController.RemovePhoto() -> IProfileService.RemovePhotoAsync() -> IProfileRepository.GetPhotoFileAsync(), RemovePhotoAsync() and IFileHandlerService.DeleteFile().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Clears the recorded name and removes the file; a user without a photo answers NotFound.
        /// Repository Interaction: Calls IProfileRepository.GetPhotoFileAsync() and IProfileRepository.RemovePhotoAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> RemovePhotoAsync();

        #endregion DELETE Methods
    }
}
