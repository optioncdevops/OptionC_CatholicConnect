namespace CatholicConnect.Parish.Application.Services.Prayer
{
    /// <summary>
    /// Business service of the Catholic resources of the Parish microservice (Prayer page, feature 131).
    /// Service Responsibility:
    /// - Answers UnAuthorized without a signed-in user, returns the resources and the uploaded file of a resource (read under ParishFilePaths.ResourceFolder only), and logs and
    ///   hides any exception.
    /// </summary>
    public class ResourceService(IResourceRepository repository, IFileHandlerService fileHandler, UserContextData userContext, ILogger<ResourceService> logger): IResourceService
    {
        #region GET Methods

        /// <summary>
        /// Returns the resource links and the items of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Catholic Resources tab of the Prayer page.
        /// Request Flow: ResourceController.GetResources() -> IResourceService.GetResourcesAsync() -> IResourceRepository.GetResourcesAsync().
        /// Validation Details: None.
        /// Business Logic: A caller without a user is refused; the procedure returns the Church's links, the parish's links and the parish's items.
        /// Repository Interaction: Calls IResourceRepository.GetResourcesAsync().
        /// Response Details: Status 200 with the ResourcesResult, 401 or 500.
        /// </remarks>
        /// <returns>A ResultArgs holding a ResourcesResult.</returns>
        public async Task<ResultArgs> GetResourcesAsync()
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
                    result.ResultData = await repository.GetResourcesAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetResourcesFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the uploaded file of one resource of the parish, to be shown inline.
        /// </summary>
        /// <remarks>
        /// Purpose: The file modal of a resource on the Catholic Resources tab; the browser never receives a path.
        /// Request Flow: ResourceController.GetResourceFile() -> IResourceService.GetResourceFileAsync() -> IResourceRepository.GetResourceFileAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: An identifier below 1 is not found without a database call; the request must carry a user.
        /// Business Logic: Reads the file under ParishFilePaths.ResourceFolder of the service file root only, by the stored name of the row (never a name from the request), served
        /// as application/pdf, image/png or image/jpeg by its stored extension and without a download name (inline); a resource of another parish, a resource without a file or a
        /// missing file (logged as a warning) answers NotFound.
        /// Repository Interaction: Calls IResourceRepository.GetResourceFileAsync().
        /// Response Details: Success with a FileDownloadResult; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The resource identifier.</param>
        /// <returns>A ResultArgs holding a FileDownloadResult.</returns>
        public async Task<ResultArgs> GetResourceFileAsync(int id)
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
                    var file = id > 0 ? await repository.GetResourceFileAsync(id) : null;
                    byte[]? content = file is null ? null : await fileHandler.GetFileAsync(ParishFilePaths.ResourceFolder, file.StoredFileName);
                    if (file is not null && content is null)
                    {
                        AppLogger.LogWarning(logger, null, ParishLogMessages.ResourceFileMissing, id, userContext.ParishId);
                    }

                    if (file is null || content is null)
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ParishMessages.CatholicResourceFileNotFound;
                    }
                    else
                    {
                        string extension = Path.GetExtension(file.StoredFileName);
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                        result.ResultData = new FileDownloadResult
                        {
                            Content = content,
                            ContentType = string.Equals(extension, MeetingLimits.PdfExtension, StringComparison.OrdinalIgnoreCase) ? ParishFilePaths.PdfContentType
                                : string.Equals(extension, ParishSettingLimits.PngExtension, StringComparison.OrdinalIgnoreCase) ? ParishFilePaths.PngContentType : ParishFilePaths.JpegContentType
                        };
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetResourceFileFailed, id, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods
    }
}
