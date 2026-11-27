namespace CatholicConnect.Donor.Application.Services.Survey
{
    /// <summary>
    /// Business-logic implementation of ISurveyService for the Donor microservice (PHASE.md 1.1 "Survey kinds", "Builder limits", "Survey image",
    /// "Editing (G6)", "Delete survey (G6)"; D-B.13, D-B.14, D-B.15).
    /// Service Responsibility:
    /// - Reads and writes the surveys of the builder through ISurveyRepository (the organisation, the creator and the role are the token's, in the
    ///   repository); maps the procedure outcomes to explicit statuses and catalogue messages; stores and serves the survey image through
    ///   IFileHandlerService in DonorFilePaths.SurveyImageFolder under a server-generated name (legacy: an anonymous upload into a public folder,
    ///   defect 3).
    /// </summary>
    public class SurveyService(ISurveyRepository repository, IFileHandlerService fileHandler, UserContextData userContext, ILogger<SurveyService> logger): ISurveyService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the Admin organisation's live event surveys.
        /// </summary>
        /// <remarks>
        /// Purpose: The Survey tab of Survey Details (legacy fetch-survey-details: the whole list, AnsweredCount = answer rows).
        /// Request Flow: SurveyController.GetList() -> SurveyService.GetListAsync() -> ISurveyRepository.GetListAsync().
        /// Validation Details: SurveyQueryDTOValidator ran before the action.
        /// Business Logic: Passes the query as given; an empty page is a success.
        /// Repository Interaction: Calls ISurveyRepository.GetListAsync() (Donor.usp_Survey_Manage ActionId 5).
        /// Response Details: Success "Data Retrieved Successfully." with the PagedResult; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">Paging, search and sort.</param>
        /// <returns>ResultArgs with the page.</returns>
        public async Task<ResultArgs> GetListAsync(SurveyQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                result.ResultData = await repository.GetListAsync(query);
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.SurveyFailed, 0, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the events the Admin may create a survey for.
        /// </summary>
        /// <remarks>
        /// Purpose: The Events select of Create Survey (legacy: the codes of the wrong status lookup, deleted events, events hidden by another
        /// organisation's survey, defect 12).
        /// Request Flow: SurveyController.GetEventPicker() -> SurveyService.GetEventPickerAsync() -> ISurveyRepository.GetEventPickerAsync().
        /// Validation Details: None.
        /// Business Logic: None beyond the read.
        /// Repository Interaction: Calls ISurveyRepository.GetEventPickerAsync() (Donor.usp_Survey_Manage ActionId 6).
        /// Response Details: Success "Data Retrieved Successfully." with the events; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs with the events.</returns>
        public async Task<ResultArgs> GetEventPickerAsync()
        {
            var result = new ResultArgs();
            try
            {
                result.ResultData = await repository.GetEventPickerAsync();
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.SurveyFailed, 0, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the Admin organisation's events with answers to the default survey.
        /// </summary>
        /// <remarks>
        /// Purpose: The Default Survey tab of Survey Details.
        /// Request Flow: SurveyController.GetDefaultSurveyEvents() -> SurveyService.GetDefaultSurveyEventsAsync() -> ISurveyRepository.GetDefaultSurveyEventsAsync().
        /// Validation Details: SurveyQueryDTOValidator ran before the action.
        /// Business Logic: Passes the query as given.
        /// Repository Interaction: Calls ISurveyRepository.GetDefaultSurveyEventsAsync() (Donor.usp_Survey_Manage ActionId 8).
        /// Response Details: Success "Data Retrieved Successfully." with the PagedResult; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">Paging, search and sort.</param>
        /// <returns>ResultArgs with the page.</returns>
        public async Task<ResultArgs> GetDefaultSurveyEventsAsync(SurveyQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                result.ResultData = await repository.GetDefaultSurveyEventsAsync(query);
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.SurveyFailed, 0, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the id of the default survey (0 when none exists).
        /// </summary>
        /// <remarks>
        /// Purpose: The SuperAdmin's Default Survey editor opens the survey, or starts a new one when the id is 0.
        /// Request Flow: SurveyController.GetDefault() -> SurveyService.GetDefaultAsync() -> ISurveyRepository.GetDefaultAsync().
        /// Validation Details: None.
        /// Business Logic: None beyond the read.
        /// Repository Interaction: Calls ISurveyRepository.GetDefaultAsync() (Donor.usp_Survey_Manage ActionId 7).
        /// Response Details: Success "Data Retrieved Successfully." with the DefaultSurveyResult; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs with the id.</returns>
        public async Task<ResultArgs> GetDefaultAsync()
        {
            var result = new ResultArgs();
            try
            {
                result.ResultData = await repository.GetDefaultAsync();
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.SurveyFailed, 0, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns a survey of the caller for the editor.
        /// </summary>
        /// <remarks>
        /// Purpose: Edit Survey and the Default Survey editor (legacy fetch-admin-survey: no scope check, defect 1).
        /// Request Flow: SurveyController.GetById() -> SurveyService.GetByIdAsync() -> ISurveyRepository.GetByIdAsync().
        /// Validation Details: SurveyKeyDTOValidator ran before the action.
        /// Business Logic: No survey (not an Admin's event survey of his organisation, nor the SuperAdmin's default survey) -> NotFound.
        /// Repository Interaction: Calls ISurveyRepository.GetByIdAsync() (Donor.usp_Survey_Manage ActionId 4).
        /// Response Details: Success "Data Retrieved Successfully." with the SurveyDetailResult; NotFound "No Record Found."; InternalServerError (logged).
        /// </remarks>
        /// <param name="key">The survey.</param>
        /// <returns>ResultArgs with the survey.</returns>
        public async Task<ResultArgs> GetByIdAsync(SurveyKeyDTO key)
        {
            ArgumentNullException.ThrowIfNull(key);
            var result = new ResultArgs();
            try
            {
                var survey = await repository.GetByIdAsync(key);
                result.ResultData = survey;
                result.StatusCode = survey is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                result.StatusMessage = survey is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.SurveyFailed, key.SurveyId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the image of a survey the caller may see as a file.
        /// </summary>
        /// <remarks>
        /// Purpose: The survey cards and pages (legacy: the file read from a public folder, for a donor from his own organisation's folder,
        /// defects 3 and 22).
        /// Request Flow: SurveyController.GetImage() -> SurveyService.GetImageAsync() -> ISurveyRepository.GetImageFileNameAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: SurveyKeyDTOValidator ran before the action.
        /// Business Logic: Reads the file from DonorFilePaths.SurveyImageFolder; no name (out of scope, or no image), or a missing file (a legacy
        /// name whose file was not copied; logged) -> NotFound. The media type follows the extension (PNG, GIF, else JPEG).
        /// Repository Interaction: Calls ISurveyRepository.GetImageFileNameAsync() (Donor.usp_Survey_Manage ActionId 10).
        /// Response Details: Success with a FileDownloadResult; NotFound "No Record Found."; InternalServerError (logged).
        /// </remarks>
        /// <param name="key">The survey.</param>
        /// <returns>ResultArgs with the file.</returns>
        public async Task<ResultArgs> GetImageAsync(SurveyKeyDTO key)
        {
            ArgumentNullException.ThrowIfNull(key);
            var result = new ResultArgs();
            try
            {
                string? fileName = (await repository.GetImageFileNameAsync(key))?.FileName;
                byte[]? content = string.IsNullOrEmpty(fileName) ? null : await fileHandler.GetFileAsync(DonorFilePaths.SurveyImageFolder, fileName);
                if (!string.IsNullOrEmpty(fileName) && content is null)
                {
                    AppLogger.LogWarning(logger, null, DonorLogMessages.SurveyImageFileMissing, key.SurveyId);
                }

                if (string.IsNullOrEmpty(fileName) || content is null)
                {
                    result.StatusCode = ErrorCodes.NotFound;
                    result.StatusMessage = ErrorMessages.NoRecordFound;
                }
                else
                {
                    string extension = Path.GetExtension(fileName).ToLowerInvariant();
                    string contentType = extension == ImageUploadLimits.PngExtension ? DonorFilePaths.PngContentType : extension == ImageUploadLimits.GifExtension ? DonorFilePaths.GifContentType : DonorFilePaths.JpegContentType;
                    result.ResultData = new FileDownloadResult { Content = content, ContentType = contentType };
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.SurveyFailed, key.SurveyId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Creates an Admin's event survey or the SuperAdmin's default survey.
        /// </summary>
        /// <remarks>
        /// Purpose: Create Survey and the first save of the Default Survey (legacy save-admin-survey with check-exist-survey, an injectable
        /// browser-side title check, defects 2 and 10).
        /// Request Flow: SurveyController.Create() -> SurveyService.CreateAsync() -> ISurveyRepository.CreateAsync().
        /// Validation Details: SurveyCreateDTOValidator ran before the action (title, 1 to 50 questions, types, options).
        /// Business Logic: An Admin without an event -> BadRequest "Select An Event." (the event is required for an event survey; the role is the
        /// token's, so the validator cannot know it). Outcome Done -> Created "Saved Successfully." with the new id; NotFound (an event outside
        /// the picker rule, or a role that cannot create) -> NotFound "No Record Found."; TitleExists -> Conflict "Survey Title Already Exists.";
        /// EventHasSurvey -> Conflict "This Event Already Has A Survey."; DefaultExists -> Conflict "The Default Survey Already Exists."; any other
        /// code -> InternalServerError "Failed To Save Record.".
        /// Repository Interaction: Calls ISurveyRepository.CreateAsync() (Donor.usp_Survey_Manage ActionId 1).
        /// Response Details: ResultArgs with the SurveySaveResult on Done, else no data.
        /// </remarks>
        /// <param name="input">The survey.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> CreateAsync(SurveyCreateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.RoleId == (int)DonorRole.Admin && input.EventId is not > 0)
                {
                    result.StatusCode = ErrorCodes.BadRequest;
                    result.StatusMessage = DonorMessages.SurveyEventRequired;
                    return result;
                }

                var saved = await repository.CreateAsync(input);
                var outcome = (SurveyOutcome)saved.Outcome;
                if (outcome == SurveyOutcome.Done)
                {
                    result.ResultData = saved;
                    result.StatusCode = ErrorCodes.Created;
                    result.StatusMessage = ErrorMessages.SavedSuccessfully;
                }
                else if (outcome == SurveyOutcome.NotFound)
                {
                    result.StatusCode = ErrorCodes.NotFound;
                    result.StatusMessage = ErrorMessages.NoRecordFound;
                }
                else if (outcome is SurveyOutcome.TitleExists or SurveyOutcome.EventHasSurvey or SurveyOutcome.DefaultExists)
                {
                    result.StatusCode = ErrorCodes.Conflict;
                    result.StatusMessage = outcome == SurveyOutcome.TitleExists ? DonorMessages.SurveyTitleExists : outcome == SurveyOutcome.EventHasSurvey ? DonorMessages.SurveyEventHasSurvey : DonorMessages.SurveyDefaultExists;
                }
                else
                {
                    result.StatusCode = ErrorCodes.InternalServerError;
                    result.StatusMessage = ErrorMessages.SaveFailed;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.SurveyFailed, 0, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Stores the image of a survey of the caller.
        /// </summary>
        /// <remarks>
        /// Purpose: The image of the editor (legacy SurveyImageUpload / DefaultSurveyImageUpload: anonymous, the client's name, no type or size
        /// check, a public folder, defect 3).
        /// Request Flow: SurveyController.UploadImage() -> SurveyService.UploadImageAsync() -> IFileHandlerService.SaveFileAsAsync() and ISurveyRepository.SetImageAsync().
        /// Validation Details: SurveyImageDTOValidator ran before the action (PNG, JPEG or GIF by extension and content, at most 1 MB).
        /// Business Logic: Saves the file as {surveyId}_{guid}{ext} in DonorFilePaths.SurveyImageFolder, then records it; Done -> Success
        /// "Updated Successfully." and the previous file is deleted; NotFound (not the caller's survey) -> NotFound "No Record Found." and the new
        /// file is deleted again. A failed clean-up is logged, never answered.
        /// Repository Interaction: Calls ISurveyRepository.SetImageAsync() (Donor.usp_Survey_Manage ActionId 9).
        /// Response Details: ResultArgs without data; BadRequest "Image Is Required."; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The survey and the image.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UploadImageAsync(SurveyImageDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            string? storedName = null;
            string? staleFile = null;
            try
            {
                if (input.File is not { Length: > 0 })
                {
                    result.StatusCode = ErrorCodes.BadRequest;
                    result.StatusMessage = DonorMessages.ImageRequired;
                }
                else
                {
                    string wantedName = string.Format(CultureInfo.InvariantCulture, DonorFilePaths.StoredFileName, input.SurveyId, Guid.NewGuid(), Path.GetExtension(input.File.FileName).ToLowerInvariant());
                    storedName = await fileHandler.SaveFileAsAsync(input.File, DonorFilePaths.SurveyImageFolder, wantedName);
                    var saved = await repository.SetImageAsync(input.SurveyId, storedName);
                    if ((SurveyOutcome)saved.Outcome == SurveyOutcome.Done)
                    {
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.UpdatedSuccessfully;
                        staleFile = saved.PreviousFileName;
                    }
                    else
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                        staleFile = storedName;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.SurveyFailed, input.SurveyId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
                staleFile = storedName;
            }

            if (!string.IsNullOrEmpty(staleFile))
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(DonorFilePaths.SurveyImageFolder, staleFile));
                }
                catch (Exception ex)
                {
                    AppLogger.LogWarning(logger, ex, DonorLogMessages.FileCleanupFailed, staleFile);
                }
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a survey of the caller.
        /// </summary>
        /// <remarks>
        /// Purpose: Edit Survey and the Default Survey editor (legacy: the question deleted before Save, the dead removed-questions loop, no
        /// transaction, defect 10).
        /// Request Flow: SurveyController.Update() -> SurveyService.UpdateAsync() -> ISurveyRepository.UpdateAsync().
        /// Validation Details: SurveyUpdateDTOValidator ran before the action.
        /// Business Logic: Outcome Done -> Success "Updated Successfully."; NotFound (the survey or a question id is not the caller's) -> NotFound
        /// "No Record Found."; TitleExists -> Conflict "Survey Title Already Exists."; any other code -> InternalServerError "Failed To Save Record.".
        /// Repository Interaction: Calls ISurveyRepository.UpdateAsync() (Donor.usp_Survey_Manage ActionId 2).
        /// Response Details: ResultArgs without data.
        /// </remarks>
        /// <param name="input">The survey.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateAsync(SurveyUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var outcome = (SurveyOutcome)(await repository.UpdateAsync(input)).Outcome;
                if (outcome == SurveyOutcome.Done)
                {
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.UpdatedSuccessfully;
                }
                else if (outcome == SurveyOutcome.NotFound)
                {
                    result.StatusCode = ErrorCodes.NotFound;
                    result.StatusMessage = ErrorMessages.NoRecordFound;
                }
                else if (outcome == SurveyOutcome.TitleExists)
                {
                    result.StatusCode = ErrorCodes.Conflict;
                    result.StatusMessage = DonorMessages.SurveyTitleExists;
                }
                else
                {
                    result.StatusCode = ErrorCodes.InternalServerError;
                    result.StatusMessage = ErrorMessages.SaveFailed;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.SurveyFailed, input.SurveyId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft) an Admin's survey that has no answer.
        /// </summary>
        /// <remarks>
        /// Purpose: Delete on Survey Details (legacy: a hard delete by GET, the answered rule only in the browser, orphan questions, defect 6).
        /// Request Flow: SurveyController.Delete() -> SurveyService.DeleteAsync() -> ISurveyRepository.DeleteAsync().
        /// Validation Details: SurveyKeyDTOValidator ran before the action.
        /// Business Logic: Outcome Done -> Success "Deleted Successfully."; NotFound -> NotFound "No Record Found."; HasAnswers -> Conflict
        /// "Surveys Once Responded Cannot Be Deleted."; any other code -> InternalServerError "Failed To Delete Record.".
        /// Repository Interaction: Calls ISurveyRepository.DeleteAsync() (Donor.usp_Survey_Manage ActionId 3).
        /// Response Details: ResultArgs without data.
        /// </remarks>
        /// <param name="key">The survey.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteAsync(SurveyKeyDTO key)
        {
            ArgumentNullException.ThrowIfNull(key);
            var result = new ResultArgs();
            try
            {
                var outcome = (SurveyOutcome)(await repository.DeleteAsync(key)).Outcome;
                if (outcome == SurveyOutcome.Done)
                {
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DeleteSuccess;
                }
                else if (outcome == SurveyOutcome.NotFound)
                {
                    result.StatusCode = ErrorCodes.NotFound;
                    result.StatusMessage = ErrorMessages.NoRecordFound;
                }
                else if (outcome == SurveyOutcome.HasAnswers)
                {
                    result.StatusCode = ErrorCodes.Conflict;
                    result.StatusMessage = DonorMessages.SurveyAnswered;
                }
                else
                {
                    result.StatusCode = ErrorCodes.InternalServerError;
                    result.StatusMessage = ErrorMessages.DeleteFailed;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.SurveyFailed, key.SurveyId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
