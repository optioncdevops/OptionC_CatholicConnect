namespace CatholicConnect.Event.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of IDonationService: every method answers with the same configured ResultArgs and records its name and arguments.
    /// </summary>
    public sealed class FakeDonationService: FakeTicketingService, IDonationService
    {
        /// <summary>Records GetDonationListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetDonationListAsync(EventContentQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            LastArgument = query;
            return Record(nameof(GetDonationListAsync), query.EventId, 0);
        }

        /// <summary>Records GetDonationByIdAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The donation identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetDonationByIdAsync(int eventId, int id)
        {
            return Record(nameof(GetDonationByIdAsync), eventId, id);
        }

        /// <summary>Records AddDonationAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddDonationAsync(int eventId, DonationDTO input)
        {
            LastArgument = input;
            return Record(nameof(AddDonationAsync), eventId, 0);
        }

        /// <summary>Records UpdateDonationAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The donation identifier.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateDonationAsync(int eventId, int id, DonationDTO input)
        {
            LastArgument = input;
            return Record(nameof(UpdateDonationAsync), eventId, id);
        }

        /// <summary>Records DeleteDonationAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The donation identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteDonationAsync(int eventId, int id)
        {
            return Record(nameof(DeleteDonationAsync), eventId, id);
        }

        /// <summary>Records GetPledgeListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetPledgeListAsync(EventContentQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            LastArgument = query;
            return Record(nameof(GetPledgeListAsync), query.EventId, 0);
        }

        /// <summary>Records DeletePledgeAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The pledge identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeletePledgeAsync(int eventId, int id)
        {
            return Record(nameof(DeletePledgeAsync), eventId, id);
        }
    }

    /// <summary>
    /// Hand-written fake of IInKindItemService: every method answers with the same configured ResultArgs and records its name and arguments.
    /// </summary>
    public sealed class FakeInKindItemService: FakeTicketingService, IInKindItemService
    {
        /// <summary>Gets the last flag received by SetInKindItemActiveAsync.</summary>
        public bool? LastIsActive { get; private set; }

        /// <summary>Gets the last item identifier received by the gift methods.</summary>
        public int LastItemId { get; private set; }

        /// <summary>Records GetInKindItemListAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetInKindItemListAsync(int eventId)
        {
            return Record(nameof(GetInKindItemListAsync), eventId, 0);
        }

        /// <summary>Records GetInKindItemByIdAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The item identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetInKindItemByIdAsync(int eventId, int id)
        {
            return Record(nameof(GetInKindItemByIdAsync), eventId, id);
        }

        /// <summary>Records GetInKindGiftListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetInKindGiftListAsync(InKindGiftQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            LastArgument = query;
            LastItemId = query.ItemId;
            return Record(nameof(GetInKindGiftListAsync), query.EventId, 0);
        }

        /// <summary>Records GetInKindGiftByIdAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The gift identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetInKindGiftByIdAsync(int eventId, int id)
        {
            return Record(nameof(GetInKindGiftByIdAsync), eventId, id);
        }

        /// <summary>Records AddInKindItemAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddInKindItemAsync(int eventId, InKindItemDTO input)
        {
            LastArgument = input;
            return Record(nameof(AddInKindItemAsync), eventId, 0);
        }

        /// <summary>Records AddInKindGiftAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="itemId">The item identifier.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddInKindGiftAsync(int eventId, int itemId, InKindGiftDTO input)
        {
            LastArgument = input;
            LastItemId = itemId;
            return Record(nameof(AddInKindGiftAsync), eventId, 0);
        }

        /// <summary>Records UpdateInKindItemAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The item identifier.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateInKindItemAsync(int eventId, int id, InKindItemDTO input)
        {
            LastArgument = input;
            return Record(nameof(UpdateInKindItemAsync), eventId, id);
        }

        /// <summary>Records SetInKindItemActiveAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The item identifier.</param>
        /// <param name="isActive">The flag.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SetInKindItemActiveAsync(int eventId, int id, bool isActive)
        {
            LastIsActive = isActive;
            return Record(nameof(SetInKindItemActiveAsync), eventId, id);
        }

        /// <summary>Records UpdateInKindGiftAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The gift identifier.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateInKindGiftAsync(int eventId, int id, InKindGiftDTO input)
        {
            LastArgument = input;
            return Record(nameof(UpdateInKindGiftAsync), eventId, id);
        }

        /// <summary>Records DeleteInKindItemAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The item identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteInKindItemAsync(int eventId, int id)
        {
            return Record(nameof(DeleteInKindItemAsync), eventId, id);
        }

        /// <summary>Records DeleteInKindGiftAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The gift identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteInKindGiftAsync(int eventId, int id)
        {
            return Record(nameof(DeleteInKindGiftAsync), eventId, id);
        }
    }
}
