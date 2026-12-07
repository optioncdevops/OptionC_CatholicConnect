namespace CatholicConnect.Event.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of IEventService: every method answers with the same configured ResultArgs and records its name and arguments.
    /// </summary>
    public sealed class FakeEventService: IEventService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last body or query received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Gets the last event identifier received.</summary>
        public int LastId { get; private set; }

        /// <summary>Records GetEventListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetEventListAsync(EventQueryDTO query)
        {
            Calls.Add(nameof(GetEventListAsync));
            LastArgument = query;
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetEventByIdAsync.</summary>
        /// <param name="id">The event identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetEventByIdAsync(int id)
        {
            Calls.Add(nameof(GetEventByIdAsync));
            LastId = id;
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetCoordinatorListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetCoordinatorListAsync(CoordinatorQueryDTO query)
        {
            Calls.Add(nameof(GetCoordinatorListAsync));
            LastArgument = query;
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetEventOptionsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetEventOptionsAsync()
        {
            Calls.Add(nameof(GetEventOptionsAsync));
            return Task.FromResult(Answer);
        }

        /// <summary>Records AddEventAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddEventAsync(EventDTO input)
        {
            Calls.Add(nameof(AddEventAsync));
            LastArgument = input;
            return Task.FromResult(Answer);
        }

        /// <summary>Records UpdateEventAsync.</summary>
        /// <param name="id">The event identifier.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateEventAsync(int id, EventDTO input)
        {
            Calls.Add(nameof(UpdateEventAsync));
            LastId = id;
            LastArgument = input;
            return Task.FromResult(Answer);
        }

        /// <summary>Records UpdateEventStatusAsync.</summary>
        /// <param name="id">The event identifier.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateEventStatusAsync(int id, EventStatusDTO input)
        {
            Calls.Add(nameof(UpdateEventStatusAsync));
            LastId = id;
            LastArgument = input;
            return Task.FromResult(Answer);
        }

        /// <summary>Records UpdateGreetingsAsync.</summary>
        /// <param name="id">The event identifier.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateGreetingsAsync(int id, EventGreetingsDTO input)
        {
            Calls.Add(nameof(UpdateGreetingsAsync));
            LastId = id;
            LastArgument = input;
            return Task.FromResult(Answer);
        }

        /// <summary>Records DeleteEventAsync.</summary>
        /// <param name="id">The event identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteEventAsync(int id)
        {
            Calls.Add(nameof(DeleteEventAsync));
            LastId = id;
            return Task.FromResult(Answer);
        }

        /// <summary>Records ArchiveEventAsync.</summary>
        /// <param name="id">The event identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ArchiveEventAsync(int id)
        {
            Calls.Add(nameof(ArchiveEventAsync));
            LastId = id;
            return Task.FromResult(Answer);
        }

        /// <summary>Records RestoreEventAsync.</summary>
        /// <param name="id">The event identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> RestoreEventAsync(int id)
        {
            Calls.Add(nameof(RestoreEventAsync));
            LastId = id;
            return Task.FromResult(Answer);
        }

        /// <summary>Records CopyEventAsync.</summary>
        /// <param name="id">The identifier of the event to copy.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> CopyEventAsync(int id)
        {
            Calls.Add(nameof(CopyEventAsync));
            LastId = id;
            return Task.FromResult(Answer);
        }
    }

    /// <summary>
    /// Hand-written fake of IEventFileService: every method answers with the same configured ResultArgs and records its name and arguments.
    /// </summary>
    public sealed class FakeEventFileService: IEventFileService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last body received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Gets the last event identifier received.</summary>
        public int LastEventId { get; private set; }

        /// <summary>Gets the last image identifier received.</summary>
        public int LastImageId { get; private set; }

        /// <summary>Records GetEventImageAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="imageId">The image identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetEventImageAsync(int eventId, int imageId)
        {
            Calls.Add(nameof(GetEventImageAsync));
            LastEventId = eventId;
            LastImageId = imageId;
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetOrganizerLogoAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetOrganizerLogoAsync(int eventId)
        {
            Calls.Add(nameof(GetOrganizerLogoAsync));
            LastEventId = eventId;
            return Task.FromResult(Answer);
        }

        /// <summary>Records UploadEventImagesAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The files.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UploadEventImagesAsync(int eventId, EventImagesDTO input)
        {
            Calls.Add(nameof(UploadEventImagesAsync));
            LastEventId = eventId;
            LastArgument = input;
            return Task.FromResult(Answer);
        }

        /// <summary>Records UploadOrganizerLogoAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The file.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UploadOrganizerLogoAsync(int eventId, EventLogoDTO input)
        {
            Calls.Add(nameof(UploadOrganizerLogoAsync));
            LastEventId = eventId;
            LastArgument = input;
            return Task.FromResult(Answer);
        }

        /// <summary>Records DeleteEventImageAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="imageId">The image identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteEventImageAsync(int eventId, int imageId)
        {
            Calls.Add(nameof(DeleteEventImageAsync));
            LastEventId = eventId;
            LastImageId = imageId;
            return Task.FromResult(Answer);
        }
    }

    /// <summary>
    /// Hand-written fake of IEventSettingService: every method answers with the same configured ResultArgs and records its name and arguments.
    /// </summary>
    public sealed class FakeEventSettingService: IEventSettingService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last body received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Gets the last event identifier received.</summary>
        public int LastEventId { get; private set; }

        /// <summary>Records GetEventSettingAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetEventSettingAsync(int eventId)
        {
            Calls.Add(nameof(GetEventSettingAsync));
            LastEventId = eventId;
            return Task.FromResult(Answer);
        }

        /// <summary>Records UpdateEventSettingAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateEventSettingAsync(int eventId, EventSettingDTO input)
        {
            Calls.Add(nameof(UpdateEventSettingAsync));
            LastEventId = eventId;
            LastArgument = input;
            return Task.FromResult(Answer);
        }
    }

    /// <summary>
    /// Hand-written fake of IOrganizationProfileService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeOrganizationProfileService: IOrganizationProfileService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last body or query received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Records GetOrganizationProfileAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetOrganizationProfileAsync()
        {
            Calls.Add(nameof(GetOrganizationProfileAsync));
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetOrganizationProfileOptionsAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetOrganizationProfileOptionsAsync(OrganizationProfileOptionsQueryDTO query)
        {
            Calls.Add(nameof(GetOrganizationProfileOptionsAsync));
            LastArgument = query;
            return Task.FromResult(Answer);
        }

        /// <summary>Records SaveOrganizationProfileAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveOrganizationProfileAsync(OrganizationProfileDTO input)
        {
            Calls.Add(nameof(SaveOrganizationProfileAsync));
            LastArgument = input;
            return Task.FromResult(Answer);
        }
    }

    /// <summary>
    /// Hand-written fake of IRoleRightService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeRoleRightService: IRoleRightService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Records GetRoleRightRolesAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetRoleRightRolesAsync()
        {
            Calls.Add(nameof(GetRoleRightRolesAsync));
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetRoleRightsAsync.</summary>
        /// <param name="query">The role.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetRoleRightsAsync(RoleRightQueryDTO query)
        {
            Calls.Add(nameof(GetRoleRightsAsync));
            LastArgument = query;
            return Task.FromResult(Answer);
        }

        /// <summary>Records UpdateRoleRightsAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateRoleRightsAsync(RoleRightDTO input)
        {
            Calls.Add(nameof(UpdateRoleRightsAsync));
            LastArgument = input;
            return Task.FromResult(Answer);
        }
    }
}
