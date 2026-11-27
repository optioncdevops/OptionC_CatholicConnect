namespace CatholicConnect.Parish.Application.Tests.Services.StoreItem
{
    /// <summary>
    /// Tests for <see cref="StoreItemService"/>: the list, the read, the options, the history and the photo read (the content type from the stored extension, a missing file
    /// logged, non-positive ids without a call); the text of the Announce button (published only); the print and the export with their row limits and the letterhead; the add
    /// and update with every refused outcome of MapRefusal; the status change of one and of many items with its messages; the quantity and the quantity grid; the main photo;
    /// the delete; the photo upload that checks the signature (JPEG or PNG, else 422 with nothing stored), stores it under a server-chosen name, removes it when the row is
    /// refused or fails; the photo removal with its file; the unauthenticated refusal without a database call; and the logged exception paths.
    /// </summary>
    public class StoreItemServiceTests
    {
        private static readonly byte[] _png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 4, 5, 6, 7];
        private static readonly byte[] _jpeg = [0xFF, 0xD8, 0xFF, 0xE1, 0x00, 0x10, 0x45, 0x78, 0x69, 0x66];

        private static readonly Dictionary<string, byte[]> _notImages = new()
        {
            ["pdf"] = [0x25, 0x50, 0x44, 0x46, 0x2D, 0x31, 0x2E, 0x37],
            ["gif"] = [0x47, 0x49, 0x46, 0x38, 0x39, 0x61, 1, 2],
            ["short png"] = [0x89, 0x50, 0x4E, 0x47],
            ["text"] = [.. Encoding.ASCII.GetBytes("<svg onload=alert(1)>")]
        };

        private readonly FakeStoreItemRepository _repository = new();
        private readonly FakeReportRepository _reports = new();
        private readonly FakeFileHandlerService _files = new();
        private readonly MessageLogger<StoreItemService> _logger = new();

        /// <summary>Gets users that are not signed in (no user, or a non-positive one).</summary>
        public static TheoryData<int> NoUsers { get; } = [0, -1];

        /// <summary>Gets identifiers that are not positive.</summary>
        public static TheoryData<int> NonPositive { get; } = [0, -1];

        /// <summary>Gets each accepted image signature with its stored extension.</summary>
        public static TheoryData<string, string> Signatures { get; } = new()
        {
            { "png", ".png" },
            { "jpeg", ".jpg" }
        };

        /// <summary>Gets the names of contents that are not a JPEG or PNG image by their first bytes.</summary>
        public static TheoryData<string> NotImages { get; } = [.. _notImages.Keys];

        /// <summary>Gets every refused outcome of the procedure with the status code and message MapRefusal gives it.</summary>
        public static TheoryData<StoreSaveStatus, int, string> Refusals { get; } = new()
        {
            { StoreSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound },
            { StoreSaveStatus.NameExists, ErrorCodes.Conflict, ParishMessages.StoreItemNameExists },
            { StoreSaveStatus.CodeExists, ErrorCodes.Conflict, ParishMessages.StoreItemCodeExists },
            { StoreSaveStatus.Changed, ErrorCodes.Conflict, ParishMessages.StoreItemChanged },
            { StoreSaveStatus.NotDeletable, ErrorCodes.Conflict, ParishMessages.StoreItemNotDeletable },
            { StoreSaveStatus.StatusInvalid, ErrorCodes.Conflict, ParishMessages.StoreItemStatusInvalid },
            { StoreSaveStatus.ImagesTooMany, ErrorCodes.Conflict, ParishMessages.StoreImagesTooMany },
            { StoreSaveStatus.QuantityInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.StoreQuantityOutOfRange },
            { StoreSaveStatus.UnitInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.StoreUnitInvalid },
            { StoreSaveStatus.CategoryInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.StoreItemCategoryNotInUse },
            { StoreSaveStatus.ReasonRequired, ErrorCodes.UnprocessableEntity, ParishMessages.StoreReasonRequired },
            { StoreSaveStatus.InsufficientStock, ErrorCodes.UnprocessableEntity, ParishMessages.StoreQuantityExceedsStock },
            { StoreSaveStatus.ReasonCodeInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.StoreSourceReasonInvalid },
            { StoreSaveStatus.DateInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.StoreMovementDateInvalid },
            { StoreSaveStatus.NotReversible, ErrorCodes.Conflict, ParishMessages.StoreMovementNotReversible }
        };

        /// <summary>Gets each single-item status operation with its message.</summary>
        public static TheoryData<byte, string> Operations { get; } = new()
        {
            { StoreLimits.OperationPublish, ParishMessages.StoreItemPublished },
            { StoreLimits.OperationUnpublish, ParishMessages.StoreItemUnpublished },
            { StoreLimits.OperationArchive, ParishMessages.StoreItemArchived },
            { StoreLimits.OperationRestore, ParishMessages.StoreItemRestored },
            { StoreLimits.OperationFeature, ErrorMessages.UpdatedSuccessfully },
            { StoreLimits.OperationUnfeature, ErrorMessages.UpdatedSuccessfully }
        };

        /// <summary>Creates the service over the fakes.</summary>
        /// <param name="user">The user, or null for the signed-in test user.</param>
        /// <returns>The service.</returns>
        private StoreItemService Service(UserContextData? user = null)
        {
            return new StoreItemService(_repository, _reports, _files, user ?? TestUsers.SignedIn(), _logger);
        }

        /// <summary>An uploaded file.</summary>
        /// <param name="content">The content.</param>
        /// <param name="name">The file name.</param>
        /// <returns>The file.</returns>
        private static FormFile Upload(byte[] content, string name)
        {
            return new FormFile(new MemoryStream(content), 0, content.Length, "file", name);
        }

        /// <summary>The path of a stored photo as the fake file handler keeps it.</summary>
        /// <param name="storedName">The stored file name.</param>
        /// <returns>The relative path.</returns>
        private static string Stored(string storedName)
        {
            return $"{ParishFilePaths.StoreFolder}/{storedName}";
        }

        /// <summary>A valid add form.</summary>
        /// <returns>The form.</returns>
        private static StoreItemDTO Form()
        {
            return new StoreItemDTO { CategoryId = 5, Name = "Wooden Rosary", Quantity = 4, PublishAfterSave = true };
        }

        #region Reads

        /// <summary>The list passes the query on and answers the page.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetStoreItemsAsync_PassesTheQueryOn()
        {
            var query = new StoreItemQueryDTO { Search = "ro", CategoryId = 5, StaleOnly = true, SortBy = StoreLimits.SortByUpdated };

            var result = await Service().GetStoreItemsAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Page, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        /// <summary>The read answers the item, or not found; a non-positive id is not found without a call.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetStoreItemAsync_FoundAndNotFound()
        {
            var found = await Service().GetStoreItemAsync(5);
            Assert.Equal(ErrorCodes.Success, found.StatusCode);
            Assert.Same(_repository.Item, found.ResultData);

            _repository.Item = null;
            var missing = await Service().GetStoreItemAsync(6);
            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, missing.StatusMessage);

            _repository.Calls.Clear();
            var none = await Service().GetStoreItemAsync(0);
            Assert.Equal(ErrorCodes.NotFound, none.StatusCode);
            Assert.Empty(_repository.Calls);
        }

        /// <summary>The options and the history are answered; the history of a non-positive item is empty without a call.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task OptionsAndHistory_AreAnswered()
        {
            var options = await Service().GetStoreItemOptionsAsync();
            var history = await Service().GetStoreItemHistoryAsync(5);

            Assert.Same(_repository.Options, options.ResultData);
            Assert.Same(_repository.History, history.ResultData);

            _repository.Calls.Clear();
            var empty = await Service().GetStoreItemHistoryAsync(0);
            Assert.Equal(ErrorCodes.Success, empty.StatusCode);
            Assert.Empty(Assert.IsType<List<StoreItemHistoryResult>>(empty.ResultData));
            Assert.Empty(_repository.Calls);
        }

        /// <summary>The dashboard answers the figures of the repository with one call and the standard message; the counts add up as the procedure promises.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetStoreItemOverviewAsync_AnswersTheFiguresWithOneCall()
        {
            var overview = await Service().GetStoreItemOverviewAsync();

            Assert.Equal(ErrorCodes.Success, overview.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, overview.StatusMessage);
            Assert.Equal([nameof(FakeStoreItemRepository.GetOverviewAsync)], _repository.Calls);
            var figures = Assert.IsType<StoreOverviewResult>(overview.ResultData);
            Assert.Same(_repository.Overview, figures);
            Assert.Equal(figures.PublishedItems + figures.DraftItems + figures.UnpublishedItems, figures.TotalItems);
            Assert.Equal(figures.AvailableItems + figures.LowStockItems + figures.OutOfStockItems, figures.PublishedItems);
        }

        /// <summary>A photo is served from the store folder with the content type of its stored extension; a missing file is logged and not found.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetStoreItemImageAsync_FoundMissingAndUnknown()
        {
            _repository.ImageFile = new StoreItemFileResult { StoredFileName = "a.png", OriginalFileName = "cover" };
            _files.Files[Stored("a.png")] = _png;
            var found = await Service().GetStoreItemImageAsync(5, 9);

            Assert.Equal(ErrorCodes.Success, found.StatusCode);
            Assert.Equal(ParishFilePaths.PngContentType, Assert.IsType<FileDownloadResult>(found.ResultData).ContentType);
            Assert.Equal(9, _repository.ReceivedArgument);
            Assert.Equal(5, _repository.ReceivedItemId);

            _repository.ImageFile = new StoreItemFileResult { StoredFileName = "gone.jpg", OriginalFileName = "cover" };
            var missing = await Service().GetStoreItemImageAsync(5, 9);
            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
            Assert.Equal("A photo of Virtual Store item 5 is missing from the file folder", Assert.Single(_logger.Entries).Message);

            _repository.ImageFile = null;
            Assert.Equal(ErrorCodes.NotFound, (await Service().GetStoreItemImageAsync(5, 9)).StatusCode);
            _repository.Calls.Clear();
            Assert.Equal(ErrorCodes.NotFound, (await Service().GetStoreItemImageAsync(0, 9)).StatusCode);
            Assert.Empty(_repository.Calls);
        }

        /// <summary>A jpg photo is served as JPEG.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetStoreItemImageAsync_Jpg_ServedAsJpeg()
        {
            _repository.ImageFile = new StoreItemFileResult { StoredFileName = "a.jpg", OriginalFileName = "cover" };
            _files.Files[Stored("a.jpg")] = _jpeg;

            var result = await Service().GetStoreItemImageAsync(5, 9);

            Assert.Equal(ParishFilePaths.JpegContentType, Assert.IsType<FileDownloadResult>(result.ResultData).ContentType);
        }

        #endregion Reads

        #region Announcement

        /// <summary>The announcement text holds the item name as the title, the short description and the sentence, and the main photo.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetStoreItemAnnouncementAsync_Published_ReturnsTheText()
        {
            var result = await Service().GetStoreItemAnnouncementAsync(5);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var text = Assert.IsType<StoreItemAnnouncementResult>(result.ResultData);
            Assert.Equal("Wooden Rosary", text.Title);
            Assert.Equal("Olive wood. Wooden Rosary Is Available At Parish Store.", text.Text);
            Assert.Equal(9, text.MainImageId);
            Assert.Equal(5, text.ItemId);
        }

        /// <summary>Without a short description the text is the sentence only, and without a main photo the first photo is used.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetStoreItemAnnouncementAsync_NoDescriptionNoMain_UsesTheSentenceAndTheFirstPhoto()
        {
            _repository.Item!.ShortDescription = null;
            _repository.Item.Images = [new StoreItemImageResult { Id = 3, OriginalFileName = "a.png" }];

            var result = await Service().GetStoreItemAnnouncementAsync(5);

            var text = Assert.IsType<StoreItemAnnouncementResult>(result.ResultData);
            Assert.Equal("Wooden Rosary Is Available At Parish Store.", text.Text);
            Assert.Equal(3, text.MainImageId);
        }

        /// <summary>An item that is not published cannot be announced, an unknown item is not found, and nothing is written.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetStoreItemAnnouncementAsync_NotPublishedOrUnknown_IsRefused()
        {
            _repository.Item!.PublishStatus = StoreLimits.PublishStatusDraft;
            var draft = await Service().GetStoreItemAnnouncementAsync(5);
            Assert.Equal(ErrorCodes.Conflict, draft.StatusCode);
            Assert.Equal(ParishMessages.StoreItemStatusInvalid, draft.StatusMessage);

            _repository.Item = null;
            var missing = await Service().GetStoreItemAnnouncementAsync(5);
            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
            Assert.All(_repository.Calls, call => Assert.Equal(nameof(FakeStoreItemRepository.GetByIdAsync), call));
        }

        #endregion Announcement

        #region Print and export

        /// <summary>The print reads the first rows with the letterhead and the filter lines, ignoring the paging of the request.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task PrintStoreItemsAsync_ReturnsTheRowsWithTheLetterhead()
        {
            var query = new StoreItemQueryDTO { PageNumber = 4, PageSize = 25, Search = "Ro", AvailabilityId = StoreLimits.AvailabilityLowStock, PublishStatus = StoreLimits.PublishStatusPublished };

            var result = await Service().PrintStoreItemsAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var print = Assert.IsType<ReportPrintResult<StoreItemListResult>>(result.ResultData);
            Assert.Equal("Virtual Store Items", print.Title);
            Assert.Equal("Saint Mary", print.Header.ParishName);
            Assert.Equal(["Availability: Low Stock", "Publish Status: Published", "Search: Ro"], print.FilterLines);
            Assert.Same(_repository.Page.Items, print.Rows);
            Assert.Equal<(int, int)?>((Constant.Paging.DefaultPageNumber, ReportLimits.PrintRowsMax), _repository.ListedPaging);
        }

        /// <summary>A print with more rows than the limit is refused with 422 and no letterhead is read.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task PrintStoreItemsAsync_TooManyRows_Returns422()
        {
            _repository.Page.TotalCount = ReportLimits.PrintRowsMax + 1;

            var result = await Service().PrintStoreItemsAsync(new StoreItemQueryDTO());

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(ParishMessages.ReportTooManyRowsToPrint, result.StatusMessage);
            Assert.Equal(0, _reports.Calls);
        }

        /// <summary>A print or an export of a parish that is gone answers not found.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task PrintAndExport_ParishGone_NotFound()
        {
            _reports.Header = null;

            var print = await Service().PrintStoreItemsAsync(new StoreItemQueryDTO());
            var export = await Service().ExportStoreItemsAsync(new StoreItemQueryDTO());

            Assert.All([print, export], result => Assert.Equal(ErrorCodes.NotFound, result.StatusCode));
        }

        /// <summary>The export writes a workbook with the item rows and reads the first export rows.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task ExportStoreItemsAsync_ReturnsAnExcelFile()
        {
            var result = await Service().ExportStoreItemsAsync(new StoreItemQueryDTO { PageNumber = 3, PageSize = 10 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal(ExcelWorkbookHelper.ContentType, file.ContentType);
            Assert.NotEmpty(file.Content);
            Assert.Equal<(int, int)?>((Constant.Paging.DefaultPageNumber, ReportLimits.ExportRowsMax), _repository.ListedPaging);
        }

        /// <summary>An export with more rows than the limit is refused with 422.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task ExportStoreItemsAsync_TooManyRows_Returns422()
        {
            _repository.Page.TotalCount = ReportLimits.ExportRowsMax + 1;

            var result = await Service().ExportStoreItemsAsync(new StoreItemQueryDTO());

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(ParishMessages.ReportTooManyRowsToExport, result.StatusMessage);
        }

        /// <summary>The words of the availability and the publish status.</summary>
        /// <param name="availability">The availability.</param>
        /// <param name="text">The word.</param>
        [Theory]
        [InlineData(StoreLimits.AvailabilityAvailable, "Available")]
        [InlineData(StoreLimits.AvailabilityLowStock, "Low Stock")]
        [InlineData(StoreLimits.AvailabilityOutOfStock, "Out Of Stock")]
        public void ReportTexts_AvailabilityText(byte availability, string text)
        {
            Assert.Equal(text, ReportTexts.AvailabilityText(availability));
            Assert.Null(ReportTexts.AvailabilityText(9));
        }

        /// <summary>The words of the publish status.</summary>
        /// <param name="status">The publish status.</param>
        /// <param name="text">The word.</param>
        [Theory]
        [InlineData(StoreLimits.PublishStatusDraft, "Draft")]
        [InlineData(StoreLimits.PublishStatusPublished, "Published")]
        [InlineData(StoreLimits.PublishStatusUnpublished, "Unpublished")]
        [InlineData(StoreLimits.PublishStatusArchived, "Archived")]
        public void ReportTexts_PublishStatusText(byte status, string text)
        {
            Assert.Equal(text, ReportTexts.PublishStatusText(status));
            Assert.Null(ReportTexts.PublishStatusText(9));
        }

        #endregion Print and export

        #region Add and update

        /// <summary>An add answers Created with "Saved Successfully." and the new identifier.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task AddStoreItemAsync_Done_ReturnsCreatedWithTheId()
        {
            _repository.Outcome = new StoreOutcomeResult { Result = 9 };
            var form = Form();

            var result = await Service().AddStoreItemAsync(form);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(9, result.ResultData);
            Assert.Same(form, _repository.ReceivedArgument);
        }

        /// <summary>An add or an update that the procedure refuses answers the mapped status and message.</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The status code.</param>
        /// <param name="message">The message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Refusals))]
        public async Task AddAndUpdate_Refused_ReturnTheMappedAnswer(StoreSaveStatus status, int code, string message)
        {
            _repository.Outcome = new StoreOutcomeResult { Result = (int)status };

            var added = await Service().AddStoreItemAsync(Form());
            var updated = await Service().UpdateStoreItemAsync(new StoreItemUpdateDTO { Id = 5, RowVersion = 3, CategoryId = 5, Name = "Wooden Rosary" });

            Assert.All([added, updated], result => Assert.Equal(code, result.StatusCode));
            Assert.All([added, updated], result => Assert.Equal(message, result.StatusMessage));
            Assert.Null(added.ResultData);
        }

        /// <summary>A done update answers "Updated Successfully.".</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task UpdateStoreItemAsync_Done_ReturnsUpdatedSuccessfully()
        {
            var result = await Service().UpdateStoreItemAsync(new StoreItemUpdateDTO { Id = 5, RowVersion = 3 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
        }

        /// <summary>An outcome that is not a known refusal answers InternalServerError with the save-failed message.</summary>
        [Fact]
        public void MapRefusal_UnknownOutcome_IsAServerError()
        {
            var (code, message) = StoreItemService.MapRefusal(StoreSaveStatus.Done);

            Assert.Equal(ErrorCodes.InternalServerError, code);
            Assert.Equal(ErrorMessages.SaveFailed, message);
        }

        #endregion Add and update

        #region Status, quantity and main photo

        /// <summary>One item changed answers the message of the operation.</summary>
        /// <param name="operation">The operation.</param>
        /// <param name="message">The message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Operations))]
        public async Task UpdateStoreItemStatusAsync_OneItem_ReturnsTheOperationMessage(byte operation, string message)
        {
            _repository.Outcome = new StoreOutcomeResult { Result = 1 };
            var request = new StoreItemStatusDTO { Ids = [5], Operation = operation };

            var result = await Service().UpdateStoreItemStatusAsync(request);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Same(request, _repository.ReceivedArgument);
        }

        /// <summary>Many items changed answer the count message.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task UpdateStoreItemStatusAsync_ManyItems_ReturnsTheCountMessage()
        {
            _repository.Outcome = new StoreOutcomeResult { Result = 12 };

            var result = await Service().UpdateStoreItemStatusAsync(new StoreItemStatusDTO { Ids = [1, 2, 3], Operation = StoreLimits.OperationArchive });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal("12 Items Updated Successfully.", result.StatusMessage);
        }

        /// <summary>Many items of which none changed are refused with 422.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task UpdateStoreItemStatusAsync_ManyItemsNoneChanged_Returns422()
        {
            _repository.Outcome = new StoreOutcomeResult { Result = 0 };

            var result = await Service().UpdateStoreItemStatusAsync(new StoreItemStatusDTO { Ids = [1, 2], Operation = StoreLimits.OperationPublish });

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(ParishMessages.StoreItemsNotChanged, result.StatusMessage);
        }

        /// <summary>One item that did not change answers the mapped refusal: not found, the wrong state, or the category not in use.</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The status code.</param>
        /// <param name="message">The message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(StoreSaveStatus.NotFound, ErrorCodes.NotFound, "No Record Found.")]
        [InlineData(StoreSaveStatus.StatusInvalid, ErrorCodes.Conflict, "The Item Is Not In A State That Allows This Action.")]
        [InlineData(StoreSaveStatus.CategoryInvalid, ErrorCodes.UnprocessableEntity, "The Selected Category Is Not In Use.")]
        public async Task UpdateStoreItemStatusAsync_OneItemRefused_ReturnsTheMappedAnswer(StoreSaveStatus status, int code, string message)
        {
            _repository.Outcome = new StoreOutcomeResult { Result = (int)status };

            var result = await Service().UpdateStoreItemStatusAsync(new StoreItemStatusDTO { Ids = [5], Operation = StoreLimits.OperationPublish });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        /// <summary>A quantity change answers "Updated Successfully.", or the mapped refusal (archived 409, out of range 422, not found 404).</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The status code.</param>
        /// <param name="message">The message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(StoreSaveStatus.Done, ErrorCodes.Success, "Updated Successfully.")]
        [InlineData(StoreSaveStatus.StatusInvalid, ErrorCodes.Conflict, "The Item Is Not In A State That Allows This Action.")]
        [InlineData(StoreSaveStatus.QuantityInvalid, ErrorCodes.UnprocessableEntity, "The Quantity Must Stay Between 0 And 99999.")]
        [InlineData(StoreSaveStatus.NotFound, ErrorCodes.NotFound, "No Record Found.")]
        public async Task UpdateStoreItemQuantityAsync_AnswersTheOutcome(StoreSaveStatus status, int code, string message)
        {
            _repository.Outcome = new StoreOutcomeResult { Result = (int)status };
            var request = new StoreItemQuantityDTO { Id = 5, Quantity = -2, IsAdjustment = true, Reason = "Gift" };

            var result = await Service().UpdateStoreItemQuantityAsync(request);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Same(request, _repository.ReceivedArgument);
        }

        /// <summary>The quantity grid answers the count of the changed items, or refuses when none changed or a quantity is out of range.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task UpdateStoreItemQuantitiesAsync_AnswersTheCount()
        {
            var request = new StoreItemQuantitiesDTO { Rows = [new StoreItemQuantityRowDTO { ItemId = 5, Quantity = 3 }] };

            _repository.Outcome = new StoreOutcomeResult { Result = 4 };
            var changed = await Service().UpdateStoreItemQuantitiesAsync(request);
            Assert.Equal(ErrorCodes.Success, changed.StatusCode);
            Assert.Equal("4 Items Updated Successfully.", changed.StatusMessage);

            _repository.Outcome = new StoreOutcomeResult { Result = 0 };
            var none = await Service().UpdateStoreItemQuantitiesAsync(request);
            Assert.Equal(ErrorCodes.UnprocessableEntity, none.StatusCode);
            Assert.Equal(ParishMessages.StoreItemsNotChanged, none.StatusMessage);

            _repository.Outcome = new StoreOutcomeResult { Result = (int)StoreSaveStatus.QuantityInvalid };
            var range = await Service().UpdateStoreItemQuantitiesAsync(request);
            Assert.Equal(ErrorCodes.UnprocessableEntity, range.StatusCode);
            Assert.Equal(ParishMessages.StoreQuantityOutOfRange, range.StatusMessage);
        }

        /// <summary>The main photo answers "Updated Successfully.", or not found.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task UpdateStoreItemMainImageAsync_DoneAndNotFound()
        {
            var done = await Service().UpdateStoreItemMainImageAsync(new StoreItemMainImageDTO { ItemId = 5, ImageId = 9 });
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, done.StatusMessage);

            _repository.Outcome = new StoreOutcomeResult { Result = (int)StoreSaveStatus.NotFound };
            var missing = await Service().UpdateStoreItemMainImageAsync(new StoreItemMainImageDTO { ItemId = 5, ImageId = 9 });
            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
        }

        #endregion Status, quantity and main photo

        #region Delete

        /// <summary>A delete answers "Deleted Successfully.", the only-a-Draft refusal, or not found.</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The status code.</param>
        /// <param name="message">The message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(StoreSaveStatus.Done, ErrorCodes.Success, "Deleted Successfully.")]
        [InlineData(StoreSaveStatus.NotDeletable, ErrorCodes.Conflict, "Only A Draft That Was Never Published Can Be Deleted. Archive The Item Instead.")]
        [InlineData(StoreSaveStatus.NotFound, ErrorCodes.NotFound, "No Record Found.")]
        public async Task DeleteStoreItemAsync_AnswersTheOutcome(StoreSaveStatus status, int code, string message)
        {
            _repository.Outcome = new StoreOutcomeResult { Result = (int)status };

            var result = await Service().DeleteStoreItemAsync(5);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        /// <summary>A non-positive identifier is not found without a database call.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(NonPositive))]
        public async Task DeleteStoreItemAsync_NonPositiveId_NotFoundWithoutACall(int id)
        {
            var result = await Service().DeleteStoreItemAsync(id);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Empty(_repository.Calls);
        }

        #endregion Delete

        #region Photos

        /// <summary>A photo is stored under a server-chosen name with the extension of its signature, then recorded, and answers Created with its id.</summary>
        /// <param name="kind">png or jpeg.</param>
        /// <param name="extension">The extension the stored file must have.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Signatures))]
        public async Task AddStoreItemImageAsync_ValidImage_StoresThenRecords(string kind, string extension)
        {
            _repository.Outcome = new StoreOutcomeResult { Result = 31 };
            byte[] content = kind == "png" ? _png : _jpeg;

            var result = await Service().AddStoreItemImageAsync(new StoreItemImageDTO { ItemId = 5, File = Upload(content, "client-chose.exe") });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(31, result.ResultData);
            var saved = Assert.IsType<StoreItemImageSaveDTO>(_repository.ReceivedArgument);
            Assert.Equal(5, saved.ItemId);
            Assert.Equal("client-chose.exe", saved.OriginalFileName);
            Assert.EndsWith(extension, saved.StoredFileName, StringComparison.Ordinal);
            Assert.DoesNotContain("client-chose", saved.StoredFileName, StringComparison.Ordinal);
            Assert.Equal(content.Length, saved.SizeBytes);
            Assert.Equal(content, _files.Files[Stored(saved.StoredFileName)]);
            Assert.Empty(_files.Deleted);
        }

        /// <summary>A file that is not a JPEG or PNG by its first bytes is refused with 422 and nothing is stored or recorded.</summary>
        /// <param name="name">The kind of content.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(NotImages))]
        public async Task AddStoreItemImageAsync_NotAnImage_Returns422WithoutStoring(string name)
        {
            var result = await Service().AddStoreItemImageAsync(new StoreItemImageDTO { ItemId = 5, File = Upload(_notImages[name], "cover.png") });

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(ParishMessages.StoreImageInvalid, result.StatusMessage);
            Assert.Empty(_files.Files);
            Assert.Empty(_repository.Calls);
        }

        /// <summary>A request without a photo answers BadRequest; without a user it answers Unauthorized.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task AddStoreItemImageAsync_NoFileOrNoUser_IsRefused()
        {
            var none = await Service().AddStoreItemImageAsync(new StoreItemImageDTO { ItemId = 5 });
            Assert.Equal(ErrorCodes.BadRequest, none.StatusCode);
            Assert.Equal(ParishMessages.StoreImageRequired, none.StatusMessage);

            var anonymous = await Service(TestUsers.Anonymous()).AddStoreItemImageAsync(new StoreItemImageDTO { ItemId = 5, File = Upload(_png, "a.png") });
            Assert.Equal(ErrorCodes.UnAuthorized, anonymous.StatusCode);
            Assert.Empty(_files.Files);
            Assert.Empty(_repository.Calls);
        }

        /// <summary>A photo the procedure refuses (not found, five already) is removed again and the mapped answer is returned.</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The status code.</param>
        /// <param name="message">The message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(StoreSaveStatus.NotFound, ErrorCodes.NotFound, "No Record Found.")]
        [InlineData(StoreSaveStatus.ImagesTooMany, ErrorCodes.Conflict, "An Item Can Have At Most 5 Photos.")]
        public async Task AddStoreItemImageAsync_Refused_RemovesTheFile(StoreSaveStatus status, int code, string message)
        {
            _repository.Outcome = new StoreOutcomeResult { Result = (int)status };

            var result = await Service().AddStoreItemImageAsync(new StoreItemImageDTO { ItemId = 5, File = Upload(_png, "a.png") });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Empty(_files.Files);
            Assert.Single(_files.Deleted);
        }

        /// <summary>A photo whose record fails is removed again and the failure is logged.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task AddStoreItemImageAsync_RepositoryThrows_RemovesTheFileAndLogs()
        {
            _repository.Throws = true;

            var result = await Service().AddStoreItemImageAsync(new StoreItemImageDTO { ItemId = 5, File = Upload(_png, "a.png") });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Empty(_files.Files);
            Assert.Single(_files.Deleted);
            Assert.Equal("Error while changing a photo of Virtual Store item 5 by user 7", Assert.Single(_logger.Entries).Message);
        }

        /// <summary>A removal of the stale photo that fails still answers the refusal and logs a warning.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task AddStoreItemImageAsync_CleanupFails_StillAnswersTheRefusal()
        {
            _repository.Outcome = new StoreOutcomeResult { Result = (int)StoreSaveStatus.ImagesTooMany };
            _files.DeleteThrows = true;

            var result = await Service().AddStoreItemImageAsync(new StoreItemImageDTO { ItemId = 5, File = Upload(_png, "a.png") });

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(LogLevel.Warning, Assert.Single(_logger.Entries).Level);
        }

        /// <summary>A removed photo deletes the file the procedure named, never a name from the request.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task RemoveStoreItemImageAsync_Done_DeletesTheNamedFile()
        {
            _files.Files[Stored("old.png")] = _png;

            var result = await Service().RemoveStoreItemImageAsync(5, 9);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
            Assert.Equal([Stored("old.png")], _files.Deleted);
            Assert.Equal(9, _repository.ReceivedArgument);
            Assert.Equal(5, _repository.ReceivedItemId);
        }

        /// <summary>A photo that is not found answers 404 and deletes nothing; non-positive ids are not found without a call.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task RemoveStoreItemImageAsync_NotFound_DeletesNothing()
        {
            _repository.RemoveOutcome = new StoreItemImageDeleteResult { Result = (int)StoreSaveStatus.NotFound };
            var missing = await Service().RemoveStoreItemImageAsync(5, 9);
            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
            Assert.Empty(_files.Deleted);

            _repository.Calls.Clear();
            Assert.Equal(ErrorCodes.NotFound, (await Service().RemoveStoreItemImageAsync(0, 9)).StatusCode);
            Assert.Equal(ErrorCodes.NotFound, (await Service().RemoveStoreItemImageAsync(5, -1)).StatusCode);
            Assert.Empty(_repository.Calls);
        }

        /// <summary>A file that cannot be removed is logged and does not fail the call.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task RemoveStoreItemImageAsync_CleanupFails_StillDone()
        {
            _files.DeleteThrows = true;

            var result = await Service().RemoveStoreItemImageAsync(5, 9);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal("The Virtual Store photo old.png could not be removed", Assert.Single(_logger.Entries).Message);
        }

        #endregion Photos

        #region Security and failures

        /// <summary>Every method answers Unauthorized without a database call when no user is signed in.</summary>
        /// <param name="userId">The user.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(NoUsers))]
        public async Task EveryMethod_NoUser_ReturnsUnauthorizedWithoutACall(int userId)
        {
            var service = Service(new UserContextData { UserId = userId, ParishId = 12 });
            var query = new StoreItemQueryDTO();

            ResultArgs[] results =
            [
                await service.GetStoreItemsAsync(query), await service.GetStoreItemAsync(5), await service.GetStoreItemOptionsAsync(), await service.GetStoreItemOverviewAsync(), await service.GetStoreItemImageAsync(5, 9),
                await service.GetStoreItemHistoryAsync(5), await service.GetStoreItemAnnouncementAsync(5), await service.PrintStoreItemsAsync(query), await service.ExportStoreItemsAsync(query),
                await service.AddStoreItemAsync(Form()), await service.UpdateStoreItemAsync(new StoreItemUpdateDTO { Id = 5, RowVersion = 3 }),
                await service.UpdateStoreItemStatusAsync(new StoreItemStatusDTO { Ids = [5], Operation = StoreLimits.OperationPublish }),
                await service.UpdateStoreItemQuantityAsync(new StoreItemQuantityDTO { Id = 5, Quantity = 1 }), await service.UpdateStoreItemQuantitiesAsync(new StoreItemQuantitiesDTO()),
                await service.UpdateStoreItemMainImageAsync(new StoreItemMainImageDTO { ItemId = 5, ImageId = 9 }), await service.DeleteStoreItemAsync(5), await service.RemoveStoreItemImageAsync(5, 9)
            ];

            Assert.All(results, result => Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage));
            Assert.Empty(_repository.Calls);
            Assert.Equal(0, _reports.Calls);
        }

        /// <summary>An exception answers InternalServerError, returns no exception text and no data, and logs once for each method.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task EveryMethod_RepositoryThrows_ReturnsInternalServerErrorAndLogs()
        {
            _repository.Throws = true;
            var service = Service();
            var query = new StoreItemQueryDTO();

            ResultArgs[] results =
            [
                await service.GetStoreItemsAsync(query), await service.GetStoreItemAsync(5), await service.GetStoreItemOptionsAsync(), await service.GetStoreItemOverviewAsync(), await service.GetStoreItemImageAsync(5, 9),
                await service.GetStoreItemHistoryAsync(5), await service.GetStoreItemAnnouncementAsync(5), await service.PrintStoreItemsAsync(query), await service.ExportStoreItemsAsync(query),
                await service.AddStoreItemAsync(Form()), await service.UpdateStoreItemAsync(new StoreItemUpdateDTO { Id = 5, RowVersion = 3 }),
                await service.UpdateStoreItemStatusAsync(new StoreItemStatusDTO { Ids = [5], Operation = StoreLimits.OperationPublish }),
                await service.UpdateStoreItemQuantityAsync(new StoreItemQuantityDTO { Id = 5, Quantity = 1 }), await service.UpdateStoreItemQuantitiesAsync(new StoreItemQuantitiesDTO()),
                await service.UpdateStoreItemMainImageAsync(new StoreItemMainImageDTO { ItemId = 5, ImageId = 9 }), await service.DeleteStoreItemAsync(5), await service.RemoveStoreItemImageAsync(5, 9)
            ];

            Assert.All(results, result => Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage));
            Assert.All(results, result => Assert.Null(result.ResultData));
            Assert.Equal(results.Length, _logger.Entries.Count(entry => entry.Level == LogLevel.Error));
            Assert.Contains(_logger.Entries, entry => entry.Message == "Error while deleting Virtual Store item 5 by user 7");
            Assert.Contains(_logger.Entries, entry => entry.Message == "Error while printing or exporting the Virtual Store items of parish 12");
        }

        /// <summary>A null input is refused before anything happens.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task NullInputs_Throw()
        {
            var service = Service();

            await Assert.ThrowsAsync<ArgumentNullException>(() => service.GetStoreItemsAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => service.PrintStoreItemsAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => service.ExportStoreItemsAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => service.AddStoreItemAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => service.AddStoreItemImageAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => service.UpdateStoreItemAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => service.UpdateStoreItemStatusAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => service.UpdateStoreItemQuantityAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => service.UpdateStoreItemQuantitiesAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => service.UpdateStoreItemMainImageAsync(null!));
        }

        #endregion Security and failures
    }
}
