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

        /// <summary>Gets or sets the range GetDateRangeAsync answers (both dates null = no event).</summary>
        public ListDateRangeResult DateRange { get; set; } = new();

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

        /// <summary>Answers the configured date range.</summary>
        /// <returns>The range.</returns>
        public Task<ListDateRangeResult> GetDateRangeAsync()
        {
            Check(null);
            return Task.FromResult(DateRange);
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
        /// <param name="input">The category and its new status.</param>
        /// <returns>The outcome.</returns>
        public Task<CategorySaveResult> ChangeStatusAsync(CategoryStatusDTO input)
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

    /// <summary>
    /// In-memory IInHandRepository: answers the configured lists and outcome, records the last input and can throw.
    /// </summary>
    public sealed class FakeInHandRepository: IInHandRepository
    {
        /// <summary>Gets or sets the group members (null: the group is not the organisation's).</summary>
        public List<InHandPersonResult>? Members { get; set; } = [new InHandPersonResult { UserId = 1389, Name = "Jose, Sumi" }];

        /// <summary>Gets or sets the outcome code of a save.</summary>
        public int Outcome { get; set; } = (int)DonationOutcome.Done;

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the last input.</summary>
        public object? LastInput { get; private set; }

        /// <summary>Records the input of GetPeopleAsync and answers the configured result, or throws when the fake is set to throw.</summary>
        /// <returns>The configured result.</returns>
        public Task<(List<InHandPersonResult> Donors, List<InHandGroupResult> Groups)> GetPeopleAsync()
        {
            Check(null);
            return Task.FromResult<(List<InHandPersonResult>, List<InHandGroupResult>)>(([new InHandPersonResult { UserId = 1396, Name = "Boscosoft, QC" }], [new InHandGroupResult { GroupId = 17, GroupName = "Star Group", IsFamilyGroup = true }]));
        }

        /// <summary>Records the input of GetGroupMembersAsync and answers the configured result, or throws when the fake is set to throw.</summary>
        /// <param name="groupId">The input the service passed.</param>
        /// <returns>The configured result.</returns>
        public Task<List<InHandPersonResult>?> GetGroupMembersAsync(int groupId)
        {
            Check(groupId);
            return Task.FromResult(Members);
        }

        /// <summary>Records the input of CreateAsync and answers the configured result, or throws when the fake is set to throw.</summary>
        /// <param name="input">The input the service passed.</param>
        /// <returns>The configured result.</returns>
        public Task<InHandSaveResult> CreateAsync(InHandCreateDTO input)
        {
            Check(input);
            bool saved = Outcome is (int)DonationOutcome.Done or (int)DonationOutcome.ExistingDonor;
            return Task.FromResult(new InHandSaveResult { Outcome = Outcome, InHandId = saved ? 82 : 0, DonorId = saved ? 2200 : 0 });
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
    /// In-memory IDonationRepository: answers the configured pages, views and outcome, records the last input and can throw.
    /// </summary>
    public sealed class FakeDonationRepository: IDonationRepository
    {
        /// <summary>Gets or sets the single donor view (null: not a member).</summary>
        public DonorDonationsResult? DonorView { get; set; }

        /// <summary>Gets or sets the group page (null: not the organisation's group).</summary>
        public DonationPagedResult<DonationRowResult>? GroupPage { get; set; }

        /// <summary>Gets or sets the history rows.</summary>
        public List<OnlineHistoryItemResult> History { get; set; } = [];

        /// <summary>Gets or sets the outcome code of a cheque status change.</summary>
        public int Outcome { get; set; } = (int)DonationOutcome.Done;

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the last input.</summary>
        public object? LastInput { get; private set; }

        /// <summary>Records the input of GetOnlineAsync and answers the configured result, or throws when the fake is set to throw.</summary>
        /// <param name="query">The input the service passed.</param>
        /// <returns>The configured result.</returns>
        public Task<DonationPagedResult<OnlineDonationResult>> GetOnlineAsync(DonationQueryDTO query)
        {
            Check(query);
            return Task.FromResult(new DonationPagedResult<OnlineDonationResult> { Items = [new OnlineDonationResult { DonorId = 1273, Amount = 8.20m }], TotalCount = 1, TotalAmount = 8.20m, PageNumber = 1, PageSize = 10 });
        }

        /// <summary>Records the input of GetOnlineHistoryAsync and answers the configured result, or throws when the fake is set to throw.</summary>
        /// <param name="query">The input the service passed.</param>
        /// <returns>The configured result.</returns>
        public Task<List<OnlineHistoryItemResult>> GetOnlineHistoryAsync(DonationHistoryQueryDTO query)
        {
            Check(query);
            return Task.FromResult(History);
        }

        /// <summary>Records the input of GetInHandAsync and answers the configured result, or throws when the fake is set to throw.</summary>
        /// <param name="query">The input the service passed.</param>
        /// <returns>The configured result.</returns>
        public Task<DonationPagedResult<InHandDonationResult>> GetInHandAsync(DonationQueryDTO query)
        {
            Check(query);
            return Task.FromResult(new DonationPagedResult<InHandDonationResult> { Items = [new InHandDonationResult { InHandId = 87, Amount = 50m }], TotalCount = 1, TotalAmount = 50m, PageNumber = 1, PageSize = 10 });
        }

        /// <summary>Records the input of GetChequesAsync and answers the configured result, or throws when the fake is set to throw.</summary>
        /// <param name="query">The input the service passed.</param>
        /// <returns>The configured result.</returns>
        public Task<DonationPagedResult<ChequeResult>> GetChequesAsync(DonationQueryDTO query)
        {
            Check(query);
            return Task.FromResult(new DonationPagedResult<ChequeResult> { Items = [new ChequeResult { ChequeId = 5, StatusId = 0 }], TotalCount = 1, TotalAmount = 4m, PageNumber = 1, PageSize = 10 });
        }

        /// <summary>Records the input of GetDonorDonationsAsync and answers the configured result, or throws when the fake is set to throw.</summary>
        /// <param name="query">The input the service passed.</param>
        /// <returns>The configured result.</returns>
        public Task<DonorDonationsResult?> GetDonorDonationsAsync(DonorDonationQueryDTO query)
        {
            Check(query);
            return Task.FromResult(DonorView);
        }

        /// <summary>Records the input of GetGroupDonationsAsync and answers the configured result, or throws when the fake is set to throw.</summary>
        /// <param name="query">The input the service passed.</param>
        /// <returns>The configured result.</returns>
        public Task<DonationPagedResult<DonationRowResult>?> GetGroupDonationsAsync(GroupDonationQueryDTO query)
        {
            Check(query);
            return Task.FromResult(GroupPage);
        }

        /// <summary>Records the input of SetChequeStatusAsync and answers the configured result, or throws when the fake is set to throw.</summary>
        /// <param name="input">The input the service passed.</param>
        /// <returns>The configured result.</returns>
        public Task<ChequeStatusSaveResult> SetChequeStatusAsync(ChequeStatusDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            Check(input);
            return Task.FromResult(new ChequeStatusSaveResult { Outcome = Outcome, ChequeId = input.ChequeId });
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
