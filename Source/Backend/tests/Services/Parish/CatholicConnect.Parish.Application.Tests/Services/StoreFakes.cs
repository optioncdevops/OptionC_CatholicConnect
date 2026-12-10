namespace CatholicConnect.Parish.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of IStoreCategoryRepository: configured answers, a throw switch and a record of the calls and the last argument.
    /// </summary>
    public sealed class FakeStoreCategoryRepository: IStoreCategoryRepository
    {
        /// <summary>Gets or sets the page answered by GetListAsync.</summary>
        public PagedResult<StoreCategoryResult> Page { get; set; } = new() { Items = [new StoreCategoryResult { Id = 5, Name = "Books", IsInUse = true, PublishedItems = 2, TotalItems = 3 }], TotalCount = 1, PageNumber = 1, PageSize = 10 };

        /// <summary>Gets or sets the category answered by GetByIdAsync.</summary>
        public StoreCategoryResult? Category { get; set; } = new() { Id = 5, Name = "Books", IsInUse = true };

        /// <summary>Gets or sets the categories answered by GetOptionsAsync.</summary>
        public List<LookupResult> Options { get; set; } = [new LookupResult { Id = 5, Name = "Books" }];

        /// <summary>Gets or sets the outcome answered by the writes.</summary>
        public StoreOutcomeResult Outcome { get; set; } = new() { Result = (int)StoreSaveStatus.Done };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Records a call and answers the value, or throws when the switch is on.</summary>
        /// <typeparam name="T">The answer type.</typeparam>
        /// <param name="name">The method name.</param>
        /// <param name="argument">The argument received.</param>
        /// <param name="answer">The configured answer.</param>
        /// <returns>The configured answer.</returns>
        public Task<T> Answer<T>(string name, object? argument, T answer)
        {
            Calls.Add(name);
            ReceivedArgument = argument;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(answer);
        }

        /// <summary>Records the identifier and returns the configured category.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured category.</returns>
        public Task<StoreCategoryResult?> GetByIdAsync(int id)
        {
            return Answer(nameof(GetByIdAsync), id, Category);
        }

        /// <summary>Records the query and returns the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<StoreCategoryResult>> GetListAsync(StoreCategoryQueryDTO query)
        {
            return Answer(nameof(GetListAsync), query, Page);
        }

        /// <summary>Records the call and returns the configured categories.</summary>
        /// <returns>The configured categories.</returns>
        public Task<List<LookupResult>> GetOptionsAsync()
        {
            return Answer(nameof(GetOptionsAsync), null, Options);
        }

        /// <summary>Records the form and returns the configured outcome.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<StoreOutcomeResult> AddAsync(StoreCategoryDTO input)
        {
            return Answer(nameof(AddAsync), input, Outcome);
        }

        /// <summary>Records the form and returns the configured outcome.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<StoreOutcomeResult> UpdateAsync(StoreCategoryUpdateDTO input)
        {
            return Answer(nameof(UpdateAsync), input, Outcome);
        }

        /// <summary>Records the identifier and returns the configured outcome.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<StoreOutcomeResult> DeleteAsync(int id)
        {
            return Answer(nameof(DeleteAsync), id, Outcome);
        }
    }

    /// <summary>
    /// Hand-written fake of IStoreItemRepository: configured answers, a throw switch and a record of the calls, the last argument and the photo ids.
    /// </summary>
    public sealed class FakeStoreItemRepository: IStoreItemRepository
    {
        /// <summary>Gets or sets the page answered by GetListAsync; the query it was asked with is recorded as a copy of its paging.</summary>
        public PagedResult<StoreItemListResult> Page { get; set; } = new()
        {
            Items = [new StoreItemListResult { Id = 5, Name = "Wooden Rosary", Code = "R1", CategoryName = "Devotional Items", Quantity = 4, UnitName = "Piece", AvailabilityId = 1, PublishStatus = 2, LastUpdated = new DateTime(2026, 11, 20, 0, 0, 0, DateTimeKind.Utc) }],
            TotalCount = 1,
            PageNumber = 1,
            PageSize = 10
        };

        /// <summary>Gets or sets the item answered by GetByIdAsync.</summary>
        public StoreItemResult? Item { get; set; } = new()
        {
            Id = 5,
            Name = "Wooden Rosary",
            ShortDescription = "Olive wood.",
            StoreName = "Parish Store",
            PublishStatus = 2,
            Images = [new StoreItemImageResult { Id = 8, OriginalFileName = "a.png", IsMain = false }, new StoreItemImageResult { Id = 9, OriginalFileName = "b.png", IsMain = true }]
        };

        /// <summary>Gets or sets the lists answered by GetOptionsAsync.</summary>
        public StoreItemOptionsResult Options { get; set; } = new() { Categories = [new LookupResult { Id = 5, Name = "Books" }], Units = [new LookupResult { Id = 1, Name = "Piece" }] };

        /// <summary>Gets or sets the dashboard figures answered by GetOverviewAsync.</summary>
        public StoreOverviewResult Overview { get; set; } = new()
        {
            TotalItems = 124,
            PublishedItems = 108,
            DraftItems = 2,
            UnpublishedItems = 14,
            ArchivedItems = 3,
            AvailableItems = 94,
            LowStockItems = 6,
            OutOfStockItems = 8,
            ShowPrices = true,
            Currency = "USD",
            Categories = [new StoreOverviewCategoryResult { Id = 5, Name = "Books", Items = 32 }],
            RecentItems = [new StoreOverviewItemResult { Id = 7, Name = "Wooden Rosary", CategoryName = "Books", Price = 12m, AvailabilityId = 2, PublishStatus = 2, MainImageId = 9, LastUpdated = new DateTime(2026, 11, 24, 14, 15, 0, DateTimeKind.Utc) }]
        };

        /// <summary>Gets or sets the file answered by GetImageFileAsync.</summary>
        public StoreItemFileResult? ImageFile { get; set; }

        /// <summary>Gets or sets the history answered by GetHistoryAsync.</summary>
        public List<StoreItemHistoryResult> History { get; set; } = [new StoreItemHistoryResult { Field = "Quantity", OldValue = "3", NewValue = "4", ChangedAt = new DateTime(2026, 11, 20, 0, 0, 0, DateTimeKind.Utc) }];

        /// <summary>Gets or sets the outcome answered by the writes.</summary>
        public StoreOutcomeResult Outcome { get; set; } = new() { Result = (int)StoreSaveStatus.Done };

        /// <summary>Gets or sets the outcome answered by RemoveImageAsync.</summary>
        public StoreItemImageDeleteResult RemoveOutcome { get; set; } = new() { Result = (int)StoreSaveStatus.Done, StoredFileName = "old.png" };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received (the photo identifier for the photo read and removal).</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Gets the item received by the last photo read or removal, or null for the other methods.</summary>
        public int? ReceivedItemId { get; private set; }

        /// <summary>Gets the paging the list was last asked with (page number and page size).</summary>
        public (int PageNumber, int PageSize)? ListedPaging { get; private set; }

        /// <summary>Records a call and answers the value, or throws when the switch is on.</summary>
        /// <typeparam name="T">The answer type.</typeparam>
        /// <param name="name">The method name.</param>
        /// <param name="argument">The argument received.</param>
        /// <param name="answer">The configured answer.</param>
        /// <param name="itemId">The item of a photo read or removal, or null.</param>
        /// <returns>The configured answer.</returns>
        public Task<T> Answer<T>(string name, object? argument, T answer, int? itemId = null)
        {
            Calls.Add(name);
            ReceivedArgument = argument;
            ReceivedItemId = itemId;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(answer);
        }

        /// <summary>Records the identifier and returns the configured item.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured item.</returns>
        public Task<StoreItemResult?> GetByIdAsync(int id)
        {
            return Answer(nameof(GetByIdAsync), id, Item);
        }

        /// <summary>Records the query (and its paging at the time of the call) and returns the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<StoreItemListResult>> GetListAsync(StoreItemQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            ListedPaging = (query.PageNumber, query.PageSize);
            return Answer(nameof(GetListAsync), query, Page);
        }

        /// <summary>Records the call and returns the configured lists.</summary>
        /// <returns>The configured lists.</returns>
        public Task<StoreItemOptionsResult> GetOptionsAsync()
        {
            return Answer(nameof(GetOptionsAsync), null, Options);
        }

        /// <summary>Records the call and returns the configured dashboard figures.</summary>
        /// <returns>The configured dashboard figures.</returns>
        public Task<StoreOverviewResult> GetOverviewAsync()
        {
            return Answer(nameof(GetOverviewAsync), null, Overview);
        }

        /// <summary>Records the item and the photo and returns the configured file.</summary>
        /// <param name="itemId">The item.</param>
        /// <param name="imageId">The photo.</param>
        /// <returns>The configured file.</returns>
        public Task<StoreItemFileResult?> GetImageFileAsync(int itemId, int imageId)
        {
            return Answer(nameof(GetImageFileAsync), imageId, ImageFile, itemId);
        }

        /// <summary>Records the item and returns the configured history.</summary>
        /// <param name="itemId">The item.</param>
        /// <returns>The configured history.</returns>
        public Task<List<StoreItemHistoryResult>> GetHistoryAsync(int itemId)
        {
            return Answer(nameof(GetHistoryAsync), itemId, History);
        }

        /// <summary>Records the form and returns the configured outcome.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<StoreOutcomeResult> AddAsync(StoreItemDTO input)
        {
            return Answer(nameof(AddAsync), input, Outcome);
        }

        /// <summary>Records the stored photo and returns the configured outcome.</summary>
        /// <param name="input">The item, the file names and the size.</param>
        /// <returns>The configured outcome.</returns>
        public Task<StoreOutcomeResult> AddImageAsync(StoreItemImageSaveDTO input)
        {
            return Answer(nameof(AddImageAsync), input, Outcome);
        }

        /// <summary>Records the form and returns the configured outcome.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<StoreOutcomeResult> UpdateAsync(StoreItemUpdateDTO input)
        {
            return Answer(nameof(UpdateAsync), input, Outcome);
        }

        /// <summary>Records the request and returns the configured outcome.</summary>
        /// <param name="input">The items and the operation.</param>
        /// <returns>The configured outcome.</returns>
        public Task<StoreOutcomeResult> UpdateStatusAsync(StoreItemStatusDTO input)
        {
            return Answer(nameof(UpdateStatusAsync), input, Outcome);
        }

        /// <summary>Records the request and returns the configured outcome.</summary>
        /// <param name="input">The item, the quantity and the reason.</param>
        /// <returns>The configured outcome.</returns>
        public Task<StoreOutcomeResult> UpdateQuantityAsync(StoreItemQuantityDTO input)
        {
            return Answer(nameof(UpdateQuantityAsync), input, Outcome);
        }

        /// <summary>Records the request and returns the configured outcome.</summary>
        /// <param name="input">The rows and the reason.</param>
        /// <returns>The configured outcome.</returns>
        public Task<StoreOutcomeResult> UpdateQuantitiesAsync(StoreItemQuantitiesDTO input)
        {
            return Answer(nameof(UpdateQuantitiesAsync), input, Outcome);
        }

        /// <summary>Records the request and returns the configured outcome.</summary>
        /// <param name="input">The item and the photo.</param>
        /// <returns>The configured outcome.</returns>
        public Task<StoreOutcomeResult> UpdateMainImageAsync(StoreItemMainImageDTO input)
        {
            return Answer(nameof(UpdateMainImageAsync), input, Outcome);
        }

        /// <summary>Records the identifier and returns the configured outcome.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<StoreOutcomeResult> DeleteAsync(int id)
        {
            return Answer(nameof(DeleteAsync), id, Outcome);
        }

        /// <summary>Records the item and the photo and returns the configured removal outcome.</summary>
        /// <param name="itemId">The item.</param>
        /// <param name="imageId">The photo.</param>
        /// <returns>The configured outcome.</returns>
        public Task<StoreItemImageDeleteResult> RemoveImageAsync(int itemId, int imageId)
        {
            return Answer(nameof(RemoveImageAsync), imageId, RemoveOutcome, itemId);
        }
    }

    /// <summary>
    /// Hand-written fake of IStoreCatalogRepository: configured answers, a throw switch and a record of the calls and the last argument.
    /// </summary>
    public sealed class FakeStoreCatalogRepository: IStoreCatalogRepository
    {
        /// <summary>Gets or sets the banner answered by GetBannerAsync.</summary>
        public StoreCatalogBannerResult? Banner { get; set; } = new() { IsEnabled = true, StoreName = "Parish Store", ShowQuantity = true };

        /// <summary>Gets or sets the page answered by GetListAsync.</summary>
        public PagedResult<StoreCatalogItemResult> Page { get; set; } = new() { Items = [new StoreCatalogItemResult { Id = 5, Name = "Wooden Rosary", AvailabilityId = 1 }], TotalCount = 1, PageNumber = 1, PageSize = 10 };

        /// <summary>Gets or sets the item answered by GetByIdAsync.</summary>
        public StoreCatalogItemDetailResult? Item { get; set; } = new() { Id = 5, Name = "Wooden Rosary", AvailabilityId = 1, Images = [new StoreCatalogImageResult { Id = 9, IsMain = true }] };

        /// <summary>Gets or sets the highlights answered by GetHighlightsAsync.</summary>
        public StoreCatalogHighlightsResult Highlights { get; set; } = new() { Featured = [new StoreCatalogItemResult { Id = 5, Name = "Wooden Rosary" }] };

        /// <summary>Gets or sets the categories answered by GetOptionsAsync.</summary>
        public List<StoreCatalogCategoryResult> Options { get; set; } = [new StoreCatalogCategoryResult { Id = 5, Name = "Books", PublishedItems = 2 }];

        /// <summary>Gets or sets the file answered by GetImageFileAsync.</summary>
        public StoreItemFileResult? ImageFile { get; set; }

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received (the photo identifier for the photo read).</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Gets the item received by the last photo read, or null for the other methods.</summary>
        public int? ReceivedItemId { get; private set; }

        /// <summary>Records a call and answers the value, or throws when the switch is on.</summary>
        /// <typeparam name="T">The answer type.</typeparam>
        /// <param name="name">The method name.</param>
        /// <param name="argument">The argument received.</param>
        /// <param name="answer">The configured answer.</param>
        /// <param name="itemId">The item of a photo read, or null.</param>
        /// <returns>The configured answer.</returns>
        public Task<T> Answer<T>(string name, object? argument, T answer, int? itemId = null)
        {
            Calls.Add(name);
            ReceivedArgument = argument;
            ReceivedItemId = itemId;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(answer);
        }

        /// <summary>Records the call and returns the configured banner.</summary>
        /// <returns>The configured banner.</returns>
        public Task<StoreCatalogBannerResult?> GetBannerAsync()
        {
            return Answer(nameof(GetBannerAsync), null, Banner);
        }

        /// <summary>Records the query and returns the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<StoreCatalogItemResult>> GetListAsync(StoreCatalogQueryDTO query)
        {
            return Answer(nameof(GetListAsync), query, Page);
        }

        /// <summary>Records the identifier and returns the configured item.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured item.</returns>
        public Task<StoreCatalogItemDetailResult?> GetByIdAsync(int id)
        {
            return Answer(nameof(GetByIdAsync), id, Item);
        }

        /// <summary>Records the call and returns the configured highlights.</summary>
        /// <returns>The configured highlights.</returns>
        public Task<StoreCatalogHighlightsResult> GetHighlightsAsync()
        {
            return Answer(nameof(GetHighlightsAsync), null, Highlights);
        }

        /// <summary>Records the call and returns the configured categories.</summary>
        /// <returns>The configured categories.</returns>
        public Task<List<StoreCatalogCategoryResult>> GetOptionsAsync()
        {
            return Answer(nameof(GetOptionsAsync), null, Options);
        }

        /// <summary>Records the item and the photo and returns the configured file.</summary>
        /// <param name="itemId">The item.</param>
        /// <param name="imageId">The photo.</param>
        /// <returns>The configured file.</returns>
        public Task<StoreItemFileResult?> GetImageFileAsync(int itemId, int imageId)
        {
            return Answer(nameof(GetImageFileAsync), imageId, ImageFile, itemId);
        }
    }

    /// <summary>
    /// Hand-written fake of IStoreSettingRepository: configured answers, a throw switch and a record of the calls and the last argument.
    /// </summary>
    public sealed class FakeStoreSettingRepository: IStoreSettingRepository
    {
        /// <summary>Gets or sets the settings answered by GetAsync.</summary>
        public StoreSettingResult? Setting { get; set; } = new() { ParishId = 12, StoreName = "Parish Store", StaleAfterDays = 30, ShowQuantity = true };

        /// <summary>Gets or sets the outcome answered by SaveAsync.</summary>
        public StoreOutcomeResult Outcome { get; set; } = new() { Result = (int)StoreSaveStatus.Done };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Records a call and answers the value, or throws when the switch is on.</summary>
        /// <typeparam name="T">The answer type.</typeparam>
        /// <param name="name">The method name.</param>
        /// <param name="argument">The argument received.</param>
        /// <param name="answer">The configured answer.</param>
        /// <returns>The configured answer.</returns>
        public Task<T> Answer<T>(string name, object? argument, T answer)
        {
            Calls.Add(name);
            ReceivedArgument = argument;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(answer);
        }

        /// <summary>Records the call and returns the configured settings.</summary>
        /// <returns>The configured settings.</returns>
        public Task<StoreSettingResult?> GetAsync()
        {
            return Answer(nameof(GetAsync), null, Setting);
        }

        /// <summary>Records the settings and returns the configured outcome.</summary>
        /// <param name="input">The settings and the hours.</param>
        /// <returns>The configured outcome.</returns>
        public Task<StoreOutcomeResult> SaveAsync(StoreSettingDTO input)
        {
            return Answer(nameof(SaveAsync), input, Outcome);
        }
    }

    /// <summary>
    /// Hand-written fake of IStoreUnitRepository: configured answers, a throw switch and a record of the calls and the last argument.
    /// </summary>
    public sealed class FakeStoreUnitRepository: IStoreUnitRepository
    {
        /// <summary>Gets or sets the page answered by GetListAsync.</summary>
        public PagedResult<StoreUnitResult> Page { get; set; } = new() { Items = [new StoreUnitResult { Id = 105, Name = "Bottle", IsActive = true, ItemCount = 2 }], TotalCount = 1, PageNumber = 1, PageSize = 10 };

        /// <summary>Gets or sets the unit answered by GetByIdAsync.</summary>
        public StoreUnitResult? Unit { get; set; } = new() { Id = 105, Name = "Bottle", IsActive = true };

        /// <summary>Gets or sets the outcome answered by the writes.</summary>
        public StoreOutcomeResult Outcome { get; set; } = new() { Result = (int)StoreSaveStatus.Done };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Records a call and answers the value, or throws when the switch is on.</summary>
        /// <typeparam name="T">The answer type.</typeparam>
        /// <param name="name">The method name.</param>
        /// <param name="argument">The argument received.</param>
        /// <param name="answer">The configured answer.</param>
        /// <returns>The configured answer.</returns>
        public Task<T> Answer<T>(string name, object? argument, T answer)
        {
            Calls.Add(name);
            ReceivedArgument = argument;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(answer);
        }

        /// <summary>Records the identifier and returns the configured unit.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured unit.</returns>
        public Task<StoreUnitResult?> GetByIdAsync(int id)
        {
            return Answer(nameof(GetByIdAsync), id, Unit);
        }

        /// <summary>Records the query and returns the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<StoreUnitResult>> GetListAsync(StoreUnitQueryDTO query)
        {
            return Answer(nameof(GetListAsync), query, Page);
        }

        /// <summary>Records the form and returns the configured outcome.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<StoreOutcomeResult> AddAsync(StoreUnitDTO input)
        {
            return Answer(nameof(AddAsync), input, Outcome);
        }

        /// <summary>Records the form and returns the configured outcome.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<StoreOutcomeResult> UpdateAsync(StoreUnitUpdateDTO input)
        {
            return Answer(nameof(UpdateAsync), input, Outcome);
        }

        /// <summary>Records the identifier and returns the configured outcome.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<StoreOutcomeResult> DeleteAsync(int id)
        {
            return Answer(nameof(DeleteAsync), id, Outcome);
        }
    }
}
