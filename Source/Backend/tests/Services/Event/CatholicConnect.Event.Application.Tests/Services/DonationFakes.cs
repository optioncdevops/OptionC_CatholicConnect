namespace CatholicConnect.Event.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of IDonationRepository: answers with the values a test sets and records what it was asked.
    /// </summary>
    public sealed class FakeDonationRepository: IDonationRepository
    {
        /// <summary>Gets or sets the page answered by GetDonationListAsync (null: the event is not of the parish).</summary>
        public DonationPage? Page { get; set; } = new();

        /// <summary>Gets or sets the form answered by GetDonationByIdAsync (null: the event is not of the parish).</summary>
        public DonationFormResult? Form { get; set; } = new();

        /// <summary>Gets or sets the outcome answered by the write methods.</summary>
        public ContentSaveResult Outcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> CallNames { get; } = [];

        /// <summary>Gets the last query or body received.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Gets the last event identifier received.</summary>
        public int ReceivedEventId { get; private set; }

        /// <summary>Gets the last donation identifier received.</summary>
        public int ReceivedId { get; private set; }

        /// <summary>Records the query and returns the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<DonationPage?> GetDonationListAsync(EventContentQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            CallNames.Add(nameof(GetDonationListAsync));
            ReceivedArgument = query;
            ReceivedEventId = query.EventId;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Page);
        }

        /// <summary>Records the identifiers and returns the configured form.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The donation identifier.</param>
        /// <returns>The configured form.</returns>
        public Task<DonationFormResult?> GetDonationByIdAsync(int eventId, int id)
        {
            CallNames.Add(nameof(GetDonationByIdAsync));
            (ReceivedEventId, ReceivedId) = (eventId, id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Form);
        }

        /// <summary>Records the body and returns the configured outcome.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ContentSaveResult> AddDonationAsync(int eventId, DonationDTO input)
        {
            CallNames.Add(nameof(AddDonationAsync));
            ReceivedEventId = eventId;
            ReceivedArgument = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the identifiers and body and returns the configured outcome.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The donation identifier.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ContentSaveResult> UpdateDonationAsync(int eventId, int id, DonationDTO input)
        {
            CallNames.Add(nameof(UpdateDonationAsync));
            (ReceivedEventId, ReceivedId) = (eventId, id);
            ReceivedArgument = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the identifiers and returns the configured outcome.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The donation identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ContentSaveResult> DeleteDonationAsync(int eventId, int id)
        {
            CallNames.Add(nameof(DeleteDonationAsync));
            (ReceivedEventId, ReceivedId) = (eventId, id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Gets or sets the pledge page answered by GetPledgeListAsync (null: the event is not of the parish).</summary>
        public PledgePage? PledgePage { get; set; } = new();

        /// <summary>Records the query and returns the configured pledge page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured pledge page.</returns>
        public Task<PledgePage?> GetPledgeListAsync(EventContentQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            CallNames.Add(nameof(GetPledgeListAsync));
            ReceivedArgument = query;
            ReceivedEventId = query.EventId;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(PledgePage);
        }

        /// <summary>Records the identifiers and returns the configured outcome.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The pledge identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ContentSaveResult> DeletePledgeAsync(int eventId, int id)
        {
            CallNames.Add(nameof(DeletePledgeAsync));
            (ReceivedEventId, ReceivedId) = (eventId, id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }
    }

    /// <summary>
    /// Hand-written fake of IInKindItemRepository: answers with the values a test sets and records what it was asked.
    /// </summary>
    public sealed class FakeInKindItemRepository: IInKindItemRepository
    {
        /// <summary>Gets or sets the list answered by GetInKindItemListAsync (null: the event is not of the parish).</summary>
        public InKindItemListResult? List { get; set; } = new();

        /// <summary>Gets or sets the form answered by GetInKindItemByIdAsync (null: the event is not of the parish).</summary>
        public InKindItemFormResult? Form { get; set; } = new() { Item = new InKindItemResult { Id = 4 } };

        /// <summary>Gets or sets the page answered by GetInKindGiftListAsync (null: the item is not of the event).</summary>
        public InKindGiftPage? Page { get; set; } = new();

        /// <summary>Gets or sets the gift answered by GetInKindGiftByIdAsync.</summary>
        public InKindGiftResult? Gift { get; set; }

        /// <summary>Gets or sets the outcome answered by the write methods.</summary>
        public ContentSaveResult Outcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> CallNames { get; } = [];

        /// <summary>Gets the last query or body received.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Gets the last event identifier received.</summary>
        public int ReceivedEventId { get; private set; }

        /// <summary>Gets the last row identifier received.</summary>
        public int ReceivedId { get; private set; }

        /// <summary>Gets the last item identifier received.</summary>
        public int ReceivedItemId { get; private set; }

        /// <summary>Gets the last active flag received.</summary>
        public bool? ReceivedIsActive { get; private set; }

        /// <summary>Records the identifier and returns the configured list.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The configured list.</returns>
        public Task<InKindItemListResult?> GetInKindItemListAsync(int eventId)
        {
            CallNames.Add(nameof(GetInKindItemListAsync));
            ReceivedEventId = eventId;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(List);
        }

        /// <summary>Records the identifiers and returns the configured form.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The item identifier.</param>
        /// <returns>The configured form.</returns>
        public Task<InKindItemFormResult?> GetInKindItemByIdAsync(int eventId, int id)
        {
            CallNames.Add(nameof(GetInKindItemByIdAsync));
            (ReceivedEventId, ReceivedId) = (eventId, id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Form);
        }

        /// <summary>Records the query and returns the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<InKindGiftPage?> GetInKindGiftListAsync(InKindGiftQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            CallNames.Add(nameof(GetInKindGiftListAsync));
            ReceivedArgument = query;
            (ReceivedEventId, ReceivedItemId) = (query.EventId, query.ItemId);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Page);
        }

        /// <summary>Records the identifiers and returns the configured gift.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The gift identifier.</param>
        /// <returns>The configured gift.</returns>
        public Task<InKindGiftResult?> GetInKindGiftByIdAsync(int eventId, int id)
        {
            CallNames.Add(nameof(GetInKindGiftByIdAsync));
            (ReceivedEventId, ReceivedId) = (eventId, id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Gift);
        }

        /// <summary>Records the body and returns the configured outcome.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ContentSaveResult> AddInKindItemAsync(int eventId, InKindItemDTO input)
        {
            CallNames.Add(nameof(AddInKindItemAsync));
            ReceivedEventId = eventId;
            ReceivedArgument = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the identifiers and body and returns the configured outcome.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="itemId">The item identifier.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ContentSaveResult> AddInKindGiftAsync(int eventId, int itemId, InKindGiftDTO input)
        {
            CallNames.Add(nameof(AddInKindGiftAsync));
            (ReceivedEventId, ReceivedItemId) = (eventId, itemId);
            ReceivedArgument = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the identifiers and body and returns the configured outcome.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The item identifier.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ContentSaveResult> UpdateInKindItemAsync(int eventId, int id, InKindItemDTO input)
        {
            CallNames.Add(nameof(UpdateInKindItemAsync));
            (ReceivedEventId, ReceivedId) = (eventId, id);
            ReceivedArgument = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the identifiers and flag and returns the configured outcome.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The item identifier.</param>
        /// <param name="isActive">The flag.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ContentSaveResult> SetInKindItemActiveAsync(int eventId, int id, bool isActive)
        {
            CallNames.Add(nameof(SetInKindItemActiveAsync));
            (ReceivedEventId, ReceivedId) = (eventId, id);
            ReceivedIsActive = isActive;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the identifiers and body and returns the configured outcome.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The gift identifier.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ContentSaveResult> UpdateInKindGiftAsync(int eventId, int id, InKindGiftDTO input)
        {
            CallNames.Add(nameof(UpdateInKindGiftAsync));
            (ReceivedEventId, ReceivedId) = (eventId, id);
            ReceivedArgument = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the identifiers and returns the configured outcome.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The item identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ContentSaveResult> DeleteInKindItemAsync(int eventId, int id)
        {
            CallNames.Add(nameof(DeleteInKindItemAsync));
            (ReceivedEventId, ReceivedId) = (eventId, id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the identifiers and returns the configured outcome.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The gift identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ContentSaveResult> DeleteInKindGiftAsync(int eventId, int id)
        {
            CallNames.Add(nameof(DeleteInKindGiftAsync));
            (ReceivedEventId, ReceivedId) = (eventId, id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }
    }
}
