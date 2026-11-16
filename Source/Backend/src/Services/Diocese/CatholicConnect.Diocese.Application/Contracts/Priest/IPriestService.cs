namespace CatholicConnect.Diocese.Application.Contracts.Priest
{
    /// <summary>
    /// Service contract for the Pastors screens of the Diocese microservice.
    /// Service Responsibility:
    /// - Declares the use cases of the pastor list, the add and edit form, the delete, and the photo and signature of a pastor; every method answers a ResultArgs.
    /// </summary>
    public interface IPriestService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the diocese's pastors.
        /// </summary>
        /// <remarks>
        /// Purpose: The Pastors Details list.
        /// Request Flow: PriestController.GetPriests() -> IPriestService.GetPriestListAsync() -> IPriestRepository.GetPriestListAsync().
        /// Validation Details: PriestQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes paging, search and sort on as given.
        /// Repository Interaction: Calls IPriestRepository.GetPriestListAsync().
        /// Response Details: Success with the page; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="query">Paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetPriestListAsync(PriestQueryDTO query);

        /// <summary>
        /// Returns one pastor with the sacraments, education, formation and history.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Edit Pastor form.
        /// Request Flow: PriestController.GetPriest() -> IPriestService.GetPriestByIdAsync() -> IPriestRepository.GetPriestByIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Fills the experience text of every posting; a person of another diocese answers NotFound.
        /// Repository Interaction: Calls IPriestRepository.GetPriestByIdAsync().
        /// Response Details: Success with the pastor; UnAuthorized; NotFound; InternalServerError.
        /// </remarks>
        /// <param name="id">The pastor identifier.</param>
        /// <returns>ResultArgs containing the pastor.</returns>
        Task<ResultArgs> GetPriestByIdAsync(int id);

        /// <summary>
        /// Returns the lists of the Add and Edit Pastor form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the selects of the form.
        /// Request Flow: PriestController.GetPriestOptions() -> IPriestService.GetPriestOptionsAsync() -> IPriestRepository.GetPriestOptionsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: None.
        /// Repository Interaction: Calls IPriestRepository.GetPriestOptionsAsync().
        /// Response Details: Success with the lists; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <returns>ResultArgs containing the lists.</returns>
        Task<ResultArgs> GetPriestOptionsAsync();

        /// <summary>
        /// Returns the photo of a pastor.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the photo on the form.
        /// Request Flow: PriestController.GetPriestPhoto() -> IPriestService.GetPhotoAsync() -> IPriestRepository.GetFileNamesAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Reads the file under the service file root only; a pastor without a photo, or a missing file, answers NotFound.
        /// Repository Interaction: Calls IPriestRepository.GetFileNamesAsync().
        /// Response Details: Success with a FileDownloadResult; UnAuthorized; NotFound; InternalServerError.
        /// </remarks>
        /// <param name="id">The pastor identifier.</param>
        /// <returns>ResultArgs containing the file.</returns>
        Task<ResultArgs> GetPhotoAsync(int id);

        /// <summary>
        /// Returns the signature of a pastor.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the signature on the form.
        /// Request Flow: PriestController.GetPriestSignature() -> IPriestService.GetSignatureAsync() -> IPriestRepository.GetFileNamesAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Reads the file under the service file root only; a pastor without a signature, or a missing file, answers NotFound.
        /// Repository Interaction: Calls IPriestRepository.GetFileNamesAsync().
        /// Response Details: Success with a FileDownloadResult; UnAuthorized; NotFound; InternalServerError.
        /// </remarks>
        /// <param name="id">The pastor identifier.</param>
        /// <returns>ResultArgs containing the file.</returns>
        Task<ResultArgs> GetSignatureAsync(int id);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a pastor.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: PriestController.SavePriest() -> IPriestService.AddPriestAsync() -> IPriestRepository.AddPriestAsync().
        /// Validation Details: PriestDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: A positive result is the new id (Created, "Saved Successfully."); the other results are mapped to a status and a message by PriestStatusMap. The password is passed only with sign-in access.
        /// Repository Interaction: Calls IPriestRepository.AddPriestAsync().
        /// Response Details: Created with the new id; UnAuthorized; Conflict; UnprocessableEntity; InternalServerError.
        /// </remarks>
        /// <param name="input">The values of the new pastor.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> AddPriestAsync(PriestDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a pastor.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: PriestController.UpdatePriest() -> IPriestService.UpdatePriestAsync() -> IPriestRepository.UpdatePriestAsync().
        /// Validation Details: PriestUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Done is "Updated Successfully."; an empty password keeps the current one; the other results are mapped by PriestStatusMap.
        /// Repository Interaction: Calls IPriestRepository.UpdatePriestAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError.
        /// </remarks>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdatePriestAsync(PriestUpdateDTO input);

        /// <summary>
        /// Stores an uploaded photo and records it for the pastor.
        /// </summary>
        /// <remarks>
        /// Purpose: The photo upload of the form.
        /// Request Flow: PriestController.SavePriestPhoto() -> IPriestService.SavePhotoAsync() -> IFileHandlerService.SaveFileAsAsync() and IPriestRepository.SavePhotoNameAsync().
        /// Validation Details: PriestPhotoDTOValidator ran before the action (PNG or JPEG, at most 1 MB); the request must carry a user.
        /// Business Logic: Stores the file under a server-chosen name, records it and removes the file it replaces; the new file of a failed save is removed.
        /// Repository Interaction: Calls IPriestRepository.SavePhotoNameAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; NotFound; InternalServerError.
        /// </remarks>
        /// <param name="input">The pastor and the uploaded image.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SavePhotoAsync(PriestPhotoDTO input);

        /// <summary>
        /// Stores an uploaded signature and records it for the pastor.
        /// </summary>
        /// <remarks>
        /// Purpose: The signature upload of the form.
        /// Request Flow: PriestController.SavePriestSignature() -> IPriestService.SaveSignatureAsync() -> IFileHandlerService.SaveFileAsAsync() and IPriestRepository.SaveSignatureNameAsync().
        /// Validation Details: PriestSignatureDTOValidator ran before the action (PNG or JPEG, at most 1 MB); the request must carry a user.
        /// Business Logic: Stores the file under a server-chosen name, records it and removes the file it replaces; the new file of a failed save is removed.
        /// Repository Interaction: Calls IPriestRepository.SaveSignatureNameAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; NotFound; InternalServerError.
        /// </remarks>
        /// <param name="input">The pastor and the uploaded image.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SaveSignatureAsync(PriestSignatureDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a pastor (soft delete).
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the list.
        /// Request Flow: PriestController.DeletePriest() -> IPriestService.DeletePriestAsync() -> IPriestRepository.DeletePriestAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Done is "Deleted Successfully."; a referred pastor is a Conflict with its message; the other results are mapped by PriestStatusMap.
        /// Repository Interaction: Calls IPriestRepository.DeletePriestAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError.
        /// </remarks>
        /// <param name="id">The pastor identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeletePriestAsync(int id);

        /// <summary>
        /// Removes the photo of a pastor.
        /// </summary>
        /// <remarks>
        /// Purpose: The photo removal of the form.
        /// Request Flow: PriestController.DeletePriestPhoto() -> IPriestService.DeletePhotoAsync() -> IPriestRepository.ClearPhotoNameAsync() and IFileHandlerService.DeleteFile().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Clears the recorded name and removes the file; a pastor without a photo answers NotFound.
        /// Repository Interaction: Calls IPriestRepository.ClearPhotoNameAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; NotFound; InternalServerError.
        /// </remarks>
        /// <param name="id">The pastor identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeletePhotoAsync(int id);

        /// <summary>
        /// Removes the signature of a pastor.
        /// </summary>
        /// <remarks>
        /// Purpose: The signature removal of the form.
        /// Request Flow: PriestController.DeletePriestSignature() -> IPriestService.DeleteSignatureAsync() -> IPriestRepository.ClearSignatureNameAsync() and IFileHandlerService.DeleteFile().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Clears the recorded name and removes the file; a pastor without a signature answers NotFound.
        /// Repository Interaction: Calls IPriestRepository.ClearSignatureNameAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; NotFound; InternalServerError.
        /// </remarks>
        /// <param name="id">The pastor identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteSignatureAsync(int id);

        #endregion DELETE Methods
    }
}
