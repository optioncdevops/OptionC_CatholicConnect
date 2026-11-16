namespace CatholicConnect.Parish.Application.Services.Newsletter
{
    /// <summary>
    /// Business-logic implementation of INewsletterService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the newsletters (decision P57), checks the signature of an uploaded file (PDF, JPEG or PNG) and takes its content
    ///   type and extension from it, stores, serves and removes the files under the service file root, maps the typed procedure outcomes to catalog messages
    ///   and explicit status codes, and logs failures; the parish and the user are the token's (the legacy kept the files in the public wwwroot under a name
    ///   built from the client's file name).
    /// </summary>
    public class NewsletterService(INewsletterRepository repository, IFileHandlerService fileHandler, UserContextData userContext, ILogger<NewsletterService> logger): INewsletterService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the newsletters of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Newsletters grid.
        /// Request Flow: NewsletterController.GetNewsletters() -> NewsletterService.GetNewslettersAsync() -> INewsletterRepository.GetListAsync().
        /// Validation Details: NewsletterQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the query on as given; the procedure keeps the parish's live newsletters, filtered by the range when one is given.
        /// Repository Interaction: Calls INewsletterRepository.GetListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort values and the optional range.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetNewslettersAsync(NewsletterQueryDTO query)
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
                    result.ResultData = await repository.GetListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetNewslettersFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one newsletter of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The edit dialog.
        /// Request Flow: NewsletterController.GetNewsletter() -> NewsletterService.GetNewsletterAsync() -> INewsletterRepository.GetByIdAsync().
        /// Validation Details: A non-positive id is not found without a database call; the request must carry a user.
        /// Business Logic: A newsletter of another parish, or a deleted one, is not found (the legacy read ignored the id).
        /// Repository Interaction: Calls INewsletterRepository.GetByIdAsync().
        /// Response Details: Success with the newsletter; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The newsletter identifier.</param>
        /// <returns>ResultArgs containing the newsletter.</returns>
        public async Task<ResultArgs> GetNewsletterAsync(int id)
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
                    var newsletter = id > 0 ? await repository.GetByIdAsync(id) : null;
                    result.ResultData = newsletter;
                    (result.StatusCode, result.StatusMessage) = newsletter is null ? (ErrorCodes.NotFound, ErrorMessages.NoRecordFound) : (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetNewslettersFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the file of one newsletter of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Open or save the file of a newsletter; the browser never receives a path (the legacy served the public wwwroot folder).
        /// Request Flow: NewsletterController.GetNewsletterFile() -> NewsletterService.GetNewsletterFileAsync() -> INewsletterRepository.GetFileAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: A non-positive id is not found without a database call; the request must carry a user.
        /// Business Logic: Reads the file under the service file root only, with the content type stored for it; a newsletter of another parish, a deleted one,
        /// or a missing file (logged) answers NotFound.
        /// Repository Interaction: Calls INewsletterRepository.GetFileAsync().
        /// Response Details: Success with a FileDownloadResult (application/pdf, image/jpeg or image/png); UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The newsletter identifier.</param>
        /// <returns>ResultArgs containing the file.</returns>
        public async Task<ResultArgs> GetNewsletterFileAsync(int id)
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
                    var file = id > 0 ? await repository.GetFileAsync(id) : null;
                    byte[]? content = file is null ? null : await fileHandler.GetFileAsync(ParishFilePaths.NewsletterFolder, file.StoredFileName);
                    if (file is not null && content is null)
                    {
                        AppLogger.LogWarning(logger, null, ParishLogMessages.NewsletterFileMissing, id);
                    }

                    if (file is null || content is null)
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                    }
                    else
                    {
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                        result.ResultData = new FileDownloadResult { Content = content, ContentType = file.ContentType };
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetNewsletterFileFailed, id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Stores the uploaded file and adds a newsletter with it.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add dialog.
        /// Request Flow: NewsletterController.SaveNewsletter() -> NewsletterService.AddNewsletterAsync() -> IFileHandlerService.SaveFileAsAsync() and INewsletterRepository.AddAsync().
        /// Validation Details: NewsletterDTOValidator ran before the action (the name, the days, a file of at most 5 MB with a PDF, JPEG or PNG extension); the
        /// request must carry a user; the file must start with a PDF, JPEG or PNG signature, else nothing is stored.
        /// Business Logic: Takes the content type and the extension from the signature (never from the client), stores the file under a server-chosen name in the
        /// newsletter folder, then records it; the file of a refused or failed insert is removed; maps the procedure outcome (MapRefusal).
        /// Repository Interaction: Calls INewsletterRepository.AddAsync().
        /// Response Details: Created with "Saved Successfully." and the new id; BadRequest (no file); UnAuthorized; UnprocessableEntity (not a PDF, JPEG or PNG
        /// file); NotFound (the parish is gone); Conflict (the name exists); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The form with the file.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        public async Task<ResultArgs> AddNewsletterAsync(NewsletterDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            string? storedName = null;
            string? staleFile = null;
            try
            {
                if (userContext.UserId <= 0 || input.File is not { Length: > 0 })
                {
                    result.StatusCode = userContext.UserId <= 0 ? ErrorCodes.UnAuthorized : ErrorCodes.BadRequest;
                    result.StatusMessage = userContext.UserId <= 0 ? ErrorMessages.UnAuthorized : ParishMessages.NewsletterFileRequired;
                }
                else
                {
                    byte[] header = new byte[ParishSettingLimits.ImageSignatureLength];
                    int read;
                    using (var stream = input.File.OpenReadStream())
                    {
                        read = await stream.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false);
                    }

                    bool isPdf = header.AsSpan(0, read).StartsWith(MeetingLimits.PdfSignature);
                    bool isPng = header.AsSpan(0, read).StartsWith(ParishSettingLimits.PngSignature);
                    bool isJpeg = header.AsSpan(0, read).StartsWith(ParishSettingLimits.JpegSignature);
                    if (!isPdf && !isPng && !isJpeg)
                    {
                        result.StatusCode = ErrorCodes.UnprocessableEntity;
                        result.StatusMessage = ParishMessages.NewsletterFileInvalid;
                    }
                    else
                    {
                        string extension = isPdf ? MeetingLimits.PdfExtension : isPng ? ParishSettingLimits.PngExtension : ParishSettingLimits.JpgExtension;
                        string contentType = isPdf ? ParishFilePaths.PdfContentType : isPng ? ParishFilePaths.PngContentType : ParishFilePaths.JpegContentType;
                        storedName = await fileHandler.SaveFileAsAsync(input.File, ParishFilePaths.NewsletterFolder, $"{Guid.NewGuid():N}{extension}");
                        var saved = await repository.AddAsync(input, new NewsletterFileDTO { OriginalFileName = Path.GetFileName(input.File.FileName), StoredFileName = storedName, ContentType = contentType, SizeBytes = checked((int)input.File.Length) });
                        (result.StatusCode, result.StatusMessage) = saved.Result > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : MapRefusal((NewsletterSaveStatus)saved.Result);
                        result.ResultData = saved.Result > 0 ? saved.Result : null;
                        staleFile = saved.Result > 0 ? null : storedName;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveNewsletterFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
                staleFile = storedName;
            }

            if (staleFile is not null)
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(ParishFilePaths.NewsletterFolder, staleFile));
                }
                catch (Exception ex)
                {
                    AppLogger.LogWarning(logger, ex, ParishLogMessages.NewsletterFileCleanupFailed, staleFile);
                }
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a newsletter, and replaces its file when a new one is uploaded.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit dialog (the legacy save was insert only).
        /// Request Flow: NewsletterController.UpdateNewsletter() -> NewsletterService.UpdateNewsletterAsync() -> IFileHandlerService.SaveFileAsAsync() and INewsletterRepository.UpdateAsync().
        /// Validation Details: NewsletterUpdateDTOValidator ran before the action; the request must carry a user; a new file must start with a PDF, JPEG or PNG
        /// signature, else nothing is stored or changed.
        /// Business Logic: Without a new file the current file is kept. With one, the file is stored first under a server-chosen name (content type and extension
        /// from its signature) and sent with the row; after a done update the replaced file the procedure names is removed, after a refused or failed one the
        /// new file is removed; maps the procedure outcome (MapRefusal).
        /// Repository Interaction: Calls INewsletterRepository.UpdateAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; UnprocessableEntity (not a PDF, JPEG or PNG file); NotFound; Conflict (the name
        /// exists); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The form with the identifier and the optional file.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateNewsletterAsync(NewsletterUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            string? storedName = null;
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
                    NewsletterFileDTO? file = null;
                    bool fileInvalid = false;
                    if (input.File is { Length: > 0 })
                    {
                        byte[] header = new byte[ParishSettingLimits.ImageSignatureLength];
                        int read;
                        using (var stream = input.File.OpenReadStream())
                        {
                            read = await stream.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false);
                        }

                        bool isPdf = header.AsSpan(0, read).StartsWith(MeetingLimits.PdfSignature);
                        bool isPng = header.AsSpan(0, read).StartsWith(ParishSettingLimits.PngSignature);
                        bool isJpeg = header.AsSpan(0, read).StartsWith(ParishSettingLimits.JpegSignature);
                        fileInvalid = !isPdf && !isPng && !isJpeg;
                        if (!fileInvalid)
                        {
                            string extension = isPdf ? MeetingLimits.PdfExtension : isPng ? ParishSettingLimits.PngExtension : ParishSettingLimits.JpgExtension;
                            string contentType = isPdf ? ParishFilePaths.PdfContentType : isPng ? ParishFilePaths.PngContentType : ParishFilePaths.JpegContentType;
                            storedName = await fileHandler.SaveFileAsAsync(input.File, ParishFilePaths.NewsletterFolder, $"{Guid.NewGuid():N}{extension}");
                            file = new NewsletterFileDTO { OriginalFileName = Path.GetFileName(input.File.FileName), StoredFileName = storedName, ContentType = contentType, SizeBytes = checked((int)input.File.Length) };
                        }
                    }

                    if (fileInvalid)
                    {
                        result.StatusCode = ErrorCodes.UnprocessableEntity;
                        result.StatusMessage = ParishMessages.NewsletterFileInvalid;
                    }
                    else
                    {
                        var saved = await repository.UpdateAsync(input, file);
                        var status = (NewsletterSaveStatus)saved.Result;
                        (result.StatusCode, result.StatusMessage) = status == NewsletterSaveStatus.Done ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully) : MapRefusal(status);
                        staleFile = status == NewsletterSaveStatus.Done ? saved.PreviousFileName : storedName;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveNewsletterFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
                staleFile = storedName;
            }

            if (staleFile is not null)
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(ParishFilePaths.NewsletterFolder, staleFile));
                }
                catch (Exception ex)
                {
                    AppLogger.LogWarning(logger, ex, ParishLogMessages.NewsletterFileCleanupFailed, staleFile);
                }
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a newsletter of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid.
        /// Request Flow: NewsletterController.DeleteNewsletter() -> NewsletterService.DeleteNewsletterAsync() -> INewsletterRepository.DeleteAsync().
        /// Validation Details: A non-positive id is not found without a database call; the request must carry a user.
        /// Business Logic: Soft delete; the file is kept with the row (decision P57); maps the procedure outcome (MapRefusal).
        /// Repository Interaction: Calls INewsletterRepository.DeleteAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The newsletter identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteNewsletterAsync(int id)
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
                    var status = id > 0 ? (NewsletterSaveStatus)(await repository.DeleteAsync(id)).Result : NewsletterSaveStatus.NotFound;
                    (result.StatusCode, result.StatusMessage) = status == NewsletterSaveStatus.Done ? (ErrorCodes.Success, ErrorMessages.DeleteSuccess) : MapRefusal(status);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.DeleteNewsletterFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Maps a refused outcome of Parish.usp_Newsletter_Manage to its status code and catalog message.
        /// </summary>
        /// <param name="status">The procedure outcome.</param>
        /// <returns>The status code and message.</returns>
        public static (int StatusCode, string StatusMessage) MapRefusal(NewsletterSaveStatus status)
        {
            return status switch
            {
                NewsletterSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                NewsletterSaveStatus.Exists => (ErrorCodes.Conflict, ParishMessages.NewsletterNameExists),
                NewsletterSaveStatus.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
            };
        }

        #endregion Helpers
    }
}
