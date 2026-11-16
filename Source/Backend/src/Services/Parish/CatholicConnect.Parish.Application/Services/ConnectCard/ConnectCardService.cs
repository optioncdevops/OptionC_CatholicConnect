namespace CatholicConnect.Parish.Application.Services.ConnectCard
{
    /// <summary>
    /// Business-logic implementation of IConnectCardService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the connect cards (decision P58: the cards the caller may see, only the author or the Pastor changes or deletes one, P68), checks the
    ///   signature of an uploaded image (JPEG or PNG) and takes its extension from it, stores, serves and removes the backgrounds and the gallery images under the
    ///   service file root, maps the typed procedure outcomes to catalog messages and explicit status codes, and logs failures; the parish, the user and the role
    ///   are the token's (the legacy wrote the images to the public wwwroot and deleted files named by the client).
    /// </summary>
    public class ConnectCardService(IConnectCardRepository repository, IFileHandlerService fileHandler, UserContextData userContext, ILogger<ConnectCardService> logger): IConnectCardService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the cards the caller may see.
        /// </summary>
        /// <remarks>
        /// Purpose: The Connect Cards grid.
        /// Request Flow: ConnectCardController.GetConnectCards() -> ConnectCardService.GetConnectCardsAsync() -> IConnectCardRepository.GetListAsync().
        /// Validation Details: ConnectCardQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the query on as given; the procedure applies the visibility rule of the caller (the Admin and the Pastor every card, the author
        /// his own, the others the cards addressed to their role inside their days).
        /// Repository Interaction: Calls IConnectCardRepository.GetListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort values and the optional card type.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetConnectCardsAsync(ConnectCardQueryDTO query)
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
                AppLogger.LogError(logger, ex, ParishLogMessages.GetConnectCardsFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one card the caller may see with its audience and gallery images.
        /// </summary>
        /// <remarks>
        /// Purpose: The edit form and the view of a card.
        /// Request Flow: ConnectCardController.GetConnectCard() -> ConnectCardService.GetConnectCardAsync() -> IConnectCardRepository.GetByIdAsync().
        /// Validation Details: A non-positive id is not found without a database call; the request must carry a user.
        /// Business Logic: A card the caller may not see is not found.
        /// Repository Interaction: Calls IConnectCardRepository.GetByIdAsync().
        /// Response Details: Success with the card; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The card identifier.</param>
        /// <returns>ResultArgs containing the card.</returns>
        public async Task<ResultArgs> GetConnectCardAsync(int id)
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
                    var card = id > 0 ? await repository.GetByIdAsync(id) : null;
                    result.ResultData = card;
                    (result.StatusCode, result.StatusMessage) = card is null ? (ErrorCodes.NotFound, ErrorMessages.NoRecordFound) : (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetConnectCardsFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the card types and the roles a parish card may be shown to.
        /// </summary>
        /// <remarks>
        /// Purpose: The Card Type and Show To selects of the form and the type filter of the grid.
        /// Request Flow: ConnectCardController.GetConnectCardOptions() -> ConnectCardService.GetOptionsAsync() -> IConnectCardRepository.GetOptionsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: The four card types, and the roles of the parish other than the Admin and the pastors.
        /// Repository Interaction: Calls IConnectCardRepository.GetOptionsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the lists; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the lists of the form.</returns>
        public async Task<ResultArgs> GetOptionsAsync()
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
                    result.ResultData = await repository.GetOptionsAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetConnectCardsFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the background image of a card the caller may see.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the background of a card; the browser never receives a path (the legacy served the public wwwroot folder).
        /// Request Flow: ConnectCardController.GetConnectCardBackground() -> ConnectCardService.GetBackgroundAsync() -> IConnectCardRepository.GetBackgroundFileAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: A non-positive id is not found without a database call; the request must carry a user.
        /// Business Logic: Reads the file under the service file root only, served as PNG or JPEG by its stored extension; a card without a background, one the
        /// caller may not see, or a missing file (logged) answers NotFound.
        /// Repository Interaction: Calls IConnectCardRepository.GetBackgroundFileAsync().
        /// Response Details: Success with a FileDownloadResult (image/png or image/jpeg); UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The card identifier.</param>
        /// <returns>ResultArgs containing the image.</returns>
        public async Task<ResultArgs> GetBackgroundAsync(int id)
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
                    var file = id > 0 ? await repository.GetBackgroundFileAsync(id) : null;
                    byte[]? content = file is null ? null : await fileHandler.GetFileAsync(ParishFilePaths.ConnectCardFolder, file.StoredFileName);
                    if (file is not null && content is null)
                    {
                        AppLogger.LogWarning(logger, null, ParishLogMessages.ConnectCardFileMissing, id);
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
                        result.ResultData = new FileDownloadResult
                        {
                            Content = content,
                            ContentType = string.Equals(Path.GetExtension(file.StoredFileName), ParishSettingLimits.PngExtension, StringComparison.OrdinalIgnoreCase) ? ParishFilePaths.PngContentType : ParishFilePaths.JpegContentType
                        };
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetConnectCardFileFailed, id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one gallery image of a card the caller may see.
        /// </summary>
        /// <remarks>
        /// Purpose: Show an image of a Gallery Card; the browser never receives a path (the legacy served the public wwwroot folder).
        /// Request Flow: ConnectCardController.GetConnectCardImage() -> ConnectCardService.GetImageAsync() -> IConnectCardRepository.GetImageFileAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: Non-positive ids are not found without a database call; the request must carry a user.
        /// Business Logic: Reads the file under the service file root only, served as PNG or JPEG by its stored extension; an image of another card, of a card
        /// the caller may not see, or a missing file (logged) answers NotFound.
        /// Repository Interaction: Calls IConnectCardRepository.GetImageFileAsync().
        /// Response Details: Success with a FileDownloadResult (image/png or image/jpeg); UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="cardId">The card.</param>
        /// <param name="imageId">The image.</param>
        /// <returns>ResultArgs containing the image.</returns>
        public async Task<ResultArgs> GetImageAsync(int cardId, int imageId)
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
                    var file = cardId > 0 && imageId > 0 ? await repository.GetImageFileAsync(cardId, imageId) : null;
                    byte[]? content = file is null ? null : await fileHandler.GetFileAsync(ParishFilePaths.ConnectCardFolder, file.StoredFileName);
                    if (file is not null && content is null)
                    {
                        AppLogger.LogWarning(logger, null, ParishLogMessages.ConnectCardFileMissing, cardId);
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
                        result.ResultData = new FileDownloadResult
                        {
                            Content = content,
                            ContentType = string.Equals(Path.GetExtension(file.StoredFileName), ParishSettingLimits.PngExtension, StringComparison.OrdinalIgnoreCase) ? ParishFilePaths.PngContentType : ParishFilePaths.JpegContentType
                        };
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetConnectCardFileFailed, cardId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Stores the background when one is uploaded and adds a card written by the caller.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: ConnectCardController.SaveConnectCard() -> ConnectCardService.AddConnectCardAsync() -> IFileHandlerService.SaveFileAsAsync() and IConnectCardRepository.AddAsync().
        /// Validation Details: ConnectCardDTOValidator ran before the action (the type, the name, the days, the roles, the fields the type needs, a background of
        /// at most 2 MB with a JPEG or PNG extension for every type but the Quote Card); the request must carry a user; a background must start with a JPEG or
        /// PNG signature, else nothing is stored.
        /// Business Logic: The caller becomes the author; takes the extension from the signature (never from the client), stores the background under a
        /// server-chosen name in the connect card folder, then records the card; the file of a refused or failed insert is removed; maps the procedure outcome
        /// (MapRefusal).
        /// Repository Interaction: Calls IConnectCardRepository.AddAsync().
        /// Response Details: Created with "Saved Successfully." and the new id; UnAuthorized; UnprocessableEntity (not a JPEG or PNG image, a role a parish may
        /// not address, fields that do not fit the type); NotFound (the parish is gone); Conflict (the name exists); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The form with the optional background.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        public async Task<ResultArgs> AddConnectCardAsync(ConnectCardDTO input)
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
                    ConnectCardFileDTO? background = null;
                    bool imageInvalid = false;
                    if (input.Background is { Length: > 0 })
                    {
                        byte[] header = new byte[ParishSettingLimits.ImageSignatureLength];
                        int read;
                        using (var stream = input.Background.OpenReadStream())
                        {
                            read = await stream.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false);
                        }

                        bool isPng = header.AsSpan(0, read).StartsWith(ParishSettingLimits.PngSignature);
                        bool isJpeg = header.AsSpan(0, read).StartsWith(ParishSettingLimits.JpegSignature);
                        imageInvalid = !isPng && !isJpeg;
                        if (!imageInvalid)
                        {
                            storedName = await fileHandler.SaveFileAsAsync(input.Background, ParishFilePaths.ConnectCardFolder, $"{Guid.NewGuid():N}{(isPng ? ParishSettingLimits.PngExtension : ParishSettingLimits.JpgExtension)}");
                            background = new ConnectCardFileDTO { OriginalFileName = Path.GetFileName(input.Background.FileName), StoredFileName = storedName };
                        }
                    }

                    if (imageInvalid)
                    {
                        result.StatusCode = ErrorCodes.UnprocessableEntity;
                        result.StatusMessage = ParishMessages.ConnectCardImageInvalid;
                    }
                    else
                    {
                        input.Content = ConversionHelper.ToSafeRichText(input.Content);
                        var saved = await repository.AddAsync(input, background);
                        (result.StatusCode, result.StatusMessage) = saved.Result > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : MapRefusal((ConnectCardSaveStatus)saved.Result);
                        result.ResultData = saved.Result > 0 ? saved.Result : null;
                        staleFile = saved.Result > 0 ? null : storedName;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveConnectCardFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
                staleFile = storedName;
            }

            if (staleFile is not null)
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(ParishFilePaths.ConnectCardFolder, staleFile));
                }
                catch (Exception ex)
                {
                    AppLogger.LogWarning(logger, ex, ParishLogMessages.ConnectCardFileCleanupFailed, staleFile);
                }
            }

            return result;
        }

        /// <summary>
        /// Stores an uploaded image and adds it to a Gallery Card the caller wrote.
        /// </summary>
        /// <remarks>
        /// Purpose: The image upload of a Gallery Card.
        /// Request Flow: ConnectCardController.SaveConnectCardImage() -> ConnectCardService.AddImageAsync() -> IFileHandlerService.SaveFileAsAsync() and IConnectCardRepository.AddImageAsync().
        /// Validation Details: ConnectCardImageDTOValidator ran before the action (the card, an image of at most 2 MB with a JPEG or PNG extension); the request
        /// must carry a user; the image must start with a JPEG or PNG signature, else nothing is stored.
        /// Business Logic: Takes the extension from the signature, stores the image under a server-chosen name in the connect card folder, then records it; the
        /// file of a refused or failed insert is removed; maps the procedure outcome (MapRefusal).
        /// Repository Interaction: Calls IConnectCardRepository.AddImageAsync().
        /// Response Details: Created with the new id and "Saved Successfully."; BadRequest (no image); UnAuthorized; UnprocessableEntity (not a JPEG or PNG
        /// image); NotFound (not a live Gallery Card of the parish written by the caller); Conflict (the card has the most images); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The card and the image.</param>
        /// <returns>ResultArgs with the outcome and the new image identifier.</returns>
        public async Task<ResultArgs> AddImageAsync(ConnectCardImageDTO input)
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
                    result.StatusMessage = userContext.UserId <= 0 ? ErrorMessages.UnAuthorized : ParishMessages.ConnectCardImageRequired;
                }
                else
                {
                    byte[] header = new byte[ParishSettingLimits.ImageSignatureLength];
                    int read;
                    using (var stream = input.File.OpenReadStream())
                    {
                        read = await stream.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false);
                    }

                    bool isPng = header.AsSpan(0, read).StartsWith(ParishSettingLimits.PngSignature);
                    bool isJpeg = header.AsSpan(0, read).StartsWith(ParishSettingLimits.JpegSignature);
                    if (!isPng && !isJpeg)
                    {
                        result.StatusCode = ErrorCodes.UnprocessableEntity;
                        result.StatusMessage = ParishMessages.ConnectCardImageInvalid;
                    }
                    else
                    {
                        storedName = await fileHandler.SaveFileAsAsync(input.File, ParishFilePaths.ConnectCardFolder, $"{Guid.NewGuid():N}{(isPng ? ParishSettingLimits.PngExtension : ParishSettingLimits.JpgExtension)}");
                        var saved = await repository.AddImageAsync(new ConnectCardImageSaveDTO { CardId = input.CardId, OriginalFileName = Path.GetFileName(input.File.FileName), StoredFileName = storedName, SizeBytes = checked((int)input.File.Length) });
                        (result.StatusCode, result.StatusMessage) = saved.Result > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : MapRefusal((ConnectCardSaveStatus)saved.Result);
                        result.ResultData = saved.Result > 0 ? saved.Result : null;
                        staleFile = saved.Result > 0 ? null : storedName;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveConnectCardImageFailed, input.CardId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
                staleFile = storedName;
            }

            if (staleFile is not null)
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(ParishFilePaths.ConnectCardFolder, staleFile));
                }
                catch (Exception ex)
                {
                    AppLogger.LogWarning(logger, ex, ParishLogMessages.ConnectCardFileCleanupFailed, staleFile);
                }
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a card the caller wrote, and replaces or removes its background.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: ConnectCardController.UpdateConnectCard() -> ConnectCardService.UpdateConnectCardAsync() -> IFileHandlerService.SaveFileAsAsync() and IConnectCardRepository.UpdateAsync().
        /// Validation Details: ConnectCardUpdateDTOValidator ran before the action; the request must carry a user; a new background must start with a JPEG or PNG
        /// signature, else nothing is stored or changed.
        /// Business Logic: Only the author or the Pastor may update; the type is the row's. Without a new background the current one is kept, or removed when RemoveBackground
        /// is set. With one, it is stored first under a server-chosen name (extension from its signature) and sent with the row; after a done update the
        /// background the procedure names (replaced or removed) is deleted, after a refused or failed one the new file is deleted; maps the procedure outcome
        /// (MapRefusal).
        /// Repository Interaction: Calls IConnectCardRepository.UpdateAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; UnprocessableEntity (not a JPEG or PNG image, a role a parish may not address,
        /// fields that do not fit the type); NotFound; Forbidden (neither the author nor the Pastor); Conflict (the name exists); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The form with the identifier and the optional background.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateConnectCardAsync(ConnectCardUpdateDTO input)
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
                    ConnectCardFileDTO? background = null;
                    bool imageInvalid = false;
                    if (input.Background is { Length: > 0 })
                    {
                        byte[] header = new byte[ParishSettingLimits.ImageSignatureLength];
                        int read;
                        using (var stream = input.Background.OpenReadStream())
                        {
                            read = await stream.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false);
                        }

                        bool isPng = header.AsSpan(0, read).StartsWith(ParishSettingLimits.PngSignature);
                        bool isJpeg = header.AsSpan(0, read).StartsWith(ParishSettingLimits.JpegSignature);
                        imageInvalid = !isPng && !isJpeg;
                        if (!imageInvalid)
                        {
                            storedName = await fileHandler.SaveFileAsAsync(input.Background, ParishFilePaths.ConnectCardFolder, $"{Guid.NewGuid():N}{(isPng ? ParishSettingLimits.PngExtension : ParishSettingLimits.JpgExtension)}");
                            background = new ConnectCardFileDTO { OriginalFileName = Path.GetFileName(input.Background.FileName), StoredFileName = storedName };
                        }
                    }

                    if (imageInvalid)
                    {
                        result.StatusCode = ErrorCodes.UnprocessableEntity;
                        result.StatusMessage = ParishMessages.ConnectCardImageInvalid;
                    }
                    else
                    {
                        input.Content = ConversionHelper.ToSafeRichText(input.Content);
                        var saved = await repository.UpdateAsync(input, background);
                        var status = (ConnectCardSaveStatus)saved.Result;
                        (result.StatusCode, result.StatusMessage) = status == ConnectCardSaveStatus.Done ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully) : MapRefusal(status);
                        staleFile = status == ConnectCardSaveStatus.Done ? saved.PreviousFileName : storedName;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveConnectCardFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
                staleFile = storedName;
            }

            if (staleFile is not null)
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(ParishFilePaths.ConnectCardFolder, staleFile));
                }
                catch (Exception ex)
                {
                    AppLogger.LogWarning(logger, ex, ParishLogMessages.ConnectCardFileCleanupFailed, staleFile);
                }
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a card the caller wrote.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid.
        /// Request Flow: ConnectCardController.DeleteConnectCard() -> ConnectCardService.DeleteConnectCardAsync() -> IConnectCardRepository.DeleteAsync().
        /// Validation Details: A non-positive id is not found without a database call; the request must carry a user.
        /// Business Logic: Only the author or the Pastor may delete (soft delete); the background and the gallery images are kept with the row; maps the procedure outcome
        /// (MapRefusal).
        /// Repository Interaction: Calls IConnectCardRepository.DeleteAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; NotFound; Forbidden (neither the author nor the Pastor); InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The card identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteConnectCardAsync(int id)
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
                    var status = id > 0 ? (ConnectCardSaveStatus)(await repository.DeleteAsync(id)).Result : ConnectCardSaveStatus.NotFound;
                    (result.StatusCode, result.StatusMessage) = status == ConnectCardSaveStatus.Done ? (ErrorCodes.Success, ErrorMessages.DeleteSuccess) : MapRefusal(status);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.DeleteConnectCardFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Removes an image of a Gallery Card the caller wrote, and its file.
        /// </summary>
        /// <remarks>
        /// Purpose: The remove action of a gallery image.
        /// Request Flow: ConnectCardController.DeleteConnectCardImage() -> ConnectCardService.RemoveImageAsync() -> IConnectCardRepository.RemoveImageAsync() and IFileHandlerService.DeleteFile().
        /// Validation Details: Non-positive ids are not found without a database call; the request must carry a user.
        /// Business Logic: Removes the row first, then the file it named (never a name from the request); a file that cannot be removed is logged and does not
        /// fail the call; an image of a card the caller did not write is not found.
        /// Repository Interaction: Calls IConnectCardRepository.RemoveImageAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="cardId">The card.</param>
        /// <param name="imageId">The image.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> RemoveImageAsync(int cardId, int imageId)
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
                    var removed = cardId > 0 && imageId > 0 ? await repository.RemoveImageAsync(cardId, imageId) : new ConnectCardImageDeleteResult();
                    var status = (ConnectCardSaveStatus)removed.Result;
                    (result.StatusCode, result.StatusMessage) = status == ConnectCardSaveStatus.Done ? (ErrorCodes.Success, ErrorMessages.DeleteSuccess) : MapRefusal(status);
                    staleFile = status == ConnectCardSaveStatus.Done ? removed.StoredFileName : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.DeleteConnectCardImageFailed, imageId, cardId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            if (staleFile is not null)
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(ParishFilePaths.ConnectCardFolder, staleFile));
                }
                catch (Exception ex)
                {
                    AppLogger.LogWarning(logger, ex, ParishLogMessages.ConnectCardFileCleanupFailed, staleFile);
                }
            }

            return result;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Maps a refused outcome of Parish.usp_ConnectCard_Manage to its status code and catalog message.
        /// </summary>
        /// <param name="status">The procedure outcome.</param>
        /// <returns>The status code and message.</returns>
        public static (int StatusCode, string StatusMessage) MapRefusal(ConnectCardSaveStatus status)
        {
            return status switch
            {
                ConnectCardSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                ConnectCardSaveStatus.Exists => (ErrorCodes.Conflict, ParishMessages.ConnectCardNameExists),
                ConnectCardSaveStatus.NotAuthor => (ErrorCodes.Forbidden, ParishMessages.ConnectCardNotAuthor),
                ConnectCardSaveStatus.TypeFieldsInvalid => (ErrorCodes.UnprocessableEntity, ParishMessages.ConnectCardTypeFieldsInvalid),
                ConnectCardSaveStatus.RoleInvalid => (ErrorCodes.UnprocessableEntity, ParishMessages.ConnectCardRoleInvalid),
                ConnectCardSaveStatus.ImagesTooMany => (ErrorCodes.Conflict, ParishMessages.ConnectCardImagesTooMany),
                ConnectCardSaveStatus.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
            };
        }

        #endregion Helpers
    }
}
