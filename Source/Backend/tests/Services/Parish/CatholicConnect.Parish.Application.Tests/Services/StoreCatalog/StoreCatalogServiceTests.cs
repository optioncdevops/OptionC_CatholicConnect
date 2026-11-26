namespace CatholicConnect.Parish.Application.Tests.Services.StoreCatalog
{
    /// <summary>
    /// Tests for <see cref="StoreCatalogService"/>: the banner (also answered while the store is off), the list, one item (found, not found, a non-positive id without a
    /// database call), the highlights and the category filter; the photo read (found, the content type from the stored extension, a missing file logged and not found, an
    /// unknown photo, non-positive ids without a call); the unauthenticated refusal without a database call; and the logged exception paths.
    /// </summary>
    public class StoreCatalogServiceTests
    {
        private static readonly byte[] _png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 4, 5];

        private readonly FakeStoreCatalogRepository _repository = new();
        private readonly FakeFileHandlerService _files = new();
        private readonly MessageLogger<StoreCatalogService> _logger = new();

        /// <summary>Gets users that are not signed in (no user, or a non-positive one).</summary>
        public static TheoryData<int> NoUsers { get; } = [0, -1];

        /// <summary>Gets identifiers that are not positive.</summary>
        public static TheoryData<int> NonPositive { get; } = [0, -1];

        /// <summary>Gets each stored extension with the content type it is served with.</summary>
        public static TheoryData<string, string> ContentTypes { get; } = new()
        {
            { "a.png", ParishFilePaths.PngContentType },
            { "a.jpg", ParishFilePaths.JpegContentType }
        };

        /// <summary>Creates the service over the fakes.</summary>
        /// <param name="user">The user, or null for the signed-in test user.</param>
        /// <returns>The service.</returns>
        private StoreCatalogService Service(UserContextData? user = null)
        {
            return new StoreCatalogService(_repository, _files, user ?? TestUsers.SignedIn(), _logger);
        }

        /// <summary>The banner is answered, also while the store is not enabled, so the page can say it is not available.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetCatalogBannerAsync_StoreOff_StillAnswersTheBanner()
        {
            _repository.Banner = new StoreCatalogBannerResult { IsEnabled = false, StoreName = "Parish Store" };

            var result = await Service().GetCatalogBannerAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.False(Assert.IsType<StoreCatalogBannerResult>(result.ResultData).IsEnabled);
        }

        /// <summary>A parish that is gone has no banner.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetCatalogBannerAsync_ParishGone_NotFound()
        {
            _repository.Banner = null;

            var result = await Service().GetCatalogBannerAsync();

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        /// <summary>The list passes the query on as given and answers the page.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetCatalogItemsAsync_PassesTheQueryOn()
        {
            var query = new StoreCatalogQueryDTO { Search = "ros", CategoryId = 5, AvailabilityId = StoreLimits.AvailabilityLowStock, SortBy = StoreLimits.SortByPrice };

            var result = await Service().GetCatalogItemsAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Page, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        /// <summary>One item is answered, or not found.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetCatalogItemAsync_FoundAndNotFound()
        {
            var found = await Service().GetCatalogItemAsync(5);

            Assert.Equal(ErrorCodes.Success, found.StatusCode);
            Assert.Same(_repository.Item, found.ResultData);

            _repository.Item = null;
            var missing = await Service().GetCatalogItemAsync(6);

            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, missing.StatusMessage);
        }

        /// <summary>A non-positive identifier is not found without a database call.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(NonPositive))]
        public async Task GetCatalogItemAsync_NonPositiveId_NotFoundWithoutACall(int id)
        {
            var result = await Service().GetCatalogItemAsync(id);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Empty(_repository.Calls);
        }

        /// <summary>The highlights and the category filter are answered.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task HighlightsAndOptions_AreAnswered()
        {
            var highlights = await Service().GetCatalogHighlightsAsync();
            var options = await Service().GetCatalogOptionsAsync();

            Assert.Same(_repository.Highlights, highlights.ResultData);
            Assert.Same(_repository.Options, options.ResultData);
            Assert.All([highlights, options], result => Assert.Equal(ErrorCodes.Success, result.StatusCode));
        }

        /// <summary>A photo is served from the store folder with the content type of its stored extension.</summary>
        /// <param name="storedName">The stored file name.</param>
        /// <param name="contentType">The content type.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(ContentTypes))]
        public async Task GetCatalogImageAsync_Found_ServesTheFile(string storedName, string contentType)
        {
            _repository.ImageFile = new StoreItemFileResult { StoredFileName = storedName, OriginalFileName = "cover" };
            _files.Files[$"{ParishFilePaths.StoreFolder}/{storedName}"] = _png;

            var result = await Service().GetCatalogImageAsync(5, 9);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal(contentType, file.ContentType);
            Assert.Equal(_png, file.Content);
            Assert.Equal(9, _repository.ReceivedArgument);
            Assert.Equal(5, _repository.ReceivedItemId);
        }

        /// <summary>A photo the procedure does not know is not found, and nothing is read.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetCatalogImageAsync_Unknown_NotFound()
        {
            var result = await Service().GetCatalogImageAsync(5, 9);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Empty(_logger.Entries);
        }

        /// <summary>A photo whose file is missing is not found and logged.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetCatalogImageAsync_FileMissing_NotFoundAndLogged()
        {
            _repository.ImageFile = new StoreItemFileResult { StoredFileName = "gone.png", OriginalFileName = "cover" };

            var result = await Service().GetCatalogImageAsync(5, 9);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal("A photo of Virtual Store item 5 is missing from the file folder", Assert.Single(_logger.Entries).Message);
        }

        /// <summary>Non-positive ids are not found without a database call.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetCatalogImageAsync_NonPositiveIds_NotFoundWithoutACall()
        {
            var first = await Service().GetCatalogImageAsync(0, 9);
            var second = await Service().GetCatalogImageAsync(5, -1);

            Assert.All([first, second], result => Assert.Equal(ErrorCodes.NotFound, result.StatusCode));
            Assert.Empty(_repository.Calls);
        }

        /// <summary>Every method answers Unauthorized without a database call when no user is signed in.</summary>
        /// <param name="userId">The user.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(NoUsers))]
        public async Task EveryMethod_NoUser_ReturnsUnauthorizedWithoutACall(int userId)
        {
            var service = Service(new UserContextData { UserId = userId, ParishId = 12 });

            ResultArgs[] results =
            [
                await service.GetCatalogBannerAsync(), await service.GetCatalogItemsAsync(new StoreCatalogQueryDTO()), await service.GetCatalogItemAsync(5),
                await service.GetCatalogHighlightsAsync(), await service.GetCatalogOptionsAsync(), await service.GetCatalogImageAsync(5, 9)
            ];

            Assert.All(results, result => Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode));
            Assert.Empty(_repository.Calls);
        }

        /// <summary>An exception answers InternalServerError and logs the context's values; no exception text is returned.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task EveryMethod_RepositoryThrows_ReturnsInternalServerErrorAndLogs()
        {
            _repository.Throws = true;
            var service = Service();

            ResultArgs[] results =
            [
                await service.GetCatalogBannerAsync(), await service.GetCatalogItemsAsync(new StoreCatalogQueryDTO()), await service.GetCatalogItemAsync(5),
                await service.GetCatalogHighlightsAsync(), await service.GetCatalogOptionsAsync(), await service.GetCatalogImageAsync(5, 9)
            ];

            Assert.All(results, result => Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage));
            Assert.Equal(5, _logger.Entries.Count(entry => entry.Message == "Error while reading the Virtual Store catalogue of parish 12"));
            Assert.Equal("Error while reading a photo of Virtual Store item 5", _logger.Entries[^1].Message);
        }

        /// <summary>A null query is refused before anything happens.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetCatalogItemsAsync_NullQuery_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetCatalogItemsAsync(null!));
        }
    }
}
