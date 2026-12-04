namespace CatholicConnect.Donor.API.Tests.Controllers
{
    /// <summary>
    /// Base of the hand-written fakes of the phase 2 services: every method answers with the same configured ResultArgs and records its name
    /// and argument.
    /// </summary>
    public abstract class RecordingFake
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the arguments of the last call.</summary>
        public object?[] LastArguments { get; private set; } = [];

        /// <summary>Records a call and returns the configured answer.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="arguments">The arguments received.</param>
        /// <returns>The configured answer.</returns>
        protected Task<ResultArgs> Record(string name, params object?[] arguments)
        {
            Calls.Add(name);
            LastArguments = arguments;
            return Task.FromResult(Answer);
        }
    }

    /// <summary>
    /// Hand-written fake of IEventService.
    /// </summary>
    public sealed class FakeEventService: RecordingFake, IEventService
    {
        /// <summary>Records GetListAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetListAsync(EventQueryDTO query)
        {
            return Record(nameof(GetListAsync), query);
        }

        /// <summary>Records GetByIdAsync.</summary>
        /// <param name="eventId">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetByIdAsync(int eventId)
        {
            return Record(nameof(GetByIdAsync), eventId);
        }

        /// <summary>Records GetImageAsync.</summary>
        /// <param name="eventId">The event.</param>
        /// <param name="imageId">The image.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetImageAsync(int eventId, int imageId)
        {
            return Record(nameof(GetImageAsync), eventId, imageId);
        }

        /// <summary>Records GetPickerAsync.</summary>
        /// <param name="includeDeleted">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetPickerAsync(bool includeDeleted)
        {
            return Record(nameof(GetPickerAsync), includeDeleted);
        }

        /// <summary>Records GetDateRangeAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetDateRangeAsync()
        {
            return Record(nameof(GetDateRangeAsync));
        }

        /// <summary>Records CreateAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> CreateAsync(EventCreateDTO input)
        {
            return Record(nameof(CreateAsync), input);
        }

        /// <summary>Records UploadImageAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UploadImageAsync(EventImageDTO input)
        {
            return Record(nameof(UploadImageAsync), input);
        }

        /// <summary>Records UpdateAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateAsync(EventUpdateDTO input)
        {
            return Record(nameof(UpdateAsync), input);
        }

        /// <summary>Records DeleteAsync.</summary>
        /// <param name="eventId">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteAsync(int eventId)
        {
            return Record(nameof(DeleteAsync), eventId);
        }

        /// <summary>Records DeleteImageAsync.</summary>
        /// <param name="eventId">The event.</param>
        /// <param name="imageId">The image.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteImageAsync(int eventId, int imageId)
        {
            return Record(nameof(DeleteImageAsync), eventId, imageId);
        }
    }

    /// <summary>
    /// Hand-written fake of ICategoryService.
    /// </summary>
    public sealed class FakeCategoryService: RecordingFake, ICategoryService
    {
        /// <summary>Records GetListAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetListAsync(CategoryQueryDTO query)
        {
            return Record(nameof(GetListAsync), query);
        }

        /// <summary>Records GetByIdAsync.</summary>
        /// <param name="categoryId">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetByIdAsync(int categoryId)
        {
            return Record(nameof(GetByIdAsync), categoryId);
        }

        /// <summary>Records GetPickerAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetPickerAsync()
        {
            return Record(nameof(GetPickerAsync));
        }

        /// <summary>Records CreateAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> CreateAsync(CategoryCreateDTO input)
        {
            return Record(nameof(CreateAsync), input);
        }

        /// <summary>Records UpdateAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateAsync(CategoryUpdateDTO input)
        {
            return Record(nameof(UpdateAsync), input);
        }

        /// <summary>Records ChangeStatusAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ChangeStatusAsync(CategoryStatusDTO input)
        {
            return Record(nameof(ChangeStatusAsync), input);
        }

        /// <summary>Records DeleteAsync.</summary>
        /// <param name="categoryId">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteAsync(int categoryId)
        {
            return Record(nameof(DeleteAsync), categoryId);
        }
    }

    /// <summary>
    /// Records the calls of InHandController and answers the configured ResultArgs.
    /// </summary>
    public sealed class FakeInHandService: RecordingFake, IInHandService
    {
        /// <summary>Records GetFormDataAsync and answers the configured ResultArgs.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetFormDataAsync()
        {
            return Record(nameof(GetFormDataAsync));
        }

        /// <summary>Records GetGroupMembersAsync and answers the configured ResultArgs.</summary>
        /// <param name="groupId">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetGroupMembersAsync(int groupId)
        {
            return Record(nameof(GetGroupMembersAsync), groupId);
        }

        /// <summary>Records GetEventItemsAsync and answers the configured ResultArgs.</summary>
        /// <param name="eventId">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetEventItemsAsync(int eventId)
        {
            return Record(nameof(GetEventItemsAsync), eventId);
        }

        /// <summary>Records CreateAsync and answers the configured ResultArgs.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> CreateAsync(InHandCreateDTO input)
        {
            return Record(nameof(CreateAsync), input);
        }
    }

    /// <summary>
    /// Records the calls of DonationController and answers the configured ResultArgs.
    /// </summary>
    public sealed class FakeDonationService: RecordingFake, IDonationService
    {
        /// <summary>Records GetOnlineAsync and answers the configured ResultArgs.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetOnlineAsync(DonationQueryDTO query)
        {
            return Record(nameof(GetOnlineAsync), query);
        }

        /// <summary>Records GetOnlineHistoryAsync and answers the configured ResultArgs.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetOnlineHistoryAsync(DonationHistoryQueryDTO query)
        {
            return Record(nameof(GetOnlineHistoryAsync), query);
        }

        /// <summary>Records GetInHandAsync and answers the configured ResultArgs.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetInHandAsync(DonationQueryDTO query)
        {
            return Record(nameof(GetInHandAsync), query);
        }

        /// <summary>Records GetChequesAsync and answers the configured ResultArgs.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetChequesAsync(DonationQueryDTO query)
        {
            return Record(nameof(GetChequesAsync), query);
        }

        /// <summary>Records GetDonorDonationsAsync and answers the configured ResultArgs.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetDonorDonationsAsync(DonorDonationQueryDTO query)
        {
            return Record(nameof(GetDonorDonationsAsync), query);
        }

        /// <summary>Records GetGroupDonationsAsync and answers the configured ResultArgs.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetGroupDonationsAsync(GroupDonationQueryDTO query)
        {
            return Record(nameof(GetGroupDonationsAsync), query);
        }

        /// <summary>Records SetChequeStatusAsync and answers the configured ResultArgs.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SetChequeStatusAsync(ChequeStatusDTO input)
        {
            return Record(nameof(SetChequeStatusAsync), input);
        }
    }
}
