namespace CatholicConnect.Parish.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of IMyMinistryService: every method answers with the same configured ResultArgs and records its name and arguments.
    /// </summary>
    public sealed class FakeMyMinistryService: IMyMinistryService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received (the meeting for the meeting read, the attachment for the attachment read), or null for the list.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Gets the ministry received by the last meeting or attachment read, or null for the other methods.</summary>
        public int? LastMinistryId { get; private set; }

        /// <summary>Gets the meeting received by the last attachment read, or null for the other methods.</summary>
        public int? LastMeetingId { get; private set; }

        /// <summary>Records a call and returns the configured answer.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="argument">The argument received.</param>
        /// <param name="ministryId">The ministry of a meeting or attachment read, or null.</param>
        /// <param name="meetingId">The meeting of an attachment read, or null.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> Record(string name, object? argument, int? ministryId = null, int? meetingId = null)
        {
            Calls.Add(name);
            LastArgument = argument;
            LastMinistryId = ministryId;
            LastMeetingId = meetingId;
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetMyMinistriesAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMyMinistriesAsync()
        {
            return Record(nameof(GetMyMinistriesAsync), null);
        }

        /// <summary>Records GetMyMinistryAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMyMinistryAsync(int id)
        {
            return Record(nameof(GetMyMinistryAsync), id);
        }

        /// <summary>Records GetActivitiesAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetActivitiesAsync(MyMinistryQueryDTO query)
        {
            return Record(nameof(GetActivitiesAsync), query);
        }

        /// <summary>Records GetMeetingsAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMeetingsAsync(MyMinistryQueryDTO query)
        {
            return Record(nameof(GetMeetingsAsync), query);
        }

        /// <summary>Records GetMeetingAsync.</summary>
        /// <param name="ministryId">The ministry.</param>
        /// <param name="meetingId">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMeetingAsync(int ministryId, int meetingId)
        {
            return Record(nameof(GetMeetingAsync), meetingId, ministryId);
        }

        /// <summary>Records GetAttachmentAsync.</summary>
        /// <param name="ministryId">The ministry.</param>
        /// <param name="meetingId">The meeting.</param>
        /// <param name="attachmentId">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetAttachmentAsync(int ministryId, int meetingId, int attachmentId)
        {
            return Record(nameof(GetAttachmentAsync), attachmentId, ministryId, meetingId);
        }
    }
}
