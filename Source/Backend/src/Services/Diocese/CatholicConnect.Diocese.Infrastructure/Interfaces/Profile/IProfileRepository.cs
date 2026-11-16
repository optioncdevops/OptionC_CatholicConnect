namespace CatholicConnect.Diocese.Infrastructure.Interfaces.Profile
{
    /// <summary>
    /// Repository interface for the My Profile page of the Diocese microservice.
    /// Repository Responsibility:
    /// - Declares the Diocese.usp_Profile_Manage calls used by ProfileService; the user and the diocese are always the signed-in user's; only Result DTOs leave this layer.
    /// </summary>
    public interface IProfileRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the profile of the signed-in user.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the page: the account, the contact details and whether a photo is stored.
        /// Request Flow: IProfileService.GetProfileAsync() -> IProfileRepository.GetProfileAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The user is UserContextData.UserId and the diocese UserContextData.DioceseId; the contact columns are null until saved.
        /// Repository Interaction: Runs StoredProcedure.ProfileManage with ActionId DefaultNumber.One (get) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The profile, or null when the account does not exist.
        /// </remarks>
        /// <returns>The profile, or null.</returns>
        Task<ProfileResult?> GetProfileAsync();

        /// <summary>
        /// Reads the countries and states of the Contact Details dialog.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the country and state selects.
        /// Request Flow: IProfileService.GetOptionsAsync() -> IProfileRepository.GetOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Two bounded lookup lists returned whole.
        /// Repository Interaction: Runs StoredProcedure.ProfileManage with ActionId DefaultNumber.Five (options) through IDapperHandler.QueryMultipleAsync (countries, then states).
        /// Response Details: The countries and the states.
        /// </remarks>
        /// <returns>The options.</returns>
        Task<ProfileOptionsResult> GetOptionsAsync();

        /// <summary>
        /// Reads the stored photo file name and the primary role of the signed-in user.
        /// </summary>
        /// <remarks>
        /// Purpose: Find the photo to serve, and the folder it lives in (the role decides it), before storing a new one.
        /// Request Flow: IProfileService.GetPhotoAsync() / UploadPhotoAsync() -> IProfileRepository.GetPhotoFileAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The user is UserContextData.UserId; the file name is null when there is no photo.
        /// Repository Interaction: Runs StoredProcedure.ProfileManage with ActionId DefaultNumber.Four (photo file name) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The file name and the role, or null when the account does not exist.
        /// </remarks>
        /// <returns>The photo file and the role, or null.</returns>
        Task<ProfilePhotoFileResult?> GetPhotoFileAsync();

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves the contact details of the signed-in user.
        /// </summary>
        /// <remarks>
        /// Purpose: The Contact Details dialog.
        /// Request Flow: IProfileService.UpdateContactAsync() -> IProfileRepository.UpdateContactAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only; the DTO was validated before the action ran.
        /// Business Logic: Passes UserContextData.UserId, DioceseId and UpdatedBy; the procedure checks the countries and states and writes the contact columns of Diocese.Person only.
        /// Repository Interaction: Runs StoredProcedure.ProfileManage with ActionId DefaultNumber.Two (save contact) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a ProfileSaveStatus.
        /// </remarks>
        /// <param name="input">The contact details.</param>
        /// <returns>The outcome of the save.</returns>
        Task<ProfileSaveResult> UpdateContactAsync(ContactDTO input);

        /// <summary>
        /// Records the stored file name of the photo of the signed-in user.
        /// </summary>
        /// <remarks>
        /// Purpose: The photo upload.
        /// Request Flow: IProfileService.UploadPhotoAsync() -> IProfileRepository.SetPhotoAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only; the file was validated before the action ran.
        /// Business Logic: Passes UserContextData.UserId, DioceseId and UpdatedBy; the procedure returns the file it replaced so the service can remove it.
        /// Repository Interaction: Runs StoredProcedure.ProfileManage with ActionId DefaultNumber.Three (set photo) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the result and the previous file name.
        /// </remarks>
        /// <param name="photoFileName">The server-chosen file name.</param>
        /// <returns>The outcome and the replaced file name.</returns>
        Task<ProfilePhotoSaveResult> SetPhotoAsync(string photoFileName);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Clears the photo of the signed-in user.
        /// </summary>
        /// <remarks>
        /// Purpose: The Remove Photo button.
        /// Request Flow: IProfileService.RemovePhotoAsync() -> IProfileRepository.RemovePhotoAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes UserContextData.UserId, DioceseId and UpdatedBy; the procedure returns the file that was recorded so the service can remove it.
        /// Repository Interaction: Runs StoredProcedure.ProfileManage with ActionId DefaultNumber.Six (remove photo) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the result and the removed file name.
        /// </remarks>
        /// <returns>The outcome and the removed file name.</returns>
        Task<ProfilePhotoSaveResult> RemovePhotoAsync();

        #endregion DELETE Methods
    }
}
