namespace CatholicConnect.Event.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of IAttendeeRepository: answers with the values a test sets (the procedure outcome codes included) and records what it was asked.
    /// </summary>
    public sealed class FakeAttendeeRepository: IAttendeeRepository
    {
        /// <summary>Gets or sets the page answered by GetAttendeeListAsync; null for an event of another parish.</summary>
        public AttendeePage? Page { get; set; } = new() { EventName = "Parish Feast", Items = [new AttendeeRowResult { Id = 41, FirstName = "Mary" }], TotalCount = 1, PageNumber = 1, PageSize = 10 };

        /// <summary>Gets or sets the detail answered by GetAttendeeByIdAsync.</summary>
        public AttendeeDetailResult? Detail { get; set; } = new() { EventName = "Parish Feast", Attendee = new AttendeeDetailRowResult { Id = 41 } };

        /// <summary>Gets or sets the template data answered by GetImportTemplateAsync.</summary>
        public AttendeeImportTemplateResult? Template { get; set; } = new() { EventName = "Parish Feast", Tickets = [new ImportTicketResult { Id = 7, Name = "General" }] };

        /// <summary>Gets or sets the outcome code of the add, update and delete calls (a new id for the add).</summary>
        public int SaveResult { get; set; } = 1;

        /// <summary>Gets or sets the outcome of the import.</summary>
        public AttendeeImportOutcomeResult Import { get; set; } = new() { Result = 2, DuplicateEmails = 1 };

        /// <summary>Gets or sets the outcome of the check-in calls.</summary>
        public CheckInOutcomeResult CheckIn { get; set; } = new() { Result = 1, Id = 41, FirstName = "Mary", CheckedInAt = DateTime.UnixEpoch };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> CallNames { get; } = [];

        /// <summary>Gets the last body, query, code or JSON received.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Gets the last event identifier received.</summary>
        public int ReceivedEventId { get; private set; }

        /// <summary>Gets the last attendee identifier received.</summary>
        public int ReceivedId { get; private set; }

        /// <summary>Records the call and throws when asked to.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The attendee identifier.</param>
        /// <param name="argument">The body, query, code or JSON.</param>
        public void Record(string name, int eventId, int id, object? argument)
        {
            CallNames.Add(name);
            (ReceivedEventId, ReceivedId, ReceivedArgument) = (eventId, id, argument);
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }
        }

        /// <summary>Returns the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<AttendeePage?> GetAttendeeListAsync(AttendeeQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            Record(nameof(GetAttendeeListAsync), query.EventId, 0, query);
            return Task.FromResult(Page);
        }

        /// <summary>Returns the configured detail.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The attendee identifier.</param>
        /// <returns>The configured detail.</returns>
        public Task<AttendeeDetailResult?> GetAttendeeByIdAsync(int eventId, int id)
        {
            Record(nameof(GetAttendeeByIdAsync), eventId, id, null);
            return Task.FromResult(Detail);
        }

        /// <summary>Returns the configured template data.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The configured template data.</returns>
        public Task<AttendeeImportTemplateResult?> GetImportTemplateAsync(int eventId)
        {
            Record(nameof(GetImportTemplateAsync), eventId, 0, null);
            return Task.FromResult(Template);
        }

        /// <summary>Returns the configured outcome code.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The attendee.</param>
        /// <returns>The configured outcome.</returns>
        public Task<TicketingSaveResult> AddAttendeeAsync(int eventId, AttendeeDTO input)
        {
            Record(nameof(AddAttendeeAsync), eventId, 0, input);
            return Task.FromResult(new TicketingSaveResult { Result = SaveResult });
        }

        /// <summary>Returns the configured import outcome.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="rowsJson">The rows as JSON.</param>
        /// <returns>The configured outcome.</returns>
        public Task<AttendeeImportOutcomeResult> ImportAttendeesAsync(int eventId, string rowsJson)
        {
            Record(nameof(ImportAttendeesAsync), eventId, 0, rowsJson);
            return Task.FromResult(Import);
        }

        /// <summary>Returns the configured check-in outcome.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="code">The attendee code.</param>
        /// <returns>The configured outcome.</returns>
        public Task<CheckInOutcomeResult> CheckInByCodeAsync(int eventId, string code)
        {
            Record(nameof(CheckInByCodeAsync), eventId, 0, code);
            return Task.FromResult(CheckIn);
        }

        /// <summary>Returns the configured outcome code.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The attendee identifier.</param>
        /// <param name="input">The attendee.</param>
        /// <returns>The configured outcome.</returns>
        public Task<TicketingSaveResult> UpdateAttendeeAsync(int eventId, int id, AttendeeBaseDTO input)
        {
            Record(nameof(UpdateAttendeeAsync), eventId, id, input);
            return Task.FromResult(new TicketingSaveResult { Result = SaveResult });
        }

        /// <summary>Returns the configured check-in outcome.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The attendee identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<CheckInOutcomeResult> CheckInByIdAsync(int eventId, int id)
        {
            Record(nameof(CheckInByIdAsync), eventId, id, null);
            return Task.FromResult(CheckIn);
        }

        /// <summary>Returns the configured check-in outcome.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The attendee identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<CheckInOutcomeResult> UndoCheckInAsync(int eventId, int id)
        {
            Record(nameof(UndoCheckInAsync), eventId, id, null);
            return Task.FromResult(CheckIn);
        }

        /// <summary>Returns the configured outcome code.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The attendee identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<TicketingSaveResult> DeleteAttendeeAsync(int eventId, int id)
        {
            Record(nameof(DeleteAttendeeAsync), eventId, id, null);
            return Task.FromResult(new TicketingSaveResult { Result = SaveResult });
        }
    }

    /// <summary>
    /// Hand-written fake of IAttendeeImportService: fixed template bytes and a configured parse plan, recording what it was asked.
    /// </summary>
    public sealed class FakeAttendeeImportService: IAttendeeImportService
    {
        /// <summary>Gets or sets the plan answered by ParseImport.</summary>
        public AttendeeImportPlan Plan { get; set; } = new() { RowCount = 2, RowsJson = "[{\"Row\":2},{\"Row\":3}]" };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> CallNames { get; } = [];

        /// <summary>Gets the bytes of the last stream parsed.</summary>
        public byte[] ParsedBytes { get; private set; } = [];

        /// <summary>Returns fixed bytes.</summary>
        /// <param name="template">The event's tickets and questions.</param>
        /// <returns>Two bytes.</returns>
        public byte[] BuildTemplate(AttendeeImportTemplateResult template)
        {
            CallNames.Add(nameof(BuildTemplate));
            return [0x50, 0x4B];
        }

        /// <summary>Records the stream and returns the configured plan.</summary>
        /// <param name="stream">The workbook.</param>
        /// <param name="template">The event's tickets and questions.</param>
        /// <returns>The configured plan.</returns>
        public AttendeeImportPlan ParseImport(Stream stream, AttendeeImportTemplateResult template)
        {
            ArgumentNullException.ThrowIfNull(stream);
            CallNames.Add(nameof(ParseImport));
            using var copy = new MemoryStream();
            stream.CopyTo(copy);
            ParsedBytes = copy.ToArray();
            return Plan;
        }
    }

    /// <summary>
    /// Hand-written fake of IBadgeRepository: answers with the values a test sets (the procedure outcome codes included) and records what it was asked.
    /// </summary>
    public sealed class FakeBadgeRepository: IBadgeRepository
    {
        /// <summary>Gets or sets the page answered by GetBadgePeopleAsync.</summary>
        public BadgePeoplePage? People { get; set; } = new() { EventName = "Parish Feast", Items = [new BadgePersonResult { Key = "A41", Name = "Mary Jones", Role = "Participant" }], TotalCount = 1 };

        /// <summary>Gets or sets the templates answered by GetBadgeTemplatesAsync.</summary>
        public BadgeTemplatePage? Templates { get; set; } = new() { EventName = "Parish Feast", Items = [new BadgeTemplateResult { Id = 1, Title = "Classic", IsSystem = true }] };

        /// <summary>Gets or sets the template answered by GetBadgeTemplateByIdAsync.</summary>
        public BadgeTemplateResult? Template { get; set; } = new() { Id = 9, Title = "Gold" };

        /// <summary>Gets or sets the answer of GetBadgeFileAsync.</summary>
        public ContentSaveResult File { get; set; } = new() { Result = 1, FileName = "back.png" };

        /// <summary>Gets or sets the print data answered by GetBadgePrintDataAsync.</summary>
        public BadgePrintData? PrintData { get; set; } = new() { Header = new BadgePrintHeaderResult { EventName = "Feast", Location = "Hall", BodyText = "[NAME]", TextColor = "#000000", FontSize = 24, Alignment = 2 }, People = [new BadgePrintPersonResult { Key = "A41", Name = "Mary Jones", Role = "Participant" }] };

        /// <summary>Gets or sets the outcome of AddBadgeTemplateAsync (a new id, or a code).</summary>
        public ContentSaveResult Added { get; set; } = new() { Result = 9 };

        /// <summary>Gets or sets the outcome of DeleteBadgeTemplateAsync.</summary>
        public ContentSaveResult Deleted { get; set; } = new() { Result = 1, FileName = "back.png" };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> CallNames { get; } = [];

        /// <summary>Gets the last event identifier received.</summary>
        public int ReceivedEventId { get; private set; }

        /// <summary>Gets the last template identifier received.</summary>
        public int ReceivedId { get; private set; }

        /// <summary>Gets the keys of the last print data call.</summary>
        public IReadOnlyList<string> ReceivedKeys { get; private set; } = [];

        /// <summary>Gets the file name of the last add.</summary>
        public string? ReceivedFileName { get; private set; }

        /// <summary>Records the call and throws when asked to.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The template identifier.</param>
        public void Record(string name, int eventId, int id)
        {
            CallNames.Add(name);
            (ReceivedEventId, ReceivedId) = (eventId, id);
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }
        }

        /// <summary>Returns the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<BadgePeoplePage?> GetBadgePeopleAsync(BadgePeopleQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            Record(nameof(GetBadgePeopleAsync), query.EventId, 0);
            return Task.FromResult(People);
        }

        /// <summary>Returns the configured templates.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The configured templates.</returns>
        public Task<BadgeTemplatePage?> GetBadgeTemplatesAsync(int eventId)
        {
            Record(nameof(GetBadgeTemplatesAsync), eventId, 0);
            return Task.FromResult(Templates);
        }

        /// <summary>Returns the configured template.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The template identifier.</param>
        /// <returns>The configured template.</returns>
        public Task<BadgeTemplateResult?> GetBadgeTemplateByIdAsync(int eventId, int id)
        {
            Record(nameof(GetBadgeTemplateByIdAsync), eventId, id);
            return Task.FromResult(Template);
        }

        /// <summary>Returns the configured file answer.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The template identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ContentSaveResult> GetBadgeFileAsync(int eventId, int id)
        {
            Record(nameof(GetBadgeFileAsync), eventId, id);
            return Task.FromResult(File);
        }

        /// <summary>Records the keys and returns the configured print data.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="templateId">The template identifier.</param>
        /// <param name="keys">The keys.</param>
        /// <returns>The configured print data.</returns>
        public Task<BadgePrintData?> GetBadgePrintDataAsync(int eventId, int templateId, IReadOnlyList<string> keys)
        {
            ReceivedKeys = keys;
            Record(nameof(GetBadgePrintDataAsync), eventId, templateId);
            return Task.FromResult(PrintData);
        }

        /// <summary>Records the file name and returns the configured outcome.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The template.</param>
        /// <param name="fileName">The server-chosen file name, or null.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ContentSaveResult> AddBadgeTemplateAsync(int eventId, BadgeTemplateDTO input, string? fileName)
        {
            ReceivedFileName = fileName;
            Record(nameof(AddBadgeTemplateAsync), eventId, 0);
            return Task.FromResult(Added);
        }

        /// <summary>Returns the configured outcome.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The template identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ContentSaveResult> DeleteBadgeTemplateAsync(int eventId, int id)
        {
            Record(nameof(DeleteBadgeTemplateAsync), eventId, id);
            return Task.FromResult(Deleted);
        }
    }
}
