namespace CatholicConnect.Parish.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of IPastorMessageService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakePastorMessageService: IPastorMessageService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received, or null for the read that takes none.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Records a call and returns the configured answer.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="argument">The argument received.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> Record(string name, object? argument)
        {
            Calls.Add(name);
            LastArgument = argument;
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetMessageAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMessageAsync()
        {
            return Record(nameof(GetMessageAsync), null);
        }

        /// <summary>Records SaveMessageAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveMessageAsync(PastorMessageDTO input)
        {
            return Record(nameof(SaveMessageAsync), input);
        }
    }

    /// <summary>
    /// Hand-written fake of IAnnouncementService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeAnnouncementService: IAnnouncementService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received, or null for the read that takes none.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Records a call and returns the configured answer.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="argument">The argument received.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> Record(string name, object? argument)
        {
            Calls.Add(name);
            LastArgument = argument;
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetAnnouncementsAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetAnnouncementsAsync(AnnouncementQueryDTO query)
        {
            return Record(nameof(GetAnnouncementsAsync), query);
        }

        /// <summary>Records GetAnnouncementAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetAnnouncementAsync(int id)
        {
            return Record(nameof(GetAnnouncementAsync), id);
        }

        /// <summary>Records GetOptionsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetOptionsAsync()
        {
            return Record(nameof(GetOptionsAsync), null);
        }

        /// <summary>Records AddAnnouncementAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddAnnouncementAsync(AnnouncementDTO input)
        {
            return Record(nameof(AddAnnouncementAsync), input);
        }

        /// <summary>Records UpdateAnnouncementAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateAnnouncementAsync(AnnouncementUpdateDTO input)
        {
            return Record(nameof(UpdateAnnouncementAsync), input);
        }

        /// <summary>Records DeleteAnnouncementAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteAnnouncementAsync(int id)
        {
            return Record(nameof(DeleteAnnouncementAsync), id);
        }
    }
}
