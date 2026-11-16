namespace CatholicConnect.Donor.Application.Contracts.Profile
{
    /// <summary>
    /// Service contract of the signed-in user's own profile (legacy profile page of a Donor or an Admin, "Edit My Profile").
    /// Acts as the business-logic layer between ProfileController and IProfileRepository. The account is always the one of the token.
    /// </summary>
    public interface IProfileService
    {
        #region GET Methods

        /// <summary>
        /// Returns the signed-in user's profile with My History.
        /// </summary>
        /// <remarks>
        /// Purpose: My Profile.
        /// Request Flow: ProfileController.Get() -> IProfileService.GetAsync() -> IProfileRepository.GetAsync().
        /// Validation Details: None.
        /// Business Logic: A deleted account is NotFound.
        /// Repository Interaction: Calls IProfileRepository.GetAsync().
        /// Response Details: ResultArgs with the profile, NotFound or InternalServerError.
        /// </remarks>
        /// <returns>ResultArgs with the profile.</returns>
        Task<ResultArgs> GetAsync();

        /// <summary>
        /// Returns the signed-in user's photo as a file.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the photo on My Profile; the browser never receives a path.
        /// Request Flow: ProfileController.GetPhoto() -> IProfileService.GetPhotoAsync() -> IProfileRepository.GetPhotoFileNameAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: None.
        /// Business Logic: No photo or a missing file is NotFound.
        /// Repository Interaction: Calls IProfileRepository.GetPhotoFileNameAsync().
        /// Response Details: ResultArgs with a FileDownloadResult, NotFound or InternalServerError.
        /// </remarks>
        /// <returns>ResultArgs with the file.</returns>
        Task<ResultArgs> GetPhotoAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Stores the signed-in user's photo, replacing the previous one.
        /// </summary>
        /// <remarks>
        /// Purpose: The photo upload of My Profile.
        /// Request Flow: ProfileController.UploadPhoto() -> IProfileService.UploadPhotoAsync() -> IFileHandlerService.SaveFileAsAsync() and IProfileRepository.SetPhotoAsync().
        /// Validation Details: ImageUploadDTOValidator ran before the action.
        /// Business Logic: Server-generated file name; the old file is deleted only after the new one is recorded.
        /// Repository Interaction: Calls IProfileRepository.SetPhotoAsync().
        /// Response Details: ResultArgs with Success, NotFound or InternalServerError.
        /// </remarks>
        /// <param name="input">The image.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UploadPhotoAsync(ImageUploadDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates the signed-in user's profile.
        /// </summary>
        /// <remarks>
        /// Purpose: Save of My Profile.
        /// Request Flow: ProfileController.Update() -> IProfileService.UpdateAsync() -> IProfileRepository.UpdateAsync().
        /// Validation Details: ProfileDTOValidator ran before the action.
        /// Business Logic: The outcome of the procedure decides the answer.
        /// Repository Interaction: Calls IProfileRepository.UpdateAsync().
        /// Response Details: ResultArgs with Success, NotFound, UnprocessableEntity or InternalServerError.
        /// </remarks>
        /// <param name="input">The profile.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateAsync(ProfileDTO input);

        #endregion PUT Methods
    }
}
