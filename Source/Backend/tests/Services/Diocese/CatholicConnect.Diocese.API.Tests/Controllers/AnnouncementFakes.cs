namespace CatholicConnect.Diocese.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of IAnnouncementService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeAnnouncementService: RecordingFake, IAnnouncementService
    {
        /// <summary>Records GetAnnouncementListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetAnnouncementListAsync(AnnouncementQueryDTO query)
        {
            return Record(nameof(GetAnnouncementListAsync), query);
        }

        /// <summary>Records GetAnnouncementByIdAsync.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetAnnouncementByIdAsync(int id)
        {
            return Record(nameof(GetAnnouncementByIdAsync), id);
        }

        /// <summary>Records GetAnnouncementOptionsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetAnnouncementOptionsAsync()
        {
            return Record(nameof(GetAnnouncementOptionsAsync));
        }

        /// <summary>Records AddAnnouncementAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddAnnouncementAsync(AnnouncementDTO input)
        {
            return Record(nameof(AddAnnouncementAsync), input);
        }

        /// <summary>Records UpdateAnnouncementAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateAnnouncementAsync(AnnouncementUpdateDTO input)
        {
            return Record(nameof(UpdateAnnouncementAsync), input);
        }

        /// <summary>Records DeleteAnnouncementAsync.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteAnnouncementAsync(int id)
        {
            return Record(nameof(DeleteAnnouncementAsync), id);
        }
    }

    /// <summary>
    /// Hand-written fake of IBishopMessageService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeBishopMessageService: RecordingFake, IBishopMessageService
    {
        /// <summary>Records GetMessageAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMessageAsync()
        {
            return Record(nameof(GetMessageAsync));
        }

        /// <summary>Records SaveMessageAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveMessageAsync(BishopMessageDTO input)
        {
            return Record(nameof(SaveMessageAsync), input);
        }

        /// <summary>Records GetMessageHistoryAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMessageHistoryAsync(BishopMessageHistoryQueryDTO query)
        {
            return Record(nameof(GetMessageHistoryAsync), query);
        }

        /// <summary>Records GetMessageVersionAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMessageVersionAsync(BishopMessageVersionQueryDTO query)
        {
            return Record(nameof(GetMessageVersionAsync), query);
        }

        /// <summary>Records RestoreMessageVersionAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> RestoreMessageVersionAsync(BishopMessageRestoreDTO input)
        {
            return Record(nameof(RestoreMessageVersionAsync), input);
        }
    }
}
