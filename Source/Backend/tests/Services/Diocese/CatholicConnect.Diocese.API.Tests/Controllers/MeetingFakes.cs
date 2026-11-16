namespace CatholicConnect.Diocese.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of IMeetingService: every method answers with the same configured ResultArgs and records its name, its argument and the ministry kind.
    /// </summary>
    public sealed class FakeMeetingService: RecordingFake, IMeetingService
    {
        /// <summary>Records GetMeetingListAsync.</summary>
        /// <param name="kind">The ministry kind.</param>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMeetingListAsync(MinistryKind kind, MeetingQueryDTO query)
        {
            return Record(nameof(GetMeetingListAsync), query, kind);
        }

        /// <summary>Records GetMeetingByIdAsync.</summary>
        /// <param name="kind">The ministry kind.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMeetingByIdAsync(MinistryKind kind, int id)
        {
            return Record(nameof(GetMeetingByIdAsync), id, kind);
        }

        /// <summary>Records GetMeetingOptionsAsync.</summary>
        /// <param name="kind">The ministry kind.</param>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMeetingOptionsAsync(MinistryKind kind, MeetingPersonQueryDTO query)
        {
            return Record(nameof(GetMeetingOptionsAsync), query, kind);
        }

        /// <summary>Records GetAttachmentAsync.</summary>
        /// <param name="kind">The ministry kind.</param>
        /// <param name="key">The attachment key.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetAttachmentAsync(MinistryKind kind, MeetingAttachmentKeyDTO key)
        {
            return Record(nameof(GetAttachmentAsync), key, kind);
        }

        /// <summary>Records AddMeetingAsync.</summary>
        /// <param name="kind">The ministry kind.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddMeetingAsync(MinistryKind kind, MeetingDTO input)
        {
            return Record(nameof(AddMeetingAsync), input, kind);
        }

        /// <summary>Records SaveAttachmentAsync.</summary>
        /// <param name="kind">The ministry kind.</param>
        /// <param name="input">The upload.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveAttachmentAsync(MinistryKind kind, MeetingAttachmentDTO input)
        {
            return Record(nameof(SaveAttachmentAsync), input, kind);
        }

        /// <summary>Records UpdateMeetingAsync.</summary>
        /// <param name="kind">The ministry kind.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateMeetingAsync(MinistryKind kind, MeetingUpdateDTO input)
        {
            return Record(nameof(UpdateMeetingAsync), input, kind);
        }

        /// <summary>Records DeleteMeetingAsync.</summary>
        /// <param name="kind">The ministry kind.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteMeetingAsync(MinistryKind kind, int id)
        {
            return Record(nameof(DeleteMeetingAsync), id, kind);
        }

        /// <summary>Records DeleteAttachmentAsync.</summary>
        /// <param name="kind">The ministry kind.</param>
        /// <param name="key">The attachment key.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteAttachmentAsync(MinistryKind kind, MeetingAttachmentKeyDTO key)
        {
            return Record(nameof(DeleteAttachmentAsync), key, kind);
        }
    }
}
