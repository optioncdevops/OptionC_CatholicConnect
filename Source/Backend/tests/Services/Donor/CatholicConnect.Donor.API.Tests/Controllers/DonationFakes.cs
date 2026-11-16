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

        /// <summary>Records DeleteAsync.</summary>
        /// <param name="categoryId">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteAsync(int categoryId)
        {
            return Record(nameof(DeleteAsync), categoryId);
        }
    }
}
