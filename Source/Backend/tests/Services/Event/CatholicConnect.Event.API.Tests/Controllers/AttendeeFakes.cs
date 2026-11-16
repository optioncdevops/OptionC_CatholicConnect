namespace CatholicConnect.Event.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of IAttendeeService: every method answers with the same configured ResultArgs and records its name and arguments.
    /// </summary>
    public sealed class FakeAttendeeService: IAttendeeService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last body or query received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Gets the last event identifier received.</summary>
        public int LastEventId { get; private set; }

        /// <summary>Gets the last attendee identifier received.</summary>
        public int LastId { get; private set; }

        /// <summary>Records GetAttendeeListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetAttendeeListAsync(AttendeeQueryDTO query)
        {
            Calls.Add(nameof(GetAttendeeListAsync));
            LastArgument = query;
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetAttendeeByIdAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The attendee identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetAttendeeByIdAsync(int eventId, int id)
        {
            Calls.Add(nameof(GetAttendeeByIdAsync));
            (LastEventId, LastId) = (eventId, id);
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetImportTemplateAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetImportTemplateAsync(int eventId)
        {
            Calls.Add(nameof(GetImportTemplateAsync));
            LastEventId = eventId;
            return Task.FromResult(Answer);
        }

        /// <summary>Records AddAttendeeAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddAttendeeAsync(int eventId, AttendeeDTO input)
        {
            Calls.Add(nameof(AddAttendeeAsync));
            LastEventId = eventId;
            LastArgument = input;
            return Task.FromResult(Answer);
        }

        /// <summary>Records ImportAttendeesAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The upload.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ImportAttendeesAsync(int eventId, AttendeeImportDTO input)
        {
            Calls.Add(nameof(ImportAttendeesAsync));
            LastEventId = eventId;
            LastArgument = input;
            return Task.FromResult(Answer);
        }

        /// <summary>Records UpdateAttendeeAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The attendee identifier.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateAttendeeAsync(int eventId, int id, AttendeeBaseDTO input)
        {
            Calls.Add(nameof(UpdateAttendeeAsync));
            (LastEventId, LastId) = (eventId, id);
            LastArgument = input;
            return Task.FromResult(Answer);
        }

        /// <summary>Records DeleteAttendeeAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The attendee identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteAttendeeAsync(int eventId, int id)
        {
            Calls.Add(nameof(DeleteAttendeeAsync));
            (LastEventId, LastId) = (eventId, id);
            return Task.FromResult(Answer);
        }
    }

    /// <summary>
    /// Hand-written fake of ICheckInService: every method answers with the same configured ResultArgs and records its name and arguments.
    /// </summary>
    public sealed class FakeCheckInService: ICheckInService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last body or query received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Gets the last event identifier received.</summary>
        public int LastEventId { get; private set; }

        /// <summary>Gets the last attendee identifier received.</summary>
        public int LastId { get; private set; }

        /// <summary>Records GetCheckInListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetCheckInListAsync(AttendeeQueryDTO query)
        {
            Calls.Add(nameof(GetCheckInListAsync));
            LastArgument = query;
            return Task.FromResult(Answer);
        }

        /// <summary>Records CheckInAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> CheckInAsync(int eventId, CheckInDTO input)
        {
            Calls.Add(nameof(CheckInAsync));
            LastEventId = eventId;
            LastArgument = input;
            return Task.FromResult(Answer);
        }

        /// <summary>Records CheckInAttendeeAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The attendee identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> CheckInAttendeeAsync(int eventId, int id)
        {
            Calls.Add(nameof(CheckInAttendeeAsync));
            (LastEventId, LastId) = (eventId, id);
            return Task.FromResult(Answer);
        }

        /// <summary>Records UndoCheckInAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The attendee identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UndoCheckInAsync(int eventId, int id)
        {
            Calls.Add(nameof(UndoCheckInAsync));
            (LastEventId, LastId) = (eventId, id);
            return Task.FromResult(Answer);
        }
    }

    /// <summary>
    /// Hand-written fake of IBadgeService: every method answers with the same configured ResultArgs and records its name and arguments.
    /// </summary>
    public sealed class FakeBadgeService: IBadgeService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last body or query received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Gets the last event identifier received.</summary>
        public int LastEventId { get; private set; }

        /// <summary>Gets the last template identifier received.</summary>
        public int LastId { get; private set; }

        /// <summary>Records GetBadgePeopleAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetBadgePeopleAsync(BadgePeopleQueryDTO query)
        {
            Calls.Add(nameof(GetBadgePeopleAsync));
            LastArgument = query;
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetBadgeTemplatesAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetBadgeTemplatesAsync(int eventId)
        {
            Calls.Add(nameof(GetBadgeTemplatesAsync));
            LastEventId = eventId;
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetBadgeTemplateByIdAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The template identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetBadgeTemplateByIdAsync(int eventId, int id)
        {
            Calls.Add(nameof(GetBadgeTemplateByIdAsync));
            (LastEventId, LastId) = (eventId, id);
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetBadgeTemplateImageAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The template identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetBadgeTemplateImageAsync(int eventId, int id)
        {
            Calls.Add(nameof(GetBadgeTemplateImageAsync));
            (LastEventId, LastId) = (eventId, id);
            return Task.FromResult(Answer);
        }

        /// <summary>Records PreviewBadgeAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="templateId">The template identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> PreviewBadgeAsync(int eventId, int templateId)
        {
            Calls.Add(nameof(PreviewBadgeAsync));
            (LastEventId, LastId) = (eventId, templateId);
            return Task.FromResult(Answer);
        }

        /// <summary>Records SaveBadgeTemplateAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The form.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveBadgeTemplateAsync(int eventId, BadgeTemplateDTO input)
        {
            Calls.Add(nameof(SaveBadgeTemplateAsync));
            LastEventId = eventId;
            LastArgument = input;
            return Task.FromResult(Answer);
        }

        /// <summary>Records PrintBadgesAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> PrintBadgesAsync(BadgePrintDTO input)
        {
            Calls.Add(nameof(PrintBadgesAsync));
            LastArgument = input;
            return Task.FromResult(Answer);
        }

        /// <summary>Records DeleteBadgeTemplateAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The template identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteBadgeTemplateAsync(int eventId, int id)
        {
            Calls.Add(nameof(DeleteBadgeTemplateAsync));
            (LastEventId, LastId) = (eventId, id);
            return Task.FromResult(Answer);
        }
    }
}
