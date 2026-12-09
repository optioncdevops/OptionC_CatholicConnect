namespace CatholicConnect.Parish.Application.Services.StoreItem
{
    /// <summary>
    /// Business-logic implementation of IStoreItemService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the Virtual Store items for the staff of the parish (Read/Write on the feature): checks the signature of an uploaded photo (JPEG
    ///   or PNG) and takes its extension from it, stores, serves and removes the photos under the service file root, writes the text of the Announce button, builds the
    ///   print and the export of the items list, maps the typed procedure outcomes to catalog messages and explicit status codes, and logs failures; the parish and the
    ///   user are the token's.
    /// </summary>
    public class StoreItemService(IStoreItemRepository repository, IReportRepository reportRepository, IFileHandlerService fileHandler, UserContextData userContext, ILogger<StoreItemService> logger): IStoreItemService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the items of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Items tab.
        /// Request Flow: StoreItemController.GetStoreItems() -> StoreItemService.GetStoreItemsAsync() -> IStoreItemRepository.GetListAsync().
        /// Validation Details: StoreItemQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the query on as given; the procedure hides the archived items unless the Archived status is asked for.
        /// Repository Interaction: Calls IStoreItemRepository.GetListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort values and the filters.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetStoreItemsAsync(StoreItemQueryDTO query)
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
                AppLogger.LogError(logger, ex, ParishLogMessages.GetStoreItemsFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one item of the parish with its photos.
        /// </summary>
        /// <remarks>
        /// Purpose: The item form and the staff view.
        /// Request Flow: StoreItemController.GetStoreItem() -> StoreItemService.GetStoreItemAsync() -> IStoreItemRepository.GetByIdAsync().
        /// Validation Details: A non-positive id is not found without a database call; the request must carry a user.
        /// Business Logic: An item of another parish is not found.
        /// Repository Interaction: Calls IStoreItemRepository.GetByIdAsync().
        /// Response Details: Success with the item; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The item identifier.</param>
        /// <returns>ResultArgs containing the item.</returns>
        public async Task<ResultArgs> GetStoreItemAsync(int id)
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
                AppLogger.LogError(logger, ex, ParishLogMessages.GetStoreItemsFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the lists of the item form and the filters.
        /// </summary>
        /// <remarks>
        /// Purpose: The Category, Unit, Publish Status and Availability selects.
        /// Request Flow: StoreItemController.GetStoreItemOptions() -> StoreItemService.GetStoreItemOptionsAsync() -> IStoreItemRepository.GetOptionsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: The categories in use of the parish and three fixed lists.
        /// Repository Interaction: Calls IStoreItemRepository.GetOptionsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the lists; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the lists.</returns>
        public async Task<ResultArgs> GetStoreItemOptionsAsync()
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
                AppLogger.LogError(logger, ex, ParishLogMessages.GetStoreItemsFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the figures of the Virtual Store dashboard of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Virtual Store tab of the staff view: the count cards, the availability chart, Items by Category and Recently Updated Items.
        /// Request Flow: StoreItemController.GetStoreItemOverview() -> StoreItemService.GetStoreItemOverviewAsync() -> IStoreItemRepository.GetOverviewAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: None beyond the parish of the token; the procedure counts the live items and answers the price flags of the store.
        /// Repository Interaction: Calls IStoreItemRepository.GetOverviewAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the figures; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the dashboard figures.</returns>
        public async Task<ResultArgs> GetStoreItemOverviewAsync()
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
                    result.ResultData = await repository.GetOverviewAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetStoreItemsFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one photo of an item of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Show a photo to the staff; the browser never receives a path.
        /// Request Flow: StoreItemController.GetStoreItemImage() -> StoreItemService.GetStoreItemImageAsync() -> IStoreItemRepository.GetImageFileAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: Non-positive ids are not found without a database call; the request must carry a user.
        /// Business Logic: Reads the file under the service file root only, served as PNG or JPEG by its stored extension; a photo of another item or parish, or a missing
        /// file (logged), answers NotFound.
        /// Repository Interaction: Calls IStoreItemRepository.GetImageFileAsync().
        /// Response Details: Success with a FileDownloadResult (image/png or image/jpeg); UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="itemId">The item.</param>
        /// <param name="imageId">The photo.</param>
        /// <returns>ResultArgs containing the image.</returns>
        public async Task<ResultArgs> GetStoreItemImageAsync(int itemId, int imageId)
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

        /// <summary>
        /// Returns the last 20 changes of an item of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The History panel of the item form.
        /// Request Flow: StoreItemController.GetStoreItemHistory() -> StoreItemService.GetStoreItemHistoryAsync() -> IStoreItemRepository.GetHistoryAsync().
        /// Validation Details: A non-positive id answers an empty list without a database call; the request must carry a user.
        /// Business Logic: The created, quantity and publish status changes, the latest first; an item of another parish has no changes in the answer.
        /// Repository Interaction: Calls IStoreItemRepository.GetHistoryAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the changes; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="itemId">The item.</param>
        /// <returns>ResultArgs containing the changes.</returns>
        public async Task<ResultArgs> GetStoreItemHistoryAsync(int itemId)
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
                    result.ResultData = itemId > 0 ? await repository.GetHistoryAsync(itemId) : [];
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetStoreItemsFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the text and the photo the Announce button puts into a new announcement.
        /// </summary>
        /// <remarks>
        /// Purpose: The Announce button of an item: the page opens the existing announcement form with this text; nothing is written to the announcements here.
        /// Request Flow: StoreItemController.GetStoreItemAnnouncement() -> StoreItemService.GetStoreItemAnnouncementAsync() -> IStoreItemRepository.GetByIdAsync().
        /// Validation Details: A non-positive id is not found without a database call; the request must carry a user.
        /// Business Logic: The title is the item name; the text is the short description (when there is one) and the "{item} Is Available At {store}." sentence; the photo is
        /// the main one (or the first one); only a published item can be announced.
        /// Repository Interaction: Calls IStoreItemRepository.GetByIdAsync().
        /// Response Details: Success with a StoreItemAnnouncementResult; UnAuthorized; NotFound; Conflict (the item is not published); InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The item identifier.</param>
        /// <returns>ResultArgs containing the announcement text.</returns>
        public async Task<ResultArgs> GetStoreItemAnnouncementAsync(int id)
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
                    if (item is null)
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                    }
                    else if (item.PublishStatus != StoreLimits.PublishStatusPublished)
                    {
                        result.StatusCode = ErrorCodes.Conflict;
                        result.StatusMessage = ParishMessages.StoreItemStatusInvalid;
                    }
                    else
                    {
                        string sentence = string.Format(CultureInfo.InvariantCulture, ParishMessages.StoreAnnouncementText, item.Name, item.StoreName);
                        result.ResultData = new StoreItemAnnouncementResult
                        {
                            ItemId = item.Id,
                            Title = item.Name,
                            Text = string.IsNullOrWhiteSpace(item.ShortDescription) ? sentence : $"{item.ShortDescription} {sentence}",
                            MainImageId = (item.Images.FirstOrDefault(image => image.IsMain) ?? item.Images.FirstOrDefault())?.Id
                        };
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetStoreItemsFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the items list ready to print.
        /// </summary>
        /// <remarks>
        /// Purpose: The Print button of the Items tab.
        /// Request Flow: StoreItemController.PrintStoreItems() -> StoreItemService.PrintStoreItemsAsync() -> IStoreItemRepository.GetListAsync(), IReportRepository.GetHeaderAsync().
        /// Validation Details: StoreItemQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Reads the first ReportLimits.PrintRowsMax rows (the paging of the request is ignored); more matching rows are refused; the letterhead and the logo
        /// are added (a missing logo file is logged and the page is printed without it).
        /// Repository Interaction: Calls IStoreItemRepository.GetListAsync() and IReportRepository.GetHeaderAsync().
        /// Response Details: Success with a ReportPrintResult; UnAuthorized; UnprocessableEntity (too many rows); NotFound (the parish is gone); InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The search, sort values and the filters.</param>
        /// <returns>ResultArgs containing the print data.</returns>
        public async Task<ResultArgs> PrintStoreItemsAsync(StoreItemQueryDTO query)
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
                    query.PageNumber = Constant.Paging.DefaultPageNumber;
                    query.PageSize = ReportLimits.PrintRowsMax;
                    var page = await repository.GetListAsync(query);
                    var header = page.TotalCount > ReportLimits.PrintRowsMax ? null : await reportRepository.GetHeaderAsync();
                    if (page.TotalCount > ReportLimits.PrintRowsMax)
                    {
                        result.StatusCode = ErrorCodes.UnprocessableEntity;
                        result.StatusMessage = ParishMessages.ReportTooManyRowsToPrint;
                    }
                    else if (header is null)
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                    }
                    else
                    {
                        if (!await fileHandler.AttachLogoAsync(header))
                        {
                            AppLogger.LogWarning(logger, null, ParishLogMessages.LogoFileMissing, userContext.ParishId);
                        }

                        result.ResultData = new ReportPrintResult<StoreItemListResult>
                        {
                            Header = header,
                            Title = ReportTexts.StoreItemsTitle,
                            FilterLines =
                            [
                                ReportTexts.ChoiceLine(ReportTexts.AvailabilityHeader, query.AvailabilityId is null ? null : ReportTexts.AvailabilityText(query.AvailabilityId.Value)),
                                ReportTexts.ChoiceLine(ReportTexts.PublishStatusHeader, query.PublishStatus is null ? null : ReportTexts.PublishStatusText(query.PublishStatus.Value)),
                                .. new[] { ReportTexts.SearchLine(query.Search) }.OfType<string>()
                            ],
                            Rows = page.Items,
                            TotalCount = page.TotalCount,
                            PrintedOn = DateTime.UtcNow
                        };
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.StoreItemReportFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the items list as an Excel workbook.
        /// </summary>
        /// <remarks>
        /// Purpose: The Export To Excel button of the Items tab.
        /// Request Flow: StoreItemController.ExportStoreItems() -> StoreItemService.ExportStoreItemsAsync() -> IStoreItemRepository.GetListAsync(), IReportRepository.GetHeaderAsync().
        /// Validation Details: StoreItemQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Reads the first ReportLimits.ExportRowsMax rows (the paging of the request is ignored); more matching rows are refused; the sheet holds the
        /// letterhead, the title, the filters, the typed rows and the "Printed On ... By ..." line (ExcelListWriter).
        /// Repository Interaction: Calls IStoreItemRepository.GetListAsync() and IReportRepository.GetHeaderAsync().
        /// Response Details: Success with a FileDownloadResult (.xlsx); UnAuthorized; UnprocessableEntity (too many rows); NotFound (the parish is gone); InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The search, sort values and the filters.</param>
        /// <returns>ResultArgs containing the file.</returns>
        public async Task<ResultArgs> ExportStoreItemsAsync(StoreItemQueryDTO query)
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
                    query.PageNumber = Constant.Paging.DefaultPageNumber;
                    query.PageSize = ReportLimits.ExportRowsMax;
                    var page = await repository.GetListAsync(query);
                    var header = page.TotalCount > ReportLimits.ExportRowsMax ? null : await reportRepository.GetHeaderAsync();
                    if (page.TotalCount > ReportLimits.ExportRowsMax)
                    {
                        result.StatusCode = ErrorCodes.UnprocessableEntity;
                        result.StatusMessage = ParishMessages.ReportTooManyRowsToExport;
                    }
                    else if (header is null)
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                    }
                    else
                    {
                        var definition = new ExcelListDefinition
                        {
                            SheetName = ReportTexts.StoreItemsTitle,
                            TitleLines = ReportTexts.TitleLines(header, ReportTexts.StoreItemsTitle,
                            [
                                ReportTexts.ChoiceLine(ReportTexts.AvailabilityHeader, query.AvailabilityId is null ? null : ReportTexts.AvailabilityText(query.AvailabilityId.Value)),
                                ReportTexts.ChoiceLine(ReportTexts.PublishStatusHeader, query.PublishStatus is null ? null : ReportTexts.PublishStatusText(query.PublishStatus.Value)),
                                ReportTexts.SearchLine(query.Search)
                            ]),
                            Columns =
                            [
                                new ExcelListColumn { Header = ReportTexts.ItemNameHeader },
                                new ExcelListColumn { Header = ReportTexts.ItemCodeHeader },
                                new ExcelListColumn { Header = ReportTexts.CategoryHeader },
                                new ExcelListColumn { Header = ReportTexts.QuantityHeader, Kind = ExcelListValueKind.Number },
                                new ExcelListColumn { Header = ReportTexts.UnitHeader },
                                new ExcelListColumn { Header = ReportTexts.AvailabilityHeader },
                                new ExcelListColumn { Header = ReportTexts.PublishStatusHeader },
                                new ExcelListColumn { Header = ReportTexts.FeaturedHeader },
                                new ExcelListColumn { Header = ReportTexts.PriceHeader, Kind = ExcelListValueKind.Number },
                                new ExcelListColumn { Header = ReportTexts.LastUpdatedHeader, Kind = ExcelListValueKind.Date }
                            ],
                            Rows =
                            [
                                .. page.Items.Select(row => (IReadOnlyList<object?>)[row.Name, row.Code, row.CategoryName, row.Quantity, row.UnitName, ReportTexts.AvailabilityText(row.AvailabilityId),
                                    ReportTexts.PublishStatusText(row.PublishStatus), row.IsFeatured ? ReportTexts.YesText : ReportTexts.NoText, row.Price, row.LastUpdated])
                            ],
                            FooterLine = ReportTexts.FooterLine(DateTime.UtcNow, header.PrintedBy)
                        };
                        result.ResultData = new FileDownloadResult { Content = ExcelListWriter.Build(definition), ContentType = ExcelWorkbookHelper.ContentType };
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.StoreItemReportFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an item to the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form ("Save" as a Draft, "Save And Publish" as Published).
        /// Request Flow: StoreItemController.SaveStoreItem() -> StoreItemService.AddStoreItemAsync() -> IStoreItemRepository.AddAsync().
        /// Validation Details: StoreItemDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The procedure checks the category (in use), the unit, the quantity, the name in the category and the code in the parish; maps the procedure
        /// outcome (MapRefusal).
        /// Repository Interaction: Calls IStoreItemRepository.AddAsync().
        /// Response Details: Created with "Saved Successfully." and the new id; UnAuthorized; NotFound (the parish is gone); Conflict (the name or the code exists);
        /// UnprocessableEntity (the category is not in use, the unit or the quantity is not valid); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        public async Task<ResultArgs> AddStoreItemAsync(StoreItemDTO input)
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
                    var saved = await repository.AddAsync(input);
                    (result.StatusCode, result.StatusMessage) = saved.Result > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : MapRefusal((StoreSaveStatus)saved.Result);
                    result.ResultData = saved.Result > 0 ? saved.Result : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveStoreItemFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Stores a photo and adds it to an item of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The photo upload of an item.
        /// Request Flow: StoreItemController.SaveStoreItemImage() -> StoreItemService.AddStoreItemImageAsync() -> IFileHandlerService.SaveFileAsAsync() and IStoreItemRepository.AddImageAsync().
        /// Validation Details: StoreItemImageDTOValidator ran before the action (the item, a photo of at most 2 MB with a JPEG or PNG extension); the request must carry a
        /// user; the photo must start with a JPEG or PNG signature, else nothing is stored.
        /// Business Logic: Takes the extension from the signature (never from the client), stores the photo under a server-chosen name in the store folder, then records it;
        /// the file of a refused or failed insert is removed; maps the procedure outcome (MapRefusal).
        /// Repository Interaction: Calls IStoreItemRepository.AddImageAsync().
        /// Response Details: Created with the new id and "Saved Successfully."; BadRequest (no photo); UnAuthorized; UnprocessableEntity (not a JPEG or PNG image);
        /// NotFound (not a live item of the parish); Conflict (the item has the most photos); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The item and the photo.</param>
        /// <returns>ResultArgs with the outcome and the new photo identifier.</returns>
        public async Task<ResultArgs> AddStoreItemImageAsync(StoreItemImageDTO input)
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
                    result.StatusMessage = userContext.UserId <= 0 ? ErrorMessages.UnAuthorized : ParishMessages.StoreImageRequired;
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
                        result.StatusMessage = ParishMessages.StoreImageInvalid;
                    }
                    else
                    {
                        storedName = await fileHandler.SaveFileAsAsync(input.File, ParishFilePaths.StoreFolder, $"{Guid.NewGuid():N}{(isPng ? ParishSettingLimits.PngExtension : ParishSettingLimits.JpgExtension)}");
                        var saved = await repository.AddImageAsync(new StoreItemImageSaveDTO { ItemId = input.ItemId, OriginalFileName = Path.GetFileName(input.File.FileName), StoredFileName = storedName, SizeBytes = checked((int)input.File.Length) });
                        (result.StatusCode, result.StatusMessage) = saved.Result > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : MapRefusal((StoreSaveStatus)saved.Result);
                        result.ResultData = saved.Result > 0 ? saved.Result : null;
                        staleFile = saved.Result > 0 ? null : storedName;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveStoreItemImageFailed, input.ItemId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
                staleFile = storedName;
            }

            if (staleFile is not null)
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(ParishFilePaths.StoreFolder, staleFile));
                }
                catch (Exception ex)
                {
                    AppLogger.LogWarning(logger, ex, ParishLogMessages.StoreItemFileCleanupFailed, staleFile);
                }
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an item of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: StoreItemController.UpdateStoreItem() -> StoreItemService.UpdateStoreItemAsync() -> IStoreItemRepository.UpdateAsync().
        /// Validation Details: StoreItemUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The procedure refuses an archived item and an item someone else changed since the form was read (the row version); maps the procedure outcome
        /// (MapRefusal).
        /// Repository Interaction: Calls IStoreItemRepository.UpdateAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; NotFound; Conflict (the name or the code exists, the item was changed, or it is archived);
        /// UnprocessableEntity (the category is not in use, the unit or the quantity is not valid); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The form with the identifier and the row version.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateStoreItemAsync(StoreItemUpdateDTO input)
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
                    var status = (StoreSaveStatus)(await repository.UpdateAsync(input)).Result;
                    (result.StatusCode, result.StatusMessage) = status == StoreSaveStatus.Done ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully) : MapRefusal(status);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveStoreItemFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Publishes, unpublishes, archives, restores, features or unfeatures one or many items.
        /// </summary>
        /// <remarks>
        /// Purpose: The Publish, Unpublish, Archive, Restore and Feature actions of the Items tab, for one item or the ticked items.
        /// Request Flow: StoreItemController.UpdateStoreItemStatus() -> StoreItemService.UpdateStoreItemStatusAsync() -> IStoreItemRepository.UpdateStatusAsync().
        /// Validation Details: StoreItemStatusDTOValidator ran before the action (one to 200 different items, an operation 1 to 6); the request must carry a user.
        /// Business Logic: The procedure changes only the items whose state fits the operation (Publish needs a category in use) and answers how many it changed. One item:
        /// the message names the operation ("Item Published Successfully."), a refusal says why (MapRefusal). Many items: "{n} Items Updated Successfully."; none changed
        /// is refused.
        /// Repository Interaction: Calls IStoreItemRepository.UpdateStatusAsync().
        /// Response Details: Success with the message; UnAuthorized; NotFound (one item that is not a live item of the parish); Conflict (one item in the wrong state);
        /// UnprocessableEntity (no item could be changed, or the category is not in use); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The items and the operation.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateStoreItemStatusAsync(StoreItemStatusDTO input)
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
                    int changed = (await repository.UpdateStatusAsync(input)).Result;
                    if (changed > 0)
                    {
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = input.Ids.Distinct().Count() > 1 ? string.Format(CultureInfo.InvariantCulture, ParishMessages.StoreItemsUpdated, changed) : input.Operation switch
                        {
                            StoreLimits.OperationPublish => ParishMessages.StoreItemPublished,
                            StoreLimits.OperationUnpublish => ParishMessages.StoreItemUnpublished,
                            StoreLimits.OperationArchive => ParishMessages.StoreItemArchived,
                            StoreLimits.OperationRestore => ParishMessages.StoreItemRestored,
                            _ => ErrorMessages.UpdatedSuccessfully
                        };
                    }
                    else if (input.Ids.Distinct().Count() > 1)
                    {
                        result.StatusCode = ErrorCodes.UnprocessableEntity;
                        result.StatusMessage = ParishMessages.StoreItemsNotChanged;
                    }
                    else
                    {
                        (result.StatusCode, result.StatusMessage) = MapRefusal((StoreSaveStatus)changed);
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveStoreItemFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Sets or adjusts the quantity of one item.
        /// </summary>
        /// <remarks>
        /// Purpose: The Update Quantity box of the Items tab.
        /// Request Flow: StoreItemController.UpdateStoreItemQuantity() -> StoreItemService.UpdateStoreItemQuantityAsync() -> IStoreItemRepository.UpdateQuantityAsync().
        /// Validation Details: StoreItemQuantityDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The procedure refuses an archived item and a result outside 0 to 99,999, and writes the history row with the reason; maps the procedure outcome
        /// (MapRefusal).
        /// Repository Interaction: Calls IStoreItemRepository.UpdateQuantityAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; NotFound; Conflict (the item is archived); UnprocessableEntity (the quantity would leave
        /// the range); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The item, the quantity and the reason.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateStoreItemQuantityAsync(StoreItemQuantityDTO input)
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
                    var status = (StoreSaveStatus)(await repository.UpdateQuantityAsync(input)).Result;
                    (result.StatusCode, result.StatusMessage) = status == StoreSaveStatus.Done ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully) : MapRefusal(status);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveStoreItemFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Sets the quantity of many items in one transaction.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the quantity grid.
        /// Request Flow: StoreItemController.UpdateStoreItemQuantities() -> StoreItemService.UpdateStoreItemQuantitiesAsync() -> IStoreItemRepository.UpdateQuantitiesAsync().
        /// Validation Details: StoreItemQuantitiesDTOValidator ran before the action (one to 200 different items, each quantity 0 to 99,999); the request must carry a user.
        /// Business Logic: The procedure skips archived items and items that do not change, and writes one history row for each changed item; answers how many changed:
        /// "{n} Items Updated Successfully."; none changed is refused.
        /// Repository Interaction: Calls IStoreItemRepository.UpdateQuantitiesAsync().
        /// Response Details: Success with the message; UnAuthorized; UnprocessableEntity (no item changed, or a quantity outside the range); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The rows and the reason.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateStoreItemQuantitiesAsync(StoreItemQuantitiesDTO input)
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
                    int changed = (await repository.UpdateQuantitiesAsync(input)).Result;
                    if (changed > 0)
                    {
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = string.Format(CultureInfo.InvariantCulture, ParishMessages.StoreItemsUpdated, changed);
                    }
                    else
                    {
                        (result.StatusCode, result.StatusMessage) = changed == 0 ? (ErrorCodes.UnprocessableEntity, ParishMessages.StoreItemsNotChanged) : MapRefusal((StoreSaveStatus)changed);
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveStoreItemFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Makes a photo the main photo of its item.
        /// </summary>
        /// <remarks>
        /// Purpose: The "Make Main" action of the photos of an item.
        /// Request Flow: StoreItemController.UpdateStoreItemMainImage() -> StoreItemService.UpdateStoreItemMainImageAsync() -> IStoreItemRepository.UpdateMainImageAsync().
        /// Validation Details: StoreItemMainImageDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: A photo of another item or parish is not found; maps the procedure outcome (MapRefusal).
        /// Repository Interaction: Calls IStoreItemRepository.UpdateMainImageAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The item and the photo.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateStoreItemMainImageAsync(StoreItemMainImageDTO input)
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
                    var status = (StoreSaveStatus)(await repository.UpdateMainImageAsync(input)).Result;
                    (result.StatusCode, result.StatusMessage) = status == StoreSaveStatus.Done ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully) : MapRefusal(status);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveStoreItemImageFailed, input.ItemId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a Draft of the parish that was never published.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the Items tab, for a Draft only.
        /// Request Flow: StoreItemController.DeleteStoreItem() -> StoreItemService.DeleteStoreItemAsync() -> IStoreItemRepository.DeleteAsync().
        /// Validation Details: A non-positive id is not found without a database call; the request must carry a user.
        /// Business Logic: Only a Draft that was never published is deleted (soft delete); any other item is archived instead; maps the procedure outcome (MapRefusal).
        /// Repository Interaction: Calls IStoreItemRepository.DeleteAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; NotFound; Conflict (the item is not a Draft that was never published); InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The item identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteStoreItemAsync(int id)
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
                    var status = id > 0 ? (StoreSaveStatus)(await repository.DeleteAsync(id)).Result : StoreSaveStatus.NotFound;
                    (result.StatusCode, result.StatusMessage) = status == StoreSaveStatus.Done ? (ErrorCodes.Success, ErrorMessages.DeleteSuccess) : MapRefusal(status);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.DeleteStoreItemFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Removes a photo of an item of the parish, and its file.
        /// </summary>
        /// <remarks>
        /// Purpose: The remove action of a photo.
        /// Request Flow: StoreItemController.DeleteStoreItemImage() -> StoreItemService.RemoveStoreItemImageAsync() -> IStoreItemRepository.RemoveImageAsync() and IFileHandlerService.DeleteFile().
        /// Validation Details: Non-positive ids are not found without a database call; the request must carry a user.
        /// Business Logic: Removes the row first, then the file it named (never a name from the request); a file that cannot be removed is logged and does not fail the
        /// call; the next photo becomes the main one when the main photo was removed.
        /// Repository Interaction: Calls IStoreItemRepository.RemoveImageAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="itemId">The item.</param>
        /// <param name="imageId">The photo.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> RemoveStoreItemImageAsync(int itemId, int imageId)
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
                    var removed = itemId > 0 && imageId > 0 ? await repository.RemoveImageAsync(itemId, imageId) : new StoreItemImageDeleteResult();
                    var status = (StoreSaveStatus)removed.Result;
                    (result.StatusCode, result.StatusMessage) = status == StoreSaveStatus.Done ? (ErrorCodes.Success, ErrorMessages.DeleteSuccess) : MapRefusal(status);
                    staleFile = status == StoreSaveStatus.Done ? removed.StoredFileName : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveStoreItemImageFailed, itemId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            if (staleFile is not null)
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(ParishFilePaths.StoreFolder, staleFile));
                }
                catch (Exception ex)
                {
                    AppLogger.LogWarning(logger, ex, ParishLogMessages.StoreItemFileCleanupFailed, staleFile);
                }
            }

            return result;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Maps a refused outcome of Parish.usp_StoreItem_Manage to its status code and catalog message.
        /// </summary>
        /// <param name="status">The procedure outcome.</param>
        /// <returns>The status code and message.</returns>
        public static (int StatusCode, string StatusMessage) MapRefusal(StoreSaveStatus status)
        {
            return status switch
            {
                StoreSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                StoreSaveStatus.NameExists => (ErrorCodes.Conflict, ParishMessages.StoreItemNameExists),
                StoreSaveStatus.CodeExists => (ErrorCodes.Conflict, ParishMessages.StoreItemCodeExists),
                StoreSaveStatus.Changed => (ErrorCodes.Conflict, ParishMessages.StoreItemChanged),
                StoreSaveStatus.NotDeletable => (ErrorCodes.Conflict, ParishMessages.StoreItemNotDeletable),
                StoreSaveStatus.StatusInvalid => (ErrorCodes.Conflict, ParishMessages.StoreItemStatusInvalid),
                StoreSaveStatus.ImagesTooMany => (ErrorCodes.Conflict, ParishMessages.StoreImagesTooMany),
                StoreSaveStatus.NotReversible => (ErrorCodes.Conflict, ParishMessages.StoreMovementNotReversible),
                StoreSaveStatus.InsufficientStock => (ErrorCodes.UnprocessableEntity, ParishMessages.StoreQuantityExceedsStock),
                StoreSaveStatus.ReasonRequired => (ErrorCodes.UnprocessableEntity, ParishMessages.StoreReasonRequired),
                StoreSaveStatus.ReasonCodeInvalid => (ErrorCodes.UnprocessableEntity, ParishMessages.StoreSourceReasonInvalid),
                StoreSaveStatus.DateInvalid => (ErrorCodes.UnprocessableEntity, ParishMessages.StoreMovementDateInvalid),
                StoreSaveStatus.QuantityInvalid => (ErrorCodes.UnprocessableEntity, ParishMessages.StoreQuantityOutOfRange),
                StoreSaveStatus.UnitInvalid => (ErrorCodes.UnprocessableEntity, ParishMessages.StoreUnitInvalid),
                StoreSaveStatus.CategoryInvalid => (ErrorCodes.UnprocessableEntity, ParishMessages.StoreItemCategoryNotInUse),
                StoreSaveStatus.SystemUnit => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                StoreSaveStatus.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
            };
        }

        #endregion Helpers
    }
}
