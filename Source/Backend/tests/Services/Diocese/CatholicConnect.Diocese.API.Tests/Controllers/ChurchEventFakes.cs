namespace CatholicConnect.Diocese.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of IChurchEventService (DPCommon): every method answers with the same configured ResultArgs and records its name, the portal and the arguments.
    /// </summary>
    public sealed class FakeChurchEventService: IChurchEventService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the portal received by the last call.</summary>
        public ChurchEventPortal? LastPortal { get; private set; }

        /// <summary>Gets the arguments received by the last call, after the portal.</summary>
        public object?[] LastArguments { get; private set; } = [];

        /// <summary>Records a call and returns the configured answer.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="portal">The portal.</param>
        /// <param name="arguments">The other arguments.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> Record(string name, ChurchEventPortal portal, params object?[] arguments)
        {
            Calls.Add(name);
            LastPortal = portal;
            LastArguments = arguments;
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetListAsync.</summary>
        /// <param name="portal">The portal.</param>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetListAsync(ChurchEventPortal portal, ChurchEventQueryDTO query)
        {
            return Record(nameof(GetListAsync), portal, query);
        }

        /// <summary>Records GetByIdAsync.</summary>
        /// <param name="portal">The portal.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetByIdAsync(ChurchEventPortal portal, int id)
        {
            return Record(nameof(GetByIdAsync), portal, id);
        }

        /// <summary>Records GetOptionsAsync.</summary>
        /// <param name="portal">The portal.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetOptionsAsync(ChurchEventPortal portal)
        {
            return Record(nameof(GetOptionsAsync), portal);
        }

        /// <summary>Records GetCalendarAsync.</summary>
        /// <param name="portal">The portal.</param>
        /// <param name="query">The range.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetCalendarAsync(ChurchEventPortal portal, ChurchEventCalendarQueryDTO query)
        {
            return Record(nameof(GetCalendarAsync), portal, query);
        }

        /// <summary>Records GetBannerAsync.</summary>
        /// <param name="portal">The portal.</param>
        /// <param name="eventId">The event.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetBannerAsync(ChurchEventPortal portal, int eventId)
        {
            return Record(nameof(GetBannerAsync), portal, eventId);
        }

        /// <summary>Records GetFileAsync.</summary>
        /// <param name="portal">The portal.</param>
        /// <param name="eventId">The event.</param>
        /// <param name="fileId">The file.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetFileAsync(ChurchEventPortal portal, int eventId, int fileId)
        {
            return Record(nameof(GetFileAsync), portal, eventId, fileId);
        }

        /// <summary>Records AddAsync.</summary>
        /// <param name="portal">The portal.</param>
        /// <param name="input">The form.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddAsync(ChurchEventPortal portal, ChurchEventDTO input)
        {
            return Record(nameof(AddAsync), portal, input);
        }

        /// <summary>Records UploadBannerAsync.</summary>
        /// <param name="portal">The portal.</param>
        /// <param name="input">The event and the image.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UploadBannerAsync(ChurchEventPortal portal, ChurchEventBannerUploadDTO input)
        {
            return Record(nameof(UploadBannerAsync), portal, input);
        }

        /// <summary>Records UploadFileAsync.</summary>
        /// <param name="portal">The portal.</param>
        /// <param name="input">The event, the kind and the file.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UploadFileAsync(ChurchEventPortal portal, ChurchEventFileUploadDTO input)
        {
            return Record(nameof(UploadFileAsync), portal, input);
        }

        /// <summary>Records UpdateAsync.</summary>
        /// <param name="portal">The portal.</param>
        /// <param name="input">The form.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateAsync(ChurchEventPortal portal, ChurchEventUpdateDTO input)
        {
            return Record(nameof(UpdateAsync), portal, input);
        }

        /// <summary>Records DeleteAsync.</summary>
        /// <param name="portal">The portal.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteAsync(ChurchEventPortal portal, int id)
        {
            return Record(nameof(DeleteAsync), portal, id);
        }

        /// <summary>Records RemoveBannerAsync.</summary>
        /// <param name="portal">The portal.</param>
        /// <param name="eventId">The event.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> RemoveBannerAsync(ChurchEventPortal portal, int eventId)
        {
            return Record(nameof(RemoveBannerAsync), portal, eventId);
        }

        /// <summary>Records DeleteFileAsync.</summary>
        /// <param name="portal">The portal.</param>
        /// <param name="eventId">The event.</param>
        /// <param name="fileId">The file.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteFileAsync(ChurchEventPortal portal, int eventId, int fileId)
        {
            return Record(nameof(DeleteFileAsync), portal, eventId, fileId);
        }
    }
}
