namespace CatholicConnect.Parish.Infrastructure.Interfaces.Profile
{
    /// <summary>
    /// Repository interface for the My Profile page of the Parish microservice.
    /// Repository Responsibility:
    /// - Declares the Parish.usp_Profile_Manage calls used by ProfileService; the user is always the signed-in one; only Result DTOs leave this layer.
    /// </summary>
    public interface IProfileRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the profile of the signed-in user.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the My Profile page.
        /// Request Flow: IProfileService.GetProfileAsync() -> IProfileRepository.GetProfileAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A user without a profile row answers the account with empty contact details; a deleted user answers null.
        /// Repository Interaction: Runs StoredProcedure.ProfileManage with ActionId DefaultNumber.One (get) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The profile, or null.
        /// </remarks>
        /// <returns>The profile or null.</returns>
        Task<ProfileResult?> GetProfileAsync();

        /// <summary>
        /// Reads the countries and states of the Contact Details dialog.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Country and State selects.
        /// Request Flow: IProfileService.GetOptionsAsync() -> IProfileRepository.GetOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The active countries with HasStates and every active state with its country; bounded lists returned whole.
        /// Repository Interaction: Runs StoredProcedure.ProfileManage with ActionId DefaultNumber.Five (options) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The countries and the states.
        /// </remarks>
        /// <returns>The lists.</returns>
        Task<ProfileOptionsResult> GetOptionsAsync();

        /// <summary>
        /// Reads the stored photo file name of the signed-in user.
        /// </summary>
        /// <remarks>
        /// Purpose: Serve the photo.
        /// Request Flow: IProfileService.GetPhotoAsync() -> IProfileRepository.GetPhotoFileNameAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A user without a photo gives null.
        /// Repository Interaction: Runs StoredProcedure.ProfileManage with ActionId DefaultNumber.Four (photo file name) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The file name, or null.
        /// </remarks>
        /// <returns>The file name or null.</returns>
        Task<string?> GetPhotoFileNameAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Stores a new e-mail change code of the signed-in user for the new e-mail.
        /// </summary>
        /// <remarks>
        /// Purpose: The Send OTP button of the Change Email dialog.
        /// Request Flow: IProfileService.SendEmailChangeCodeAsync() -> IProfileRepository.SaveEmailChangeCodeAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.UserId as the user; only a hash of the code is stored; an e-mail another account uses and a resend within the wait are refused.
        /// Repository Interaction: Runs StoredProcedure.ProfileEmailChangeManage with ActionId DefaultNumber.One (send code) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a ProfileEmailStatus.
        /// </remarks>
        /// <param name="input">The new e-mail.</param>
        /// <param name="code">The code the service mails.</param>
        /// <returns>The outcome of the save.</returns>
        Task<ProfileSaveResult> SaveEmailChangeCodeAsync(SendEmailChangeCodeDTO input, string code);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Saves the contact details of the signed-in user.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Contact Details dialog.
        /// Request Flow: IProfileService.UpdateContactAsync() -> IProfileRepository.UpdateContactAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.UserId as the user and the updater; the procedure checks the countries and states and copies the mailing address when the physical one is the same.
        /// Repository Interaction: Runs StoredProcedure.ProfileManage with ActionId DefaultNumber.Two (save contact) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a ProfileSaveStatus.
        /// </remarks>
        /// <param name="input">The contact details.</param>
        /// <returns>The outcome of the save.</returns>
        Task<ProfileSaveResult> UpdateContactAsync(ContactDTO input);

        /// <summary>
        /// Changes the sign-in e-mail of the signed-in user when the code mailed to it is right.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Change Email dialog.
        /// Request Flow: IProfileService.ChangeEmailAsync() -> IProfileRepository.ChangeEmailAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.UserId as the user and the updater; the procedure checks the code for this e-mail (expiry, tries) and that no other account uses the e-mail.
        /// Repository Interaction: Runs StoredProcedure.ProfileEmailChangeManage with ActionId DefaultNumber.Two (verify and change) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a ProfileEmailStatus.
        /// </remarks>
        /// <param name="input">The new e-mail and the code.</param>
        /// <returns>The outcome of the change.</returns>
        Task<ProfileSaveResult> ChangeEmailAsync(ChangeEmailDTO input);

        /// <summary>
        /// Saves only the mobile number of the signed-in user.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Change Number dialog.
        /// Request Flow: IProfileService.UpdateMobileAsync() -> IProfileRepository.UpdateMobileAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.UserId as the user and the updater; the addresses are not touched.
        /// Repository Interaction: Runs StoredProcedure.ProfileUpdateMobile through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a ProfileSaveStatus (Done or NotFound).
        /// </remarks>
        /// <param name="input">The mobile number.</param>
        /// <returns>The outcome of the save.</returns>
        Task<ProfileSaveResult> UpdateMobileAsync(MobileDTO input);

        /// <summary>
        /// Records a photo the service has stored for the signed-in user.
        /// </summary>
        /// <remarks>
        /// Purpose: The photo upload of My Profile.
        /// Request Flow: IProfileService.UploadPhotoAsync() -> IProfileRepository.SetPhotoAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.UserId; the procedure keeps the new name and answers the previous one for the file cleanup.
        /// Repository Interaction: Runs StoredProcedure.ProfileManage with ActionId DefaultNumber.Three (set photo) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row with the previous file name.
        /// </remarks>
        /// <param name="photoFileName">The name the service stored the photo under.</param>
        /// <returns>The outcome of the save.</returns>
        Task<ProfilePhotoSaveResult> SetPhotoAsync(string photoFileName);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Removes the photo of the signed-in user.
        /// </summary>
        /// <remarks>
        /// Purpose: The remove photo action of My Profile.
        /// Request Flow: IProfileService.RemovePhotoAsync() -> IProfileRepository.RemovePhotoAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes UserContextData.UserId; the procedure clears the name and answers it for the file cleanup, or 0 when there is none.
        /// Repository Interaction: Runs StoredProcedure.ProfileManage with ActionId DefaultNumber.Six (remove photo) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row with the removed file name.
        /// </remarks>
        /// <returns>The outcome of the removal.</returns>
        Task<ProfilePhotoSaveResult> RemovePhotoAsync();

        #endregion DELETE Methods
    }
}
