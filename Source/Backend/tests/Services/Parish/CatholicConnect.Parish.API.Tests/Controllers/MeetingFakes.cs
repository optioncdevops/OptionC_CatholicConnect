namespace CatholicConnect.Parish.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of IMeetingService: every method answers with the same configured ResultArgs and records its name, ministry kind and arguments.
    /// </summary>
    public sealed class FakeMeetingService: IMeetingService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the ministry kind of the last call.</summary>
        public MinistryKind? LastKind { get; private set; }

        /// <summary>Gets the last argument received (the attachment identifier for the attachment methods).</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Gets the meeting received by the last attachment read or removal, or null for the other methods.</summary>
        public int? LastMeetingId { get; private set; }

        /// <summary>Records a call and returns the configured answer.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="kind">The ministry kind.</param>
        /// <param name="argument">The argument received.</param>
        /// <param name="meetingId">The meeting of an attachment read or removal, or null.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> Record(string name, MinistryKind kind, object? argument, int? meetingId = null)
        {
            Calls.Add(name);
            LastKind = kind;
            LastArgument = argument;
            LastMeetingId = meetingId;
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetMeetingsAsync.</summary>
        /// <param name="kind">The ministry kind.</param>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMeetingsAsync(MinistryKind kind, MeetingQueryDTO query)
        {
            return Record(nameof(GetMeetingsAsync), kind, query);
        }

        /// <summary>Records GetMeetingAsync.</summary>
        /// <param name="kind">The ministry kind.</param>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMeetingAsync(MinistryKind kind, int id)
        {
            return Record(nameof(GetMeetingAsync), kind, id);
        }

        /// <summary>Records GetOptionsAsync.</summary>
        /// <param name="kind">The ministry kind.</param>
        /// <param name="ministryId">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetOptionsAsync(MinistryKind kind, int ministryId)
        {
            return Record(nameof(GetOptionsAsync), kind, ministryId);
        }

        /// <summary>Records GetAttachmentAsync.</summary>
        /// <param name="kind">The ministry kind.</param>
        /// <param name="meetingId">The meeting.</param>
        /// <param name="attachmentId">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetAttachmentAsync(MinistryKind kind, int meetingId, int attachmentId)
        {
            return Record(nameof(GetAttachmentAsync), kind, attachmentId, meetingId);
        }

        /// <summary>Records AddMeetingAsync.</summary>
        /// <param name="kind">The ministry kind.</param>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddMeetingAsync(MinistryKind kind, MeetingDTO input)
        {
            return Record(nameof(AddMeetingAsync), kind, input);
        }

        /// <summary>Records AddAttachmentAsync.</summary>
        /// <param name="kind">The ministry kind.</param>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddAttachmentAsync(MinistryKind kind, MeetingAttachmentDTO input)
        {
            return Record(nameof(AddAttachmentAsync), kind, input);
        }

        /// <summary>Records UpdateMeetingAsync.</summary>
        /// <param name="kind">The ministry kind.</param>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateMeetingAsync(MinistryKind kind, MeetingUpdateDTO input)
        {
            return Record(nameof(UpdateMeetingAsync), kind, input);
        }

        /// <summary>Records DeleteMeetingAsync.</summary>
        /// <param name="kind">The ministry kind.</param>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteMeetingAsync(MinistryKind kind, int id)
        {
            return Record(nameof(DeleteMeetingAsync), kind, id);
        }

        /// <summary>Records RemoveAttachmentAsync.</summary>
        /// <param name="kind">The ministry kind.</param>
        /// <param name="meetingId">The meeting.</param>
        /// <param name="attachmentId">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> RemoveAttachmentAsync(MinistryKind kind, int meetingId, int attachmentId)
        {
            return Record(nameof(RemoveAttachmentAsync), kind, attachmentId, meetingId);
        }
    }
}
