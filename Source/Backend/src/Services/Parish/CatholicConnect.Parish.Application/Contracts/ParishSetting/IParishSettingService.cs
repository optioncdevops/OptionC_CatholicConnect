namespace CatholicConnect.Parish.Application.Contracts.ParishSetting
{
    /// <summary>
    /// Service contract for the General Settings page of the Parish microservice (code prefixes, the public registration switch and the banner images
    /// of the signed-in user's parish). Acts as the business-logic layer between ParishSettingController and IParishSettingRepository.
    /// Responsibility:
    /// - Declares the read, save, banner read, upload and delete methods and wraps every outcome in ResultArgs with an explicit status code and message.
    /// </summary>
    public interface IParishSettingService
    {
        #region GET Methods

        /// <summary>
        /// Returns the settings and the banners of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the General Settings page.
        /// Request Flow: ParishSettingController.GetSetting() -> IParishSettingService.GetSettingAsync() -> IParishSettingRepository.GetSettingAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A deleted parish answers NotFound with "No Record Found.".
        /// Repository Interaction: Calls IParishSettingRepository.GetSettingAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the settings; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the settings and banners.</returns>
        Task<ResultArgs> GetSettingAsync();

        /// <summary>
        /// Returns one banner of the parish as an image file.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the banners on the General Settings page (and later the dashboard); the browser never receives a path.
        /// Request Flow: ParishSettingController.GetBanner() -> IParishSettingService.GetBannerAsync() -> IParishSettingRepository.GetBannerFileAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Reads the file under the service file root only; a banner of another parish, or a missing file, answers NotFound.
        /// Repository Interaction: Calls IParishSettingRepository.GetBannerFileAsync().
        /// Response Details: Success with a FileDownloadResult (image/png or image/jpeg); UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="bannerId">The banner identifier.</param>
        /// <returns>ResultArgs containing the file.</returns>
        Task<ResultArgs> GetBannerAsync(int bannerId);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Stores an uploaded banner image and records it for the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The banner upload of the General Settings page.
        /// Request Flow: ParishSettingController.SaveBanner() -> IParishSettingService.AddBannerAsync() -> IFileHandlerService.SaveFileAsAsync() and IParishSettingRepository.AddBannerAsync().
        /// Validation Details: BannerDTOValidator ran before the action (PNG or JPEG, at most 2 MB); the request must carry a user.
        /// Business Logic: Stores the file under a server-chosen name in the banner folder, then records it; the file of a refused or failed insert is removed.
        /// Repository Interaction: Calls IParishSettingRepository.AddBannerAsync().
        /// Response Details: Created with the new id and "Saved Successfully."; UnAuthorized; NotFound; Conflict when the parish already has the most banners allowed; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The uploaded image.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> AddBannerAsync(BannerDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Saves the settings of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the General Settings form.
        /// Request Flow: ParishSettingController.SaveSetting() -> IParishSettingService.SaveSettingAsync() -> IParishSettingRepository.SaveSettingAsync().
        /// Validation Details: ParishSettingDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome: Success with "Updated Successfully.", NotFound for a deleted parish.
        /// Repository Interaction: Calls IParishSettingRepository.SaveSettingAsync().
        /// Response Details: Success; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The settings.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SaveSettingAsync(ParishSettingDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a banner of the parish and its file.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of a banner on the General Settings page.
        /// Request Flow: ParishSettingController.DeleteBanner() -> IParishSettingService.DeleteBannerAsync() -> IParishSettingRepository.DeleteBannerAsync() and IFileHandlerService.DeleteFile().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Deletes the row first, then the file it named; a file that cannot be removed is logged and does not fail the delete.
        /// Repository Interaction: Calls IParishSettingRepository.DeleteBannerAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="bannerId">The banner identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteBannerAsync(int bannerId);

        #endregion DELETE Methods
    }
}
