namespace CatholicConnect.Event.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of IEventRepository: answers with the values a test sets and records what it was asked.
    /// </summary>
    public sealed class FakeEventRepository: IEventRepository
    {
        /// <summary>Gets or sets the page answered by GetEventListAsync.</summary>
        public PagedResult<EventListSummaryResult> Page { get; set; } = new();

        /// <summary>Gets or sets the event answered by GetEventByIdAsync.</summary>
        public EventDetailResult? Row { get; set; }

        /// <summary>Gets or sets the page answered by GetCoordinatorListAsync.</summary>
        public PagedResult<CoordinatorResult> Coordinators { get; set; } = new();

        /// <summary>Gets or sets the lists answered by GetEventOptionsAsync.</summary>
        public EventOptionsResult Options { get; set; } = new();

        /// <summary>Gets or sets the outcome answered by the add, update, status, greetings and delete methods.</summary>
        public EventSaveResult Outcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls of any method.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the last query or body received.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Gets the last event identifier received.</summary>
        public int ReceivedId { get; private set; }

        /// <summary>Records the query and returns the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<EventListSummaryResult>> GetEventListAsync(EventQueryDTO query)
        {
            Calls++;
            ReceivedArgument = query;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Page);
        }

        /// <summary>Records the identifier and returns the configured event.</summary>
        /// <param name="id">The event identifier.</param>
        /// <returns>The configured event.</returns>
        public Task<EventDetailResult?> GetEventByIdAsync(int id)
        {
            Calls++;
            ReceivedId = id;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Row);
        }

        /// <summary>Records the query and returns the configured coordinators.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<CoordinatorResult>> GetCoordinatorListAsync(CoordinatorQueryDTO query)
        {
            Calls++;
            ReceivedArgument = query;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Coordinators);
        }

        /// <summary>Records the call and returns the configured lists.</summary>
        /// <returns>The configured lists.</returns>
        public Task<EventOptionsResult> GetEventOptionsAsync()
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Options);
        }

        /// <summary>Records the body and returns the configured outcome.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured outcome.</returns>
        public Task<EventSaveResult> AddEventAsync(EventDTO input)
        {
            Calls++;
            ReceivedArgument = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the identifier and body and returns the configured outcome.</summary>
        /// <param name="id">The event identifier.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured outcome.</returns>
        public Task<EventSaveResult> UpdateEventAsync(int id, EventDTO input)
        {
            Calls++;
            ReceivedId = id;
            ReceivedArgument = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the identifier and body and returns the configured outcome.</summary>
        /// <param name="id">The event identifier.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured outcome.</returns>
        public Task<EventSaveResult> UpdateEventStatusAsync(int id, EventStatusDTO input)
        {
            Calls++;
            ReceivedId = id;
            ReceivedArgument = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the identifier and body and returns the configured outcome.</summary>
        /// <param name="id">The event identifier.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured outcome.</returns>
        public Task<EventSaveResult> UpdateGreetingsAsync(int id, EventGreetingsDTO input)
        {
            Calls++;
            ReceivedId = id;
            ReceivedArgument = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the identifier and returns the configured outcome.</summary>
        /// <param name="id">The event identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<EventSaveResult> DeleteEventAsync(int id)
        {
            Calls++;
            ReceivedId = id;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the identifier and returns the configured outcome.</summary>
        /// <param name="id">The event identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<EventSaveResult> ArchiveEventAsync(int id)
        {
            Calls++;
            ReceivedId = id;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the identifier and returns the configured outcome.</summary>
        /// <param name="id">The event identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<EventSaveResult> RestoreEventAsync(int id)
        {
            Calls++;
            ReceivedId = id;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the identifier and returns the configured outcome.</summary>
        /// <param name="id">The identifier of the event to copy.</param>
        /// <returns>The configured outcome.</returns>
        public Task<EventSaveResult> CopyEventAsync(int id)
        {
            Calls++;
            ReceivedId = id;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }
    }

    /// <summary>
    /// Hand-written fake of IEventFileRepository: answers with the outcomes a test sets (in order, the last one repeats) and records what it was asked.
    /// </summary>
    public sealed class FakeEventFileRepository: IEventFileRepository
    {
        private int _next;

        /// <summary>Gets the outcomes answered by AddImageAsync, in order; the last one repeats.</summary>
        public List<EventFileResult> AddOutcomes { get; } = [new() { Result = 1 }];

        /// <summary>Gets or sets the outcome answered by the get, set-logo and delete methods.</summary>
        public EventFileResult Outcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> CallNames { get; } = [];

        /// <summary>Gets the file names passed to AddImageAsync and SetLogoAsync.</summary>
        public List<string?> FileNames { get; } = [];

        /// <summary>Gets the last event identifier received.</summary>
        public int ReceivedEventId { get; private set; }

        /// <summary>Gets the last image identifier received.</summary>
        public int ReceivedImageId { get; private set; }

        /// <summary>Records the identifiers and returns the configured outcome.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="imageId">The image identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<EventFileResult> GetImageFileNameAsync(int eventId, int imageId)
        {
            CallNames.Add(nameof(GetImageFileNameAsync));
            ReceivedEventId = eventId;
            ReceivedImageId = imageId;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the identifier and returns the configured outcome.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<EventFileResult> GetLogoFileNameAsync(int eventId)
        {
            CallNames.Add(nameof(GetLogoFileNameAsync));
            ReceivedEventId = eventId;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the file name and returns the next configured add outcome.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="fileName">The server-chosen file name.</param>
        /// <returns>The next configured outcome.</returns>
        public Task<EventFileResult> AddImageAsync(int eventId, string fileName)
        {
            CallNames.Add(nameof(AddImageAsync));
            ReceivedEventId = eventId;
            FileNames.Add(fileName);
            var outcome = AddOutcomes[Math.Min(_next++, AddOutcomes.Count - 1)];
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(outcome);
        }

        /// <summary>Records the file name and returns the configured outcome.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="fileName">The server-chosen file name, or null.</param>
        /// <returns>The configured outcome.</returns>
        public Task<EventFileResult> SetLogoAsync(int eventId, string? fileName)
        {
            CallNames.Add(nameof(SetLogoAsync));
            ReceivedEventId = eventId;
            FileNames.Add(fileName);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the identifiers and returns the configured outcome.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="imageId">The image identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<EventFileResult> DeleteImageAsync(int eventId, int imageId)
        {
            CallNames.Add(nameof(DeleteImageAsync));
            ReceivedEventId = eventId;
            ReceivedImageId = imageId;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }
    }

    /// <summary>
    /// Hand-written in-memory fake of IFileHandlerService: it keeps the files saved by name and records the deletes.
    /// </summary>
    public sealed class FakeFileHandler: IFileHandlerService
    {
        /// <summary>Gets the files held, keyed by "folder/name".</summary>
        public Dictionary<string, byte[]> Files { get; } = [];

        /// <summary>Gets the paths passed to DeleteFile.</summary>
        public List<string> Deleted { get; } = [];

        /// <summary>Gets or sets a value indicating whether saving a file throws.</summary>
        public bool SaveThrows { get; set; }

        /// <summary>Gets or sets a value indicating whether saving a file throws the "storage folder not configured" error (an InvalidOperationException).</summary>
        public bool SaveThrowsNotConfigured { get; set; }

        /// <summary>Gets or sets a value indicating whether deleting a file throws.</summary>
        public bool DeleteThrows { get; set; }

        /// <summary>Not used by the event services.</summary>
        /// <param name="file">The file.</param>
        /// <param name="directoryPath">The folder.</param>
        /// <param name="fileName">The name prefix.</param>
        /// <param name="cancellationToken">The token.</param>
        /// <returns>Never returns.</returns>
        public Task<string> SaveUniqueFileAsync(IFormFile file, string directoryPath, string? fileName = null, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        /// <summary>Not used by the event services.</summary>
        /// <param name="stream">The content.</param>
        /// <param name="directoryPath">The folder.</param>
        /// <param name="fileName">The name prefix.</param>
        /// <param name="fileExtension">The extension.</param>
        /// <param name="cancellationToken">The token.</param>
        /// <returns>Never returns.</returns>
        public Task<string> SaveUniqueFileAsync(Stream stream, string directoryPath, string? fileName, string fileExtension, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        /// <summary>Not used by the event services.</summary>
        /// <param name="file">The file.</param>
        /// <param name="directoryPath">The folder.</param>
        /// <param name="cancellationToken">The token.</param>
        /// <returns>Never returns.</returns>
        public Task<string> SaveFileWithOriginalNameAsync(IFormFile file, string directoryPath, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        /// <summary>Keeps the file under the given name, or throws when configured to.</summary>
        /// <param name="file">The file.</param>
        /// <param name="directoryPath">The folder.</param>
        /// <param name="fileName">The wanted name.</param>
        /// <param name="cancellationToken">The token.</param>
        /// <returns>The name.</returns>
        public async Task<string> SaveFileAsAsync(IFormFile file, string directoryPath, string fileName, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(file);
            if (SaveThrowsNotConfigured)
            {
                throw new InvalidOperationException("test");
            }

            if (SaveThrows)
            {
                throw new IOException("test");
            }

            using var stream = new MemoryStream();
            await file.CopyToAsync(stream, cancellationToken);
            Files[$"{directoryPath}/{fileName}"] = stream.ToArray();
            return fileName;
        }

        /// <summary>Not used by the event services.</summary>
        /// <param name="file">The file.</param>
        /// <param name="filePath">The path.</param>
        /// <param name="cancellationToken">The token.</param>
        /// <returns>Never returns.</returns>
        public Task<string> ReplaceFileAsync(IFormFile file, string filePath, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        /// <summary>Reads a file kept in memory.</summary>
        /// <param name="directoryPath">The folder.</param>
        /// <param name="fileName">The name.</param>
        /// <param name="cancellationToken">The token.</param>
        /// <returns>The content, or null.</returns>
        public Task<byte[]?> GetFileAsync(string directoryPath, string fileName, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(Files.TryGetValue($"{directoryPath}/{fileName}", out byte[]? content) ? content : null);
        }

        /// <summary>Records the delete, or throws when configured to.</summary>
        /// <param name="filePath">The path.</param>
        /// <returns>True when the file was held.</returns>
        public bool DeleteFile(string filePath)
        {
            ArgumentNullException.ThrowIfNull(filePath);
            if (DeleteThrows)
            {
                throw new IOException("test");
            }

            Deleted.Add(filePath.Replace('\\', '/'));
            return Files.Remove(filePath.Replace('\\', '/'));
        }

        /// <summary>Not used by the event services.</summary>
        /// <param name="sourcePath">The source.</param>
        /// <param name="destinationDirectory">The folder.</param>
        /// <returns>Never returns.</returns>
        public string? MoveFile(string sourcePath, string destinationDirectory)
        {
            throw new NotSupportedException();
        }
    }

    /// <summary>
    /// Hand-written fake of IEventSettingRepository: answers with the values a test sets and records what it was asked.
    /// </summary>
    public sealed class FakeEventSettingRepository: IEventSettingRepository
    {
        /// <summary>Gets or sets the row answered by GetEventSettingAsync.</summary>
        public EventSettingResult? Row { get; set; }

        /// <summary>Gets or sets the outcome answered by UpdateEventSettingAsync.</summary>
        public EventSaveResult Outcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls of any method.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the last body received.</summary>
        public EventSettingDTO? ReceivedInput { get; private set; }

        /// <summary>Gets the last event identifier received.</summary>
        public int ReceivedEventId { get; private set; }

        /// <summary>Records the identifier and returns the configured row.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The configured row.</returns>
        public Task<EventSettingResult?> GetEventSettingAsync(int eventId)
        {
            Calls++;
            ReceivedEventId = eventId;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Row);
        }

        /// <summary>Records the identifier and body and returns the configured outcome.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured outcome.</returns>
        public Task<EventSaveResult> UpdateEventSettingAsync(int eventId, EventSettingDTO input)
        {
            Calls++;
            ReceivedEventId = eventId;
            ReceivedInput = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }
    }

    /// <summary>
    /// Hand-written fake of IOrganizationProfileRepository: answers with the values a test sets and records what it was asked.
    /// </summary>
    public sealed class FakeOrganizationProfileRepository: IOrganizationProfileRepository
    {
        /// <summary>Gets or sets the row answered by GetOrganizationProfileAsync.</summary>
        public OrganizationProfileResult? Row { get; set; }

        /// <summary>Gets or sets the lists answered by GetOrganizationProfileOptionsAsync.</summary>
        public OrganizationProfileOptionsResult Options { get; set; } = new();

        /// <summary>Gets or sets the outcome answered by SaveOrganizationProfileAsync.</summary>
        public OrganizationProfileSaveResult Outcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls of any method.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the last query or body received.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Records the call and returns the configured row.</summary>
        /// <returns>The configured row.</returns>
        public Task<OrganizationProfileResult?> GetOrganizationProfileAsync()
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Row);
        }

        /// <summary>Records the query and returns the configured lists.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured lists.</returns>
        public Task<OrganizationProfileOptionsResult> GetOrganizationProfileOptionsAsync(OrganizationProfileOptionsQueryDTO query)
        {
            Calls++;
            ReceivedArgument = query;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Options);
        }

        /// <summary>Records the body and returns the configured outcome.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured outcome.</returns>
        public Task<OrganizationProfileSaveResult> SaveOrganizationProfileAsync(OrganizationProfileDTO input)
        {
            Calls++;
            ReceivedArgument = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }
    }

    /// <summary>
    /// Hand-written fake of IRoleRightRepository: answers with the values a test sets and records what it was asked.
    /// </summary>
    public sealed class FakeRoleRightRepository: IRoleRightRepository
    {
        /// <summary>Gets or sets the roles answered by GetRoleRightRolesAsync.</summary>
        public List<RoleRightRoleResult> Roles { get; set; } = [];

        /// <summary>Gets or sets the pages answered by GetRoleRightsAsync.</summary>
        public List<RoleRightResult> Pages { get; set; } = [];

        /// <summary>Gets or sets the outcome answered by UpdateRoleRightsAsync.</summary>
        public EventSaveResult Outcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls of any method.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the last body received.</summary>
        public RoleRightDTO? ReceivedInput { get; private set; }

        /// <summary>Records the call and returns the configured roles.</summary>
        /// <returns>The configured roles.</returns>
        public Task<List<RoleRightRoleResult>> GetRoleRightRolesAsync()
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Roles);
        }

        /// <summary>Records the call and returns the configured pages.</summary>
        /// <param name="query">The role.</param>
        /// <returns>The configured pages.</returns>
        public Task<List<RoleRightResult>> GetRoleRightsAsync(RoleRightQueryDTO query)
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Pages);
        }

        /// <summary>Records the body and returns the configured outcome.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured outcome.</returns>
        public Task<EventSaveResult> UpdateRoleRightsAsync(RoleRightDTO input)
        {
            Calls++;
            ReceivedInput = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }
    }
}
