namespace CatholicConnect.Diocese.Application.Contracts.DioceseSetting
{
    /// <summary>
    /// Service contract for the General Settings page of the Diocese microservice.
    /// Responsibility:
    /// - Declares the settings, banner, logo and signature operations of the signed-in user's diocese and wraps every outcome in ResultArgs.
    /// </summary>
    public interface IDioceseSettingService
    {
        #region GET Methods

        /// <summary>
        /// Returns the settings and the banners of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the General Settings page.
        /// Request Flow: DioceseSettingController.GetSetting() -> IDioceseSettingService.GetSettingAsync() -> IDioceseSettingRepository.GetSettingAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A deleted diocese answers NotFound.
        /// Repository Interaction: Calls IDioceseSettingRepository.GetSettingAsync().
        /// Response Details: Success with the settings; UnAuthorized; NotFound; InternalServerError.
        /// </remarks>
        /// <returns>ResultArgs containing the settings and banners.</returns>
        Task<ResultArgs> GetSettingAsync();

        /// <summary>
        /// Returns the branding of the signed-in user's diocese: the logo image and the banner list.
        /// </summary>
        /// <remarks>
        /// Purpose: Let every page of the portal show the diocese logo (header, report prints) and banners (dashboard) without the General Settings right.
        /// Request Flow: DioceseBrandingController.GetBranding() -> IDioceseSettingService.GetBrandingAsync() -> IDioceseSettingRepository.GetSettingAsync(), GetImageFilesAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A deleted diocese answers NotFound; a logo whose file is missing is left out (logged) and the answer is still Success.
        /// Repository Interaction: Calls IDioceseSettingRepository.GetSettingAsync() and, when the diocese has a logo, GetImageFilesAsync().
        /// Response Details: Success with a DioceseBrandingResult; UnAuthorized; NotFound; InternalServerError.
        /// </remarks>
        /// <returns>ResultArgs containing the logo and the banners.</returns>
        Task<ResultArgs> GetBrandingAsync();

        /// <summary>
        /// Returns one banner of the diocese as an image file.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the banners on the General Settings page and on the dashboard; the browser never receives a path.
        /// Request Flow: DioceseSettingController.GetBanner() or DioceseBrandingController.GetBanner() -> IDioceseSettingService.GetBannerAsync() -> IDioceseSettingRepository.GetBannerFileAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Reads the file under the service file root only; a banner of another diocese, or a missing file, answers NotFound.
        /// Repository Interaction: Calls IDioceseSettingRepository.GetBannerFileAsync().
        /// Response Details: Success with a FileDownloadResult; UnAuthorized; NotFound; InternalServerError.
        /// </remarks>
        /// <param name="bannerId">The banner identifier.</param>
        /// <returns>ResultArgs containing the file.</returns>
        Task<ResultArgs> GetBannerAsync(int bannerId);

        /// <summary>
        /// Returns the diocese logo as an image file.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the logo on the General Settings page and, later, in the header.
        /// Request Flow: DioceseSettingController.GetLogo() -> IDioceseSettingService.GetLogoAsync() -> IDioceseSettingRepository.GetImageFilesAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A diocese without a logo, or a missing file, answers NotFound.
        /// Repository Interaction: Calls IDioceseSettingRepository.GetImageFilesAsync().
        /// Response Details: Success with a FileDownloadResult; UnAuthorized; NotFound; InternalServerError.
        /// </remarks>
        /// <returns>ResultArgs containing the file.</returns>
        Task<ResultArgs> GetLogoAsync();

        /// <summary>
        /// Returns the digital signature as an image file.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the digital signature on the General Settings page.
        /// Request Flow: DioceseSettingController.GetSignature() -> IDioceseSettingService.GetSignatureAsync() -> IDioceseSettingRepository.GetImageFilesAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A diocese without a signature, or a missing file, answers NotFound.
        /// Repository Interaction: Calls IDioceseSettingRepository.GetImageFilesAsync().
        /// Response Details: Success with a FileDownloadResult; UnAuthorized; NotFound; InternalServerError.
        /// </remarks>
        /// <returns>ResultArgs containing the file.</returns>
        Task<ResultArgs> GetSignatureAsync();

        /// <summary>
        /// Returns the time zone of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Time Zone field of General Settings.
        /// Request Flow: DioceseSettingController.GetTimeZone() -> IDioceseSettingService.GetTimeZoneAsync() -> IDioceseSettingRepository.GetTimeZoneAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A diocese without a zone answers TimeZoneId null (nothing is assumed).
        /// Repository Interaction: Calls IDioceseSettingRepository.GetTimeZoneAsync().
        /// Response Details: ResultArgs with a DioceseTimeZoneResult, UnAuthorized, NotFound or InternalServerError.
        /// </remarks>
        /// <returns>ResultArgs containing the zone.</returns>
        Task<ResultArgs> GetTimeZoneAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Stores an uploaded banner image and records it for the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The banner upload of the General Settings page.
        /// Request Flow: DioceseSettingController.SaveBanner() -> IDioceseSettingService.AddBannerAsync() -> IFileHandlerService.SaveFileAsAsync() and IDioceseSettingRepository.AddBannerAsync().
        /// Validation Details: DioceseBannerDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Stores the file under a server-chosen name, then records it; the file of a refused or failed insert is removed.
        /// Repository Interaction: Calls IDioceseSettingRepository.AddBannerAsync().
        /// Response Details: Created with the new id; UnAuthorized; NotFound; Conflict at the banner limit; InternalServerError.
        /// </remarks>
        /// <param name="input">The uploaded image.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> AddBannerAsync(DioceseBannerDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Saves the settings of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the General Settings form.
        /// Request Flow: DioceseSettingController.SaveSetting() -> IDioceseSettingService.SaveSettingAsync() -> IDioceseSettingRepository.SaveSettingAsync().
        /// Validation Details: DioceseSettingDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome: Success, or NotFound for a deleted diocese.
        /// Repository Interaction: Calls IDioceseSettingRepository.SaveSettingAsync().
        /// Response Details: Success; UnAuthorized; NotFound; InternalServerError.
        /// </remarks>
        /// <param name="input">The settings.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SaveSettingAsync(DioceseSettingDTO input);

