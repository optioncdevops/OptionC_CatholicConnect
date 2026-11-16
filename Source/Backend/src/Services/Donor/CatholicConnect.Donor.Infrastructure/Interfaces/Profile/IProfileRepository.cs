namespace CatholicConnect.Donor.Infrastructure.Interfaces.Profile
{
    /// <summary>
    /// Repository interface of the signed-in user's own profile (Donor.usp_Profile_Manage).
    /// Repository Responsibility:
    /// - Declares the procedure calls used by ProfileService; the account is always UserContextData.UserId, never an input.
    /// </summary>
    public interface IProfileRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns the signed-in user's profile.
        /// </summary>
        /// <remarks>
        /// Purpose: My Profile.
        /// Request Flow: ProfileService.GetAsync() -> IProfileRepository.GetAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The account of the token.
        /// Repository Interaction: Donor.usp_Profile_Manage ActionId DefaultNumber.Four.
        /// Response Details: The profile, or null when the account is deleted.
        /// </remarks>
        /// <returns>The profile, or null.</returns>
        Task<DonorProfileResult?> GetAsync();

        /// <summary>
        /// Returns the stored photo file name of the signed-in user.
        /// </summary>
        /// <remarks>
        /// Purpose: The photo download of My Profile.
        /// Request Flow: ProfileService.GetPhotoAsync() -> IProfileRepository.GetPhotoFileNameAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The account of the token.
        /// Repository Interaction: Donor.usp_Profile_Manage ActionId DefaultNumber.Four (column FileName).
        /// Response Details: The file name row, or null when the account is deleted.
        /// </remarks>
        /// <returns>The file name row, or null.</returns>
        Task<StoredFileResult?> GetPhotoFileNameAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Records the stored photo file name of the signed-in user.
        /// </summary>
        /// <remarks>
        /// Purpose: The photo upload of My Profile.
        /// Request Flow: ProfileService.UploadPhotoAsync() -> IProfileRepository.SetPhotoAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The account of the token.
        /// Repository Interaction: Donor.usp_Profile_Manage ActionId DefaultNumber.Six.
        /// Response Details: The outcome and the file name it replaced.
        /// </remarks>
        /// <param name="fileName">The server-generated file name.</param>
        /// <returns>The outcome.</returns>
        Task<DonorPhotoResult> SetPhotoAsync(string fileName);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates the signed-in user's profile.
        /// </summary>
        /// <remarks>
        /// Purpose: Save of My Profile.
        /// Request Flow: ProfileService.UpdateAsync() -> IProfileRepository.UpdateAsync() -> SQL Server.
        /// Validation Details: None; the DTO was validated before the action ran.
        /// Business Logic: The account of the token; the e-mail is not changed.
        /// Repository Interaction: Donor.usp_Profile_Manage ActionId DefaultNumber.Two.
        /// Response Details: The outcome.
        /// </remarks>
        /// <param name="input">The profile.</param>
        /// <returns>The outcome.</returns>
        Task<DonorSaveResult> UpdateAsync(ProfileDTO input);

        #endregion PUT Methods
    }
}
