namespace CatholicConnect.Donor.Application.Tests.Services
{
    /// <summary>
    /// In-memory IWishlistRepository: answers the configured page, count and outcome, records the inputs and can throw.
    /// </summary>
    public sealed class FakeWishlistRepository: IWishlistRepository
    {
        /// <summary>Gets or sets the page of the list.</summary>
        public WishlistPagedResult Page { get; set; } = new();

        /// <summary>Gets or sets the count.</summary>
        public int Count { get; set; } = 4;

        /// <summary>Gets or sets the outcome code of an add or a remove.</summary>
        public int Outcome { get; set; } = (int)WishlistOutcome.Done;

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last input received.</summary>
        public object? LastInput { get; private set; }

        /// <summary>Returns the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The page.</returns>
        public Task<WishlistPagedResult> GetListAsync(WishlistQueryDTO query)
        {
            Seen(nameof(GetListAsync), query);
            return Task.FromResult(Page);
        }

        /// <summary>Returns the configured count.</summary>
        /// <returns>The count.</returns>
        public Task<WishlistCountResult> GetCountAsync()
        {
            Seen(nameof(GetCountAsync), null);
            return Task.FromResult(new WishlistCountResult { WishlistCount = Count });
        }

        /// <summary>Returns the configured outcome for row 88 of the event.</summary>
        /// <param name="input">The event.</param>
        /// <returns>The outcome.</returns>
        public Task<WishlistSaveResult> AddAsync(WishlistAddDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            Seen(nameof(AddAsync), input);
            return Task.FromResult(new WishlistSaveResult { Outcome = Outcome, WishlistId = 88, EventId = input.EventId });
        }

        /// <summary>Returns the configured outcome for the row of event 27.</summary>
        /// <param name="key">The row.</param>
        /// <returns>The outcome.</returns>
        public Task<WishlistSaveResult> RemoveAsync(WishlistKeyDTO key)
        {
            ArgumentNullException.ThrowIfNull(key);
            Seen(nameof(RemoveAsync), key);
            return Task.FromResult(new WishlistSaveResult { Outcome = Outcome, WishlistId = key.WishlistId, EventId = 27 });
        }

        /// <summary>Records a call and throws when configured.</summary>
        /// <param name="name">The method.</param>
        /// <param name="input">The input.</param>
        private void Seen(string name, object? input)
        {
            Calls.Add(name);
            LastInput = input;
            if (Throws)
            {
                throw new InvalidOperationException(name);
            }
        }
    }
}