        /// <summary>
        /// Stores an uploaded logo and records it for the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The logo upload of the General Settings page.
        /// Request Flow: DioceseSettingController.SaveLogo() -> IDioceseSettingService.SaveLogoAsync() -> IFileHandlerService.SaveFileAsAsync() and IDioceseSettingRepository.SaveLogoAsync().
        /// Validation Details: DioceseLogoDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Stores the file under a server-chosen name, records it and removes the file it replaces; the new file of a failed save is removed.
        /// Repository Interaction: Calls IDioceseSettingRepository.SaveLogoAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; NotFound; InternalServerError.
        /// </remarks>
        /// <param name="input">The uploaded image.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SaveLogoAsync(DioceseLogoDTO input);

        /// <summary>
        /// Stores an uploaded digital signature and records it for the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The digital signature upload of the General Settings page.
        /// Request Flow: DioceseSettingController.SaveSignature() -> IDioceseSettingService.SaveSignatureAsync() -> IFileHandlerService.SaveFileAsAsync() and IDioceseSettingRepository.SaveSignatureAsync().
        /// Validation Details: DioceseLogoDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Stores the file under a server-chosen name, records it and removes the file it replaces; the new file of a failed save is removed.
        /// Repository Interaction: Calls IDioceseSettingRepository.SaveSignatureAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; NotFound; InternalServerError.
        /// </remarks>
        /// <param name="input">The uploaded image.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SaveSignatureAsync(DioceseSignatureDTO input);

        /// <summary>
        /// Saves the time zone of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Time Zone field of General Settings.
        /// Request Flow: DioceseSettingController.SaveTimeZone() -> IDioceseSettingService.SaveTimeZoneAsync() -> IDioceseSettingRepository.SaveTimeZoneAsync().
        /// Validation Details: The request must carry a user; the validator allows only the seven USA zones.
        /// Business Logic: Stores the IANA id; existing timestamps are never changed (they stay UTC).
        /// Repository Interaction: Calls IDioceseSettingRepository.SaveTimeZoneAsync().
        /// Response Details: ResultArgs with Success, UnAuthorized, NotFound or InternalServerError.
        /// </remarks>
        /// <param name="input">The zone.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SaveTimeZoneAsync(DioceseTimeZoneDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a banner of the diocese and its file.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of a banner on the General Settings page.
        /// Request Flow: DioceseSettingController.DeleteBanner() -> IDioceseSettingService.DeleteBannerAsync() -> IDioceseSettingRepository.DeleteBannerAsync() and IFileHandlerService.DeleteFile().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Deletes the row first, then the file it named; a file that cannot be removed is logged and does not fail the delete.
        /// Repository Interaction: Calls IDioceseSettingRepository.DeleteBannerAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; NotFound; InternalServerError.
        /// </remarks>
        /// <param name="bannerId">The banner identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteBannerAsync(int bannerId);

        /// <summary>
        /// Removes the logo of the diocese and its file.
        /// </summary>
        /// <remarks>
        /// Purpose: The Remove button of the logo card on the General Settings page.
        /// Request Flow: DioceseSettingController.DeleteLogo() -> IDioceseSettingService.DeleteLogoAsync() -> IDioceseSettingRepository.DeleteLogoAsync() and IFileHandlerService.DeleteFile().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Clears dbo.Diocese.LogoFileName first, then deletes the file it named from DioceseFilePaths.LogoFolder; a diocese without a logo answers NotFound; a file that cannot be removed is
        /// logged and does not fail the delete.
        /// Repository Interaction: Calls IDioceseSettingRepository.DeleteLogoAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteLogoAsync();

        /// <summary>
        /// Removes the digital signature of the diocese and its file.
        /// </summary>
        /// <remarks>
        /// Purpose: The Remove button of the digital signature card on the General Settings page.
        /// Request Flow: DioceseSettingController.DeleteSignature() -> IDioceseSettingService.DeleteSignatureAsync() -> IDioceseSettingRepository.DeleteSignatureAsync() and IFileHandlerService.DeleteFile().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Clears Diocese.DioceseSetting.SignatureFileName first, then deletes the file it named from DioceseFilePaths.SignatureFolder; a diocese without a digital signature answers NotFound; a file that cannot be removed is
        /// logged and does not fail the delete.
        /// Repository Interaction: Calls IDioceseSettingRepository.DeleteSignatureAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteSignatureAsync();

        #endregion DELETE Methods
    }
}
