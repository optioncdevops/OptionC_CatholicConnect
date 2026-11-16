namespace CatholicConnect.Parish.Application.Services.Post
{
    /// <summary>
    /// Business-logic implementation of IPostService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the blog and forum posts (decision P59), refuses an image on a forum post before anything is stored, checks the
    ///   signature of an uploaded blog image (JPEG or PNG) and takes its extension from it, stores, serves and removes the images under the service file root,
    ///   maps the typed procedure outcomes to catalog messages and explicit status codes, and logs failures; the parish, the user and the role are the token's,
    ///   the kind the controller's (the legacy wrote the images to the public wwwroot under the client's file name).
    /// </summary>
    public class PostService(IPostRepository repository, IFileHandlerService fileHandler, UserContextData userContext, ILogger<PostService> logger): IPostService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the live posts of the kind.
        /// </summary>
        /// <remarks>
        /// Purpose: The Blogs or Forums list.
        /// Request Flow: {Kind}Controller.GetPosts() -> PostService.GetPostsAsync() -> IPostRepository.GetListAsync().
        /// Validation Details: PostQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the query on as given; the procedure keeps to the parish and kind.
        /// Repository Interaction: Calls IPostRepository.GetListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="kind">The post kind.</param>
        /// <param name="query">The paging, search, sort values and the optional category and tag.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetPostsAsync(PostKind kind, PostQueryDTO query)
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
                    result.ResultData = await repository.GetListAsync(kind, query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetPostsFailed, kind, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one live post of the kind with its tags and comments.
        /// </summary>
        /// <remarks>
        /// Purpose: The view and the edit form of a post.
        /// Request Flow: {Kind}Controller.GetPost() -> PostService.GetPostAsync() -> IPostRepository.GetByIdAsync().
        /// Validation Details: A non-positive id is not found without a database call; the request must carry a user.
        /// Business Logic: A post of another parish or kind, or a deleted one, is not found; the caller's reaction and the rights on each comment are the caller's.
        /// Repository Interaction: Calls IPostRepository.GetByIdAsync().
        /// Response Details: Success with the post; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="kind">The post kind.</param>
        /// <param name="id">The post identifier.</param>
        /// <returns>ResultArgs containing the post.</returns>
        public async Task<ResultArgs> GetPostAsync(PostKind kind, int id)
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
                    var post = id > 0 ? await repository.GetByIdAsync(kind, id) : null;
                    result.ResultData = post;
                    (result.StatusCode, result.StatusMessage) = post is null ? (ErrorCodes.NotFound, ErrorMessages.NoRecordFound) : (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetPostsFailed, kind, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the categories and the tags of the parish with their post counts of the kind.
        /// </summary>
        /// <remarks>
        /// Purpose: The Category and Tags selects of the form and the sidebar of the list.
        /// Request Flow: {Kind}Controller.GetPostOptions() -> PostService.GetOptionsAsync() -> IPostRepository.GetOptionsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: The Data Acquisition categories and tags of the parish, each with its number of live posts of the kind.
        /// Repository Interaction: Calls IPostRepository.GetOptionsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the lists; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="kind">The post kind.</param>
        /// <returns>ResultArgs containing the categories and the tags.</returns>
        public async Task<ResultArgs> GetOptionsAsync(PostKind kind)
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
                    result.ResultData = await repository.GetOptionsAsync(kind);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetPostsFailed, kind, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the image of a live post of the kind.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the image of a blog post; the browser never receives a path (the legacy served the public wwwroot folder).
        /// Request Flow: {Kind}Controller.GetPostImage() -> PostService.GetImageAsync() -> IPostRepository.GetImageFileAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: A non-positive id is not found without a database call; the request must carry a user.
        /// Business Logic: Reads the file under the service file root only, served as PNG or JPEG by its stored extension; a post without an image, of another
        /// parish or kind, or a missing file (logged) answers NotFound.
        /// Repository Interaction: Calls IPostRepository.GetImageFileAsync().
        /// Response Details: Success with a FileDownloadResult (image/png or image/jpeg); UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="kind">The post kind.</param>
        /// <param name="id">The post identifier.</param>
        /// <returns>ResultArgs containing the image.</returns>
        public async Task<ResultArgs> GetImageAsync(PostKind kind, int id)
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
                    var file = id > 0 ? await repository.GetImageFileAsync(kind, id) : null;
                    byte[]? content = file is null ? null : await fileHandler.GetFileAsync(ParishFilePaths.PostFolder, file.StoredFileName);
                    if (file is not null && content is null)
                    {
                        AppLogger.LogWarning(logger, null, ParishLogMessages.PostImageMissing, kind, id);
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
                AppLogger.LogError(logger, ex, ParishLogMessages.GetPostImageFailed, kind, id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Stores the image of a blog post when one is uploaded and adds a post of the kind written by the caller.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: {Kind}Controller.SavePost() -> PostService.AddPostAsync() -> IFileHandlerService.SaveFileAsAsync() and IPostRepository.AddAsync().
        /// Validation Details: PostDTOValidator ran before the action (the title, the date, the content, the media link, the category, the tags, an image of at
        /// most 2 MB with a JPEG or PNG extension); the request must carry a user; a forum post with an image is refused before anything is stored; an image must
        /// start with a JPEG or PNG signature, else nothing is stored.
        /// Business Logic: The caller becomes the author; takes the extension from the signature (never from the client), stores the image under a server-chosen
        /// name in the post folder, then records the post; the file of a refused or failed insert is removed; maps the procedure outcome (MapRefusal).
        /// Repository Interaction: Calls IPostRepository.AddAsync().
        /// Response Details: Created with "Saved Successfully." and the new id; UnAuthorized; UnprocessableEntity (an image on a forum post, not a JPEG or PNG
        /// image, a category or tag not of the parish); NotFound (the parish is gone); Conflict (the title exists); InternalServerError (logged).
        /// </remarks>
        /// <param name="kind">The post kind.</param>
        /// <param name="input">The form with the optional image.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        public async Task<ResultArgs> AddPostAsync(PostKind kind, PostDTO input)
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
                else if (kind == PostKind.Forum && input.Image is { Length: > 0 })
                {
                    result.StatusCode = ErrorCodes.UnprocessableEntity;
                    result.StatusMessage = ParishMessages.PostImageNotAllowed;
                }
                else
                {
                    PostFileDTO? image = null;
                    bool imageInvalid = false;
                    if (input.Image is { Length: > 0 })
                    {
                        byte[] header = new byte[ParishSettingLimits.ImageSignatureLength];
                        int read;
                        using (var stream = input.Image.OpenReadStream())
                        {
                            read = await stream.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false);
                        }

                        bool isPng = header.AsSpan(0, read).StartsWith(ParishSettingLimits.PngSignature);
                        bool isJpeg = header.AsSpan(0, read).StartsWith(ParishSettingLimits.JpegSignature);
                        imageInvalid = !isPng && !isJpeg;
                        if (!imageInvalid)
                        {
                            storedName = await fileHandler.SaveFileAsAsync(input.Image, ParishFilePaths.PostFolder, $"{Guid.NewGuid():N}{(isPng ? ParishSettingLimits.PngExtension : ParishSettingLimits.JpgExtension)}");
                            image = new PostFileDTO { OriginalFileName = Path.GetFileName(input.Image.FileName), StoredFileName = storedName };
                        }
                    }

                    if (imageInvalid)
                    {
                        result.StatusCode = ErrorCodes.UnprocessableEntity;
                        result.StatusMessage = ParishMessages.PostImageInvalid;
                    }
                    else
                    {
                        input.Content = ConversionHelper.ToSafeRichText(input.Content) ?? string.Empty;
                        var saved = await repository.AddAsync(kind, input, image);
                        (result.StatusCode, result.StatusMessage) = saved.Result > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : MapRefusal((PostSaveStatus)saved.Result);
                        result.ResultData = saved.Result > 0 ? saved.Result : null;
                        staleFile = saved.Result > 0 ? null : storedName;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SavePostFailed, kind, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
                staleFile = storedName;
            }

            if (staleFile is not null)
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(ParishFilePaths.PostFolder, staleFile));
                }
                catch (Exception ex)
                {
                    AppLogger.LogWarning(logger, ex, ParishLogMessages.PostFileCleanupFailed, staleFile);
                }
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a post of the kind, and replaces or removes its image.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: {Kind}Controller.UpdatePost() -> PostService.UpdatePostAsync() -> IFileHandlerService.SaveFileAsAsync() and IPostRepository.UpdateAsync().
        /// Validation Details: PostUpdateDTOValidator ran before the action; the request must carry a user; a forum post with an image is refused before anything
        /// is stored; a new image must start with a JPEG or PNG signature, else nothing is stored or changed.
        /// Business Logic: Without a new image the current one is kept, or removed when RemoveImage is set. With one, it is stored first under a server-chosen
        /// name (extension from its signature) and sent with the row; after a done update the image the procedure names (replaced or removed) is deleted, after
        /// a refused or failed one the new file is deleted; maps the procedure outcome (MapRefusal).
        /// Repository Interaction: Calls IPostRepository.UpdateAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; UnprocessableEntity (an image on a forum post, not a JPEG or PNG image, a
        /// category or tag not of the parish); NotFound; Conflict (the title exists); InternalServerError (logged).
        /// </remarks>
        /// <param name="kind">The post kind.</param>
        /// <param name="input">The form with the identifier and the optional image.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdatePostAsync(PostKind kind, PostUpdateDTO input)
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
                else if (kind == PostKind.Forum && input.Image is { Length: > 0 })
                {
                    result.StatusCode = ErrorCodes.UnprocessableEntity;
                    result.StatusMessage = ParishMessages.PostImageNotAllowed;
                }
                else
                {
                    PostFileDTO? image = null;
                    bool imageInvalid = false;
                    if (input.Image is { Length: > 0 })
                    {
                        byte[] header = new byte[ParishSettingLimits.ImageSignatureLength];
                        int read;
                        using (var stream = input.Image.OpenReadStream())
                        {
                            read = await stream.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false);
                        }

                        bool isPng = header.AsSpan(0, read).StartsWith(ParishSettingLimits.PngSignature);
                        bool isJpeg = header.AsSpan(0, read).StartsWith(ParishSettingLimits.JpegSignature);
                        imageInvalid = !isPng && !isJpeg;
                        if (!imageInvalid)
                        {
                            storedName = await fileHandler.SaveFileAsAsync(input.Image, ParishFilePaths.PostFolder, $"{Guid.NewGuid():N}{(isPng ? ParishSettingLimits.PngExtension : ParishSettingLimits.JpgExtension)}");
                            image = new PostFileDTO { OriginalFileName = Path.GetFileName(input.Image.FileName), StoredFileName = storedName };
                        }
                    }

                    if (imageInvalid)
                    {
                        result.StatusCode = ErrorCodes.UnprocessableEntity;
                        result.StatusMessage = ParishMessages.PostImageInvalid;
                    }
                    else
                    {
                        input.Content = ConversionHelper.ToSafeRichText(input.Content) ?? string.Empty;
                        var saved = await repository.UpdateAsync(kind, input, image);
                        var status = (PostSaveStatus)saved.Result;
                        (result.StatusCode, result.StatusMessage) = status == PostSaveStatus.Done ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully) : MapRefusal(status);
                        staleFile = status == PostSaveStatus.Done ? saved.PreviousFileName : storedName;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SavePostFailed, kind, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
                staleFile = storedName;
            }

            if (staleFile is not null)
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(ParishFilePaths.PostFolder, staleFile));
                }
                catch (Exception ex)
                {
                    AppLogger.LogWarning(logger, ex, ParishLogMessages.PostFileCleanupFailed, staleFile);
                }
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a post of the kind.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the list and the view.
        /// Request Flow: {Kind}Controller.DeletePost() -> PostService.DeletePostAsync() -> IPostRepository.DeleteAsync().
        /// Validation Details: A non-positive id is not found without a database call; the request must carry a user.
        /// Business Logic: Soft delete; the image is kept with the row; maps the procedure outcome (MapRefusal).
        /// Repository Interaction: Calls IPostRepository.DeleteAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="kind">The post kind.</param>
        /// <param name="id">The post identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeletePostAsync(PostKind kind, int id)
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
                    var status = id > 0 ? (PostSaveStatus)(await repository.DeleteAsync(kind, id)).Result : PostSaveStatus.NotFound;
                    (result.StatusCode, result.StatusMessage) = status == PostSaveStatus.Done ? (ErrorCodes.Success, ErrorMessages.DeleteSuccess) : MapRefusal(status);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.DeletePostFailed, kind, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Maps a refused outcome of Parish.usp_Post_Manage to its status code and catalog message.
        /// </summary>
        /// <param name="status">The procedure outcome.</param>
        /// <returns>The status code and message.</returns>
        public static (int StatusCode, string StatusMessage) MapRefusal(PostSaveStatus status)
        {
            return status switch
            {
                PostSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                PostSaveStatus.Exists => (ErrorCodes.Conflict, ParishMessages.PostTitleExists),
                PostSaveStatus.CategoryInvalid => (ErrorCodes.UnprocessableEntity, ParishMessages.PostCategoryInvalid),
                PostSaveStatus.TagInvalid => (ErrorCodes.UnprocessableEntity, ParishMessages.PostTagInvalid),
                PostSaveStatus.ImageNotAllowed => (ErrorCodes.UnprocessableEntity, ParishMessages.PostImageNotAllowed),
                PostSaveStatus.NotAuthor => (ErrorCodes.Forbidden, ErrorMessages.Forbidden),
                PostSaveStatus.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
            };
        }

        #endregion Helpers
    }
}
