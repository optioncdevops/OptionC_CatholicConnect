namespace CatholicConnect.Parish.Application.Services.StoreCatalog
{
    /// <summary>
    /// Business-logic implementation of IStoreCatalogService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the Virtual Store as the members see it (every role with a right on the feature): only published items of the categories in use
    ///   of an enabled store, the quantity and the price only as the store setting allows (the procedure applies it); serves the photos from the service file root; maps
    ///   outcomes to catalog messages and explicit status codes and logs failures; the parish is the token's.
    /// </summary>
    public class StoreCatalogService(IStoreCatalogRepository repository, IFileHandlerService fileHandler, UserContextData userContext, ILogger<StoreCatalogService> logger): IStoreCatalogService
    {
        #region GET Methods

        /// <summary>
        /// Returns the store banner: the store, its contact, the notice inside its days and the hours.
        /// </summary>
        /// <remarks>
        /// Purpose: The banner of the member page.
        /// Request Flow: StoreCatalogController.GetCatalogBanner() -> StoreCatalogService.GetCatalogBannerAsync() -> IStoreCatalogRepository.GetBannerAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Answered while the store is not enabled too (IsEnabled false), so the page can say the store is not available.
        /// Repository Interaction: Calls IStoreCatalogRepository.GetBannerAsync().
        /// Response Details: Success with the banner; UnAuthorized; NotFound (the parish is gone); InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the banner.</returns>
        public async Task<ResultArgs> GetCatalogBannerAsync()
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
                    var banner = await repository.GetBannerAsync();
                    result.ResultData = banner;
                    (result.StatusCode, result.StatusMessage) = banner is null ? (ErrorCodes.NotFound, ErrorMessages.NoRecordFound) : (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetStoreCatalogFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the published items.
        /// </summary>
        /// <remarks>
        /// Purpose: The cards of the member catalogue.
        /// Request Flow: StoreCatalogController.GetCatalogItems() -> StoreCatalogService.GetCatalogItemsAsync() -> IStoreCatalogRepository.GetListAsync().
        /// Validation Details: StoreCatalogQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the query on as given; the procedure returns no row while the store is not enabled.
        /// Repository Interaction: Calls IStoreCatalogRepository.GetListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort values and the filters.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetCatalogItemsAsync(StoreCatalogQueryDTO query)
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
                AppLogger.LogError(logger, ex, ParishLogMessages.GetStoreCatalogFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one published item with its photos.
        /// </summary>
        /// <remarks>
        /// Purpose: The Item Details page.
        /// Request Flow: StoreCatalogController.GetCatalogItem() -> StoreCatalogService.GetCatalogItemAsync() -> IStoreCatalogRepository.GetByIdAsync().
        /// Validation Details: A non-positive id is not found without a database call; the request must carry a user.
        /// Business Logic: An item that is not published, of a category not in use, of another parish, or of a store that is not enabled is not found.
        /// Repository Interaction: Calls IStoreCatalogRepository.GetByIdAsync().
        /// Response Details: Success with the item; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The item identifier.</param>
        /// <returns>ResultArgs containing the item.</returns>
        public async Task<ResultArgs> GetCatalogItemAsync(int id)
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
                    var item = id > 0 ? await repository.GetByIdAsync(id) : null;
                    result.ResultData = item;
                    (result.StatusCode, result.StatusMessage) = item is null ? (ErrorCodes.NotFound, ErrorMessages.NoRecordFound) : (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetStoreCatalogFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the featured items and the new arrivals.
        /// </summary>
        /// <remarks>
        /// Purpose: The Featured and New Arrivals rows above the catalogue.
        /// Request Flow: StoreCatalogController.GetCatalogHighlights() -> StoreCatalogService.GetCatalogHighlightsAsync() -> IStoreCatalogRepository.GetHighlightsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: At most twelve of each kind; the page hides an empty row.
        /// Repository Interaction: Calls IStoreCatalogRepository.GetHighlightsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the two lists; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the two lists.</returns>
        public async Task<ResultArgs> GetCatalogHighlightsAsync()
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
                    result.ResultData = await repository.GetHighlightsAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetStoreCatalogFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the categories that hold a published item, with the counts.
        /// </summary>
        /// <remarks>
        /// Purpose: The category chips of the member catalogue.
        /// Request Flow: StoreCatalogController.GetCatalogOptions() -> StoreCatalogService.GetCatalogOptionsAsync() -> IStoreCatalogRepository.GetOptionsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Only the categories in use of an enabled store.
        /// Repository Interaction: Calls IStoreCatalogRepository.GetOptionsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the categories; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the categories.</returns>
        public async Task<ResultArgs> GetCatalogOptionsAsync()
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
                AppLogger.LogError(logger, ex, ParishLogMessages.GetStoreCatalogFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one photo of a published item.
        /// </summary>
        /// <remarks>
        /// Purpose: Show a photo to the members; the browser never receives a path.
        /// Request Flow: StoreCatalogController.GetCatalogImage() -> StoreCatalogService.GetCatalogImageAsync() -> IStoreCatalogRepository.GetImageFileAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: Non-positive ids are not found without a database call; the request must carry a user.
        /// Business Logic: Reads the file under the service file root only, served as PNG or JPEG by its stored extension; a photo of an item that is not published, or a
        /// missing file (logged), answers NotFound.
        /// Repository Interaction: Calls IStoreCatalogRepository.GetImageFileAsync().
        /// Response Details: Success with a FileDownloadResult (image/png or image/jpeg); UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="itemId">The item.</param>
        /// <param name="imageId">The photo.</param>
        /// <returns>ResultArgs containing the image.</returns>
        public async Task<ResultArgs> GetCatalogImageAsync(int itemId, int imageId)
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
                    var file = itemId > 0 && imageId > 0 ? await repository.GetImageFileAsync(itemId, imageId) : null;
                    byte[]? content = file is null ? null : await fileHandler.GetFileAsync(ParishFilePaths.StoreFolder, file.StoredFileName);
                    if (file is not null && content is null)
                    {
                        AppLogger.LogWarning(logger, null, ParishLogMessages.StoreItemFileMissing, itemId);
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
                AppLogger.LogError(logger, ex, ParishLogMessages.GetStoreItemFileFailed, itemId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods
    }
}
