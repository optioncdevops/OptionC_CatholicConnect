namespace CatholicConnect.Event.Application.Services.Badge
{
    /// <summary>
    /// Business-logic implementation of IBadgeService for the Event microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the Badges pages, stores and removes the template background images under the service file root with server-chosen names (the row is
    ///   written first, the file second), builds the printable document through IBadgeHtmlBuilder and maps the procedure outcomes (BadgeSaveStatus) to catalog messages; the
    ///   parish and the user are the signed-in user's, never a value of the request.
    /// </summary>
    public class BadgeService(IBadgeRepository repository, IBadgeHtmlBuilder htmlBuilder, IFileHandlerService fileHandler, UserContextData userContext, ILogger<BadgeService> logger): IBadgeService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the people (attendees and speakers) of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: The people table of the Badges page.
        /// Request Flow: BadgeController.GetBadgePeople() -> BadgeService.GetBadgePeopleAsync() -> IBadgeRepository.GetBadgePeopleAsync().
        /// Validation Details: BadgePeopleQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: An event of another parish (no header) answers NotFound with "No record found.".
        /// Repository Interaction: Calls IBadgeRepository.GetBadgePeopleAsync().
        /// Response Details: Success with "Data retrieved successfully." and the page; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The event, paging, search, sort and role values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetBadgePeopleAsync(BadgePeopleQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var page = await repository.GetBadgePeopleAsync(query);
                    result.StatusCode = page is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = page is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = page;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.GetBadgePeopleFailed, query.EventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the templates of an event (the system ones first).
        /// </summary>
        /// <remarks>
        /// Purpose: The template picker and the Badge Templates page.
        /// Request Flow: BadgeController.GetBadgeTemplates() -> BadgeService.GetBadgeTemplatesAsync() -> IBadgeRepository.GetBadgeTemplatesAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: An event of another parish (no header) answers NotFound with "No record found.".
        /// Repository Interaction: Calls IBadgeRepository.GetBadgeTemplatesAsync().
        /// Response Details: Success with "Data retrieved successfully." and the templates; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>ResultArgs containing the templates.</returns>
        public async Task<ResultArgs> GetBadgeTemplatesAsync(int eventId)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var page = await repository.GetBadgeTemplatesAsync(eventId);
                    result.StatusCode = page is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = page is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = page;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.GetBadgeTemplatesFailed, eventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one template of an event or a system template.
        /// </summary>
        /// <remarks>
        /// Purpose: Show a template.
        /// Request Flow: BadgeController.GetBadgeTemplateById() -> BadgeService.GetBadgeTemplateByIdAsync() -> IBadgeRepository.GetBadgeTemplateByIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A template of another event, or of an event of another parish, answers NotFound with "No record found.".
        /// Repository Interaction: Calls IBadgeRepository.GetBadgeTemplateByIdAsync().
        /// Response Details: Success with "Data retrieved successfully." and the template; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The template identifier.</param>
        /// <returns>ResultArgs containing the template.</returns>
        public async Task<ResultArgs> GetBadgeTemplateByIdAsync(int eventId, int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var row = await repository.GetBadgeTemplateByIdAsync(eventId, id);
                    result.StatusCode = row is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = row is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = row;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.GetBadgeTemplateByIdFailed, id, eventId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the background image of a template as an image file.
        /// </summary>
        /// <remarks>
        /// Purpose: The live preview and the template card.
        /// Request Flow: BadgeController.GetBadgeTemplateImage() -> BadgeService.GetBadgeTemplateImageAsync() -> IBadgeRepository.GetBadgeFileAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Reads under the service file root only; a template without an image, of another event or with a missing file answers NotFound.
        /// Repository Interaction: Calls IBadgeRepository.GetBadgeFileAsync().
        /// Response Details: Success with a FileDownloadResult (image/png or image/jpeg); UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The template identifier.</param>
        /// <returns>ResultArgs containing the file.</returns>
        public async Task<ResultArgs> GetBadgeTemplateImageAsync(int eventId, int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var found = await repository.GetBadgeFileAsync(eventId, id);
                    byte[]? content = found.FileName is null ? null : await fileHandler.GetFileAsync(EventFilePaths.BadgeFolder, found.FileName);
                    if (found.FileName is not null && content is null)
                    {
                        AppLogger.LogWarning(logger, null, EventLogMessages.EventFileMissing, found.FileName, eventId);
                    }

                    if (found.FileName is null || content is null)
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                    }
                    else
                    {
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                        result.ResultData = new FileDownloadResult
                        {
                            Content = content,
                            ContentType = string.Equals(Path.GetExtension(found.FileName), EventLimits.PngExtension, StringComparison.OrdinalIgnoreCase) ? EventFilePaths.PngContentType : EventFilePaths.JpegContentType
                        };
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.GetBadgeTemplateImageFailed, id, eventId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the printable document of one sample badge for a template.
        /// </summary>
        /// <remarks>
        /// Purpose: The Preview button.
        /// Request Flow: BadgeController.PreviewBadge() -> BadgeService.PreviewBadgeAsync() -> IBadgeRepository.GetBadgePrintDataAsync(), GetBadgeFileAsync() and IBadgeHtmlBuilder.BuildDocument().
        /// Validation Details: The request must carry a user.
        /// Business Logic: The template with the sample person (the real event name and location); an event or template that is not the user's answers NotFound.
        /// Repository Interaction: Calls IBadgeRepository.GetBadgePrintDataAsync() with no keys.
        /// Response Details: Success with a FileDownloadResult (text/html); UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="templateId">The template identifier.</param>
        /// <returns>ResultArgs containing the document.</returns>
        public async Task<ResultArgs> PreviewBadgeAsync(int eventId, int templateId)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var data = await repository.GetBadgePrintDataAsync(eventId, templateId, []);
                    if (data is null)
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                    }
                    else
                    {
                        data.People = [new BadgePrintPersonResult { Key = string.Empty, Name = BadgeLimits.SampleName, Role = BadgeLimits.SampleRole }];
                        FileDownloadResult? background = null;
                        if (data.Header.HasBackground)
                        {
                            var found = await repository.GetBadgeFileAsync(eventId, templateId);
                            byte[]? content = found.FileName is null ? null : await fileHandler.GetFileAsync(EventFilePaths.BadgeFolder, found.FileName);
                            background = found.FileName is null || content is null ? null : new FileDownloadResult { Content = content, ContentType = string.Equals(Path.GetExtension(found.FileName), EventLimits.PngExtension, StringComparison.OrdinalIgnoreCase) ? EventFilePaths.PngContentType : EventFilePaths.JpegContentType };
                        }

                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                        result.ResultData = new FileDownloadResult { Content = System.Text.Encoding.UTF8.GetBytes(htmlBuilder.BuildDocument(data, background)), ContentType = BadgeLimits.HtmlContentType };
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.PreviewBadgeFailed, templateId, eventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a badge template to an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Add Badge Template form.
        /// Request Flow: BadgeController.SaveBadgeTemplate() -> BadgeService.SaveBadgeTemplateAsync() -> IBadgeRepository.AddBadgeTemplateAsync() and IFileHandlerService.SaveFileAsAsync().
        /// Validation Details: BadgeTemplateDTOValidator ran before the action (title, text, colour, size, alignment, image type, signature and size); the request must carry a user.
        /// Business Logic: The row is written first and the image saved second under a server-chosen name (never the client's); a failed save removes the row; NotFound; Conflict for a title already used (-23).
        /// Repository Interaction: Calls IBadgeRepository.AddBadgeTemplateAsync() and, after a failed save, DeleteBadgeTemplateAsync().
        /// Response Details: Created with "Saved successfully." and the new id; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The template and its optional image.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SaveBadgeTemplateAsync(int eventId, BadgeTemplateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    string? fileName = input.Image is { Length: > 0 } ? $"{Guid.NewGuid():N}{Path.GetExtension(input.Image.FileName).ToLowerInvariant()}" : null;
                    var added = await repository.AddBadgeTemplateAsync(eventId, input, fileName);
                    (result.StatusCode, result.StatusMessage) = added.Result > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : (BadgeSaveStatus)added.Result switch
                    {
                        BadgeSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        BadgeSaveStatus.TitleExists => (ErrorCodes.Conflict, EventMessages.BadgeTitleExists),
                        BadgeSaveStatus.Done or BadgeSaveStatus.SystemTemplate => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    if (added.Result > 0)
                    {
                        result.ResultData = added.Result;
                        if (fileName is not null && input.Image is not null)
                        {
                            try
                            {
                                await fileHandler.SaveFileAsAsync(input.Image, EventFilePaths.BadgeFolder, fileName);
                            }
                            catch (Exception)
                            {
                                await repository.DeleteBadgeTemplateAsync(eventId, added.Result);
                                throw;
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.SaveBadgeTemplateFailed, eventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
                result.ResultData = null;
            }

            return result;
        }

        /// <summary>
        /// Returns the printable document of the badges of the selected people.
        /// </summary>
        /// <remarks>
        /// Purpose: The Print Badges button.
        /// Request Flow: BadgeController.PrintBadges() -> BadgeService.PrintBadgesAsync() -> IBadgeRepository.GetBadgePrintDataAsync(), GetBadgeFileAsync() and IBadgeHtmlBuilder.BuildDocument().
        /// Validation Details: BadgePrintDTOValidator ran before the action (1 to 200 distinct keys); the request must carry a user.
        /// Business Logic: NotFound when the event or the template is not the user's, or none of the selected people belongs to the event; otherwise the document with one A6 page per person in the order of the keys.
        /// Repository Interaction: Calls IBadgeRepository.GetBadgePrintDataAsync().
        /// Response Details: Success with a FileDownloadResult (text/html); UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The event, the template and the keys.</param>
        /// <returns>ResultArgs containing the document.</returns>
        public async Task<ResultArgs> PrintBadgesAsync(BadgePrintDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var data = await repository.GetBadgePrintDataAsync(input.EventId, input.TemplateId, input.Keys);
                    if (data is null || data.People.Count == 0)
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                    }
                    else
                    {
                        FileDownloadResult? background = null;
                        if (data.Header.HasBackground)
                        {
                            var found = await repository.GetBadgeFileAsync(input.EventId, input.TemplateId);
                            byte[]? content = found.FileName is null ? null : await fileHandler.GetFileAsync(EventFilePaths.BadgeFolder, found.FileName);
                            background = found.FileName is null || content is null ? null : new FileDownloadResult { Content = content, ContentType = string.Equals(Path.GetExtension(found.FileName), EventLimits.PngExtension, StringComparison.OrdinalIgnoreCase) ? EventFilePaths.PngContentType : EventFilePaths.JpegContentType };
                        }

                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                        result.ResultData = new FileDownloadResult { Content = System.Text.Encoding.UTF8.GetBytes(htmlBuilder.BuildDocument(data, background)), ContentType = BadgeLimits.HtmlContentType };
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.PrintBadgesFailed, input.EventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a badge template of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of a template.
        /// Request Flow: BadgeController.DeleteBadgeTemplate() -> BadgeService.DeleteBadgeTemplateAsync() -> IBadgeRepository.DeleteBadgeTemplateAsync() and IFileHandlerService.DeleteFile().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Success with "Deleted successfully."; NotFound; Conflict for a system template (-24); the row is deleted first and the background file second, a failed file delete is logged, not shown.
        /// Repository Interaction: Calls IBadgeRepository.DeleteBadgeTemplateAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The template identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteBadgeTemplateAsync(int eventId, int id)
        {
            var result = new ResultArgs();
            string? staleFile = null;
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var deleted = await repository.DeleteBadgeTemplateAsync(eventId, id);
                    (result.StatusCode, result.StatusMessage) = (BadgeSaveStatus)deleted.Result switch
                    {
                        BadgeSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.DeleteSuccess),
                        BadgeSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        BadgeSaveStatus.SystemTemplate => (ErrorCodes.Conflict, EventMessages.BadgeSystemTemplate),
                        BadgeSaveStatus.TitleExists => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)
                    };
                    staleFile = (BadgeSaveStatus)deleted.Result == BadgeSaveStatus.Done ? deleted.FileName : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.DeleteBadgeTemplateFailed, id, eventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            if (staleFile is not null)
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(EventFilePaths.BadgeFolder, staleFile));
                }
                catch (Exception ex)
                {
                    AppLogger.LogWarning(logger, ex, EventLogMessages.EventFileCleanupFailed, staleFile);
                }
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
