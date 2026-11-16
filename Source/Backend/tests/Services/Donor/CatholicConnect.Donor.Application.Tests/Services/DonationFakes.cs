namespace CatholicConnect.Donor.Application.Tests.Services
{
    /// <summary>
    /// In-memory fake of IEventRepository: answers the configured rows and outcome, records the last input and the recorded image name.
    /// </summary>
    public sealed class FakeEventRepository: IEventRepository
    {
        /// <summary>Gets or sets the event GetByIdAsync answers (null = not a not-deleted event of the organisation).</summary>
        public EventDetailResult? Event { get; set; }

        /// <summary>Gets or sets the stored image file GetImageFileNameAsync answers.</summary>
        public StoredFileResult? StoredFile { get; set; }

        /// <summary>Gets or sets the outcome every write answers.</summary>
        public int Outcome { get; set; } = (int)DonationOutcome.Done;

        /// <summary>Gets or sets the file name DeleteImageAsync answers.</summary>
        public string? DeletedFileName { get; set; }

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the last input received.</summary>
        public object? LastInput { get; private set; }

        /// <summary>Gets the file name AddImageAsync received.</summary>
        public string? SavedFileName { get; private set; }

        /// <summary>Answers a page of one row.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The page.</returns>
        public Task<PagedResult<EventListResult>> GetListAsync(EventQueryDTO query)
        {
            Check(query);
            return Task.FromResult(new PagedResult<EventListResult> { Items = [new EventListResult { EventId = 66 }], TotalCount = 1, PageNumber = 1, PageSize = 10 });
        }

        /// <summary>Answers the configured event.</summary>
        /// <param name="eventId">The event.</param>
        /// <returns>The event, or null.</returns>
        public Task<EventDetailResult?> GetByIdAsync(int eventId)
        {
            Check(eventId);
            return Task.FromResult(Event);
        }

        /// <summary>Answers the configured stored file.</summary>
        /// <param name="eventId">The event.</param>
        /// <param name="imageId">The image.</param>
        /// <returns>The stored file, or null.</returns>
        public Task<StoredFileResult?> GetImageFileNameAsync(int eventId, int imageId)
        {
            Check(imageId);
            return Task.FromResult(StoredFile);
        }

        /// <summary>Answers one picker row.</summary>
        /// <param name="includeDeleted">The switch.</param>
        /// <returns>The events.</returns>
        public Task<List<EventPickerResult>> GetPickerAsync(bool includeDeleted)
        {
            Check(includeDeleted);
            return Task.FromResult<List<EventPickerResult>>([new EventPickerResult { EventId = 66, IsDeleted = includeDeleted }]);
        }

        /// <summary>Answers the configured outcome.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The outcome.</returns>
        public Task<EventSaveResult> CreateAsync(EventCreateDTO input)
        {
            Check(input);
            return Task.FromResult(new EventSaveResult { Outcome = Outcome, EventId = Outcome == (int)DonationOutcome.Done ? 73 : 0 });
        }

        /// <summary>Records the file name and answers the configured outcome.</summary>
        /// <param name="eventId">The event.</param>
        /// <param name="fileName">The stored name.</param>
        /// <returns>The outcome.</returns>
        public Task<EventImageSaveResult> AddImageAsync(int eventId, string fileName)
        {
            Check(eventId);
            SavedFileName = fileName;
            return Task.FromResult(new EventImageSaveResult { Outcome = Outcome, EventId = eventId, EventImageId = Outcome == (int)DonationOutcome.Done ? 9 : 0 });
        }

        /// <summary>Answers the configured outcome.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The outcome.</returns>
        public Task<EventSaveResult> UpdateAsync(EventUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            Check(input);
            return Task.FromResult(new EventSaveResult { Outcome = Outcome, EventId = input.EventId });
        }

        /// <summary>Answers the configured outcome.</summary>
        /// <param name="eventId">The event.</param>
        /// <returns>The outcome.</returns>
        public Task<EventSaveResult> DeleteAsync(int eventId)
        {
            Check(eventId);
            return Task.FromResult(new EventSaveResult { Outcome = Outcome, EventId = eventId });
        }

        /// <summary>Answers the configured outcome and file name.</summary>
        /// <param name="eventId">The event.</param>
        /// <param name="imageId">The image.</param>
        /// <returns>The outcome.</returns>
        public Task<EventImageDeleteResult> DeleteImageAsync(int eventId, int imageId)
        {
            Check(imageId);
            return Task.FromResult(new EventImageDeleteResult { Outcome = Outcome, EventId = eventId, FileName = Outcome == (int)DonationOutcome.Done ? DeletedFileName : null });
        }

        private void Check(object? input)
        {
            LastInput = input;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }
        }
    }

    /// <summary>
    /// In-memory fake of ICategoryRepository: answers the configured row and outcome and records the last input.
    /// </summary>
    public sealed class FakeCategoryRepository: ICategoryRepository
    {
        /// <summary>Gets or sets the category GetByIdAsync answers (null = not the organisation's or the global one).</summary>
        public CategoryResult? Category { get; set; }

        /// <summary>Gets or sets the outcome every write answers.</summary>
        public int Outcome { get; set; } = (int)DonationOutcome.Done;

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the last input received.</summary>
        public object? LastInput { get; private set; }

        /// <summary>Answers a page of one row.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The page.</returns>
        public Task<PagedResult<CategoryResult>> GetListAsync(CategoryQueryDTO query)
        {
            Check(query);
            return Task.FromResult(new PagedResult<CategoryResult> { Items = [new CategoryResult { CategoryId = 17, CategoryName = "General", IsGlobal = true }], TotalCount = 1, PageNumber = 1, PageSize = 10 });
        }

        /// <summary>Answers the configured category.</summary>
        /// <param name="categoryId">The category.</param>
        /// <returns>The category, or null.</returns>
        public Task<CategoryResult?> GetByIdAsync(int categoryId)
        {
            Check(categoryId);
            return Task.FromResult(Category);
        }

        /// <summary>Answers one picker row.</summary>
        /// <returns>The categories.</returns>
        public Task<List<CategoryPickerResult>> GetPickerAsync()
        {
            Check(null);
            return Task.FromResult<List<CategoryPickerResult>>([new CategoryPickerResult { CategoryId = 17, CategoryName = "General", IsGlobal = true }]);
        }

        /// <summary>Answers the configured outcome.</summary>
        /// <param name="input">The name.</param>
        /// <returns>The outcome.</returns>
        public Task<CategorySaveResult> CreateAsync(CategoryCreateDTO input)
        {
            Check(input);
            return Task.FromResult(new CategorySaveResult { Outcome = Outcome, CategoryId = Outcome == (int)DonationOutcome.Done ? 60 : 0 });
        }

        /// <summary>Answers the configured outcome.</summary>
        /// <param name="input">The category and its name.</param>
        /// <returns>The outcome.</returns>
        public Task<CategorySaveResult> UpdateAsync(CategoryUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            Check(input);
            return Task.FromResult(new CategorySaveResult { Outcome = Outcome, CategoryId = input.CategoryId });
        }

        /// <summary>Answers the configured outcome.</summary>
        /// <param name="categoryId">The category.</param>
        /// <returns>The outcome.</returns>
        public Task<CategorySaveResult> DeleteAsync(int categoryId)
        {
            Check(categoryId);
            return Task.FromResult(new CategorySaveResult { Outcome = Outcome, CategoryId = categoryId });
        }

        private void Check(object? input)
        {
            LastInput = input;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }
        }
    }
}
