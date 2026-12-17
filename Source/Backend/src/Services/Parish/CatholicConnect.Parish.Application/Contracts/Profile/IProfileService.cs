namespace CatholicConnect.Parish.Application.Contracts.Profile
{
    /// <summary>
    /// Service contract for the My Profile page of the Parish microservice (the signed-in user's own account, contact details and photo).
    /// Acts as the business-logic layer between ProfileController and IProfileRepository.
    /// Responsibility:
    /// - Declares the read, options, photo read, contact save, photo upload and photo removal methods and wraps every outcome in ResultArgs with an explicit status code and message.
    /// </summary>
    public interface IProfileService
    {
        #region GET Methods

        /// <summary>
        /// Returns the profile of the signed-in user.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the My Profile page.
        /// Request Flow: ProfileController.GetProfile() -> IProfileService.GetProfileAsync() -> IProfileRepository.GetProfileAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A deleted user answers NotFound with "No Record Found.".
        /// Repository Interaction: Calls IProfileRepository.GetProfileAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the profile; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the profile.</returns>
        Task<ResultArgs> GetProfileAsync();

        /// <summary>
        /// Returns the countries and states of the Contact Details dialog.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Country and State selects.
        /// Request Flow: ProfileController.GetOptions() -> IProfileService.GetOptionsAsync() -> IProfileRepository.GetOptionsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Bounded reference lists returned whole.
        /// Repository Interaction: Calls IProfileRepository.GetOptionsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the lists; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the lists.</returns>
        Task<ResultArgs> GetOptionsAsync();

        /// <summary>
        /// Returns the photo of the signed-in user as an image file.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the photo on the My Profile page; the browser never receives a path.
        /// Request Flow: ProfileController.GetPhoto() -> IProfileService.GetPhotoAsync() -> IProfileRepository.GetPhotoFileNameAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Reads the file under the service file root only; a user without a photo, or a missing file, answers NotFound.
        /// Repository Interaction: Calls IProfileRepository.GetPhotoFileNameAsync().
        /// Response Details: Success with a FileDownloadResult (image/png or image/jpeg); UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the file.</returns>
        Task<ResultArgs> GetPhotoAsync();

        /// <summary>
        /// Returns the photo the page header shows for the signed-in user as an image file.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the uploaded photo next to the name in the header for every role; the browser never receives a path.
        /// Request Flow: ProfileController.GetAccountPhoto() -> IProfileService.GetAccountPhotoAsync() -> IMemberProfileRepository.GetPhotoFileNameAsync(), IProfileRepository.GetPhotoFileNameAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A parishioner (ParishRoleIds.Member) uploads the photo of the member record and the staff the photo of the account, so the member photo comes first for
        /// a parishioner and the account photo first for every other role; the other one is used when the first is not there.
        /// Repository Interaction: Calls IMemberProfileRepository.GetPhotoFileNameAsync() (the own member) and IProfileRepository.GetPhotoFileNameAsync().
        /// Response Details: Success with a FileDownloadResult (image/png or image/jpeg); UnAuthorized; NotFound (neither photo); InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the file.</returns>
        Task<ResultArgs> GetAccountPhotoAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Stores an uploaded photo for the signed-in user, replacing the previous one.
        /// </summary>
        /// <remarks>
        /// Purpose: The photo upload of My Profile.
        /// Request Flow: ProfileController.UploadPhoto() -> IProfileService.UploadPhotoAsync() -> IFileHandlerService.SaveFileAsAsync() and IProfileRepository.SetPhotoAsync().
        /// Validation Details: ProfilePhotoDTOValidator ran before the action (PNG or JPEG, at most 1 MB); the request must carry a user.
        /// Business Logic: Stores the file under a server-chosen name in the photo folder, records it, then removes the previous file; the file of a failed save is removed.
        /// Repository Interaction: Calls IProfileRepository.SetPhotoAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; BadRequest; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The uploaded photo.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UploadPhotoAsync(ProfilePhotoDTO input);

        /// <summary>
        /// Mails a one-time code to the new sign-in e-mail of the signed-in user.
        /// </summary>
        /// <remarks>
        /// Purpose: The Send OTP button of the Change Email dialog.
        /// Request Flow: ProfileController.SendEmailChangeCode() -> IProfileService.SendEmailChangeCodeAsync() -> IProfileRepository.SaveEmailChangeCodeAsync() and ISmtpMailService.
        /// Validation Details: SendEmailChangeCodeDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Six random digits are stored as a hash (valid ProfileLimits.EmailCodeMinutes) and mailed to the new e-mail; the code is never returned.
        /// Repository Interaction: Calls IProfileRepository.GetProfileAsync() and SaveEmailChangeCodeAsync().
        /// Response Details: Success; CustomMessage when the mail was not sent; UnAuthorized; NotFound; Conflict (e-mail in use); UnprocessableEntity (same e-mail,
        /// resend too soon); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The new e-mail.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SendEmailChangeCodeAsync(SendEmailChangeCodeDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Saves the contact details of the signed-in user.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Contact Details dialog.
        /// Request Flow: ProfileController.UpdateContact() -> IProfileService.UpdateContactAsync() -> IProfileRepository.UpdateContactAsync().
        /// Validation Details: ContactDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome: Success with "Updated Successfully.", NotFound, UnprocessableEntity for a country or state that is not valid.
        /// Repository Interaction: Calls IProfileRepository.UpdateContactAsync().
        /// Response Details: Success; UnAuthorized; NotFound; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The contact details.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateContactAsync(ContactDTO input);

        /// <summary>
        /// Changes the sign-in e-mail of the signed-in user.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Change Email dialog.
        /// Request Flow: ProfileController.ChangeEmail() -> IProfileService.ChangeEmailAsync() -> IProfileRepository.ChangeEmailAsync().
        /// Validation Details: ChangeEmailDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The procedure checks the code mailed to this e-mail and that no other account uses the e-mail; the CFR user worker pushes the new e-mail.
        /// Repository Interaction: Calls IProfileRepository.ChangeEmailAsync().
        /// Response Details: Success; UnAuthorized; NotFound; UnprocessableEntity (code expired, wrong or too many tries); Conflict (e-mail in use); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The new e-mail and the code.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> ChangeEmailAsync(ChangeEmailDTO input);

        /// <summary>
        /// Saves only the mobile number of the signed-in user.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Change Number dialog.
        /// Request Flow: ProfileController.UpdateMobile() -> IProfileService.UpdateMobileAsync() -> IProfileRepository.UpdateMobileAsync().
        /// Validation Details: MobileDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome; the addresses are not touched.
        /// Repository Interaction: Calls IProfileRepository.UpdateMobileAsync().
        /// Response Details: Success; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The mobile number.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateMobileAsync(MobileDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Removes the photo of the signed-in user and its file.
        /// </summary>
        /// <remarks>
        /// Purpose: The remove photo action of My Profile.
        /// Request Flow: ProfileController.RemovePhoto() -> IProfileService.RemovePhotoAsync() -> IProfileRepository.RemovePhotoAsync() and IFileHandlerService.DeleteFile().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Clears the row first, then the file it named; a file that cannot be removed is logged and does not fail the action.
        /// Repository Interaction: Calls IProfileRepository.RemovePhotoAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; NotFound when there is no photo; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> RemovePhotoAsync();

        #endregion DELETE Methods
    }
}
