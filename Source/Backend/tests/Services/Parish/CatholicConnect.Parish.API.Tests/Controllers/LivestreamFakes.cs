namespace CatholicConnect.Parish.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of ILivestreamService, IVideoService and IAdorationService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeLivestreamServices: ILivestreamService, IVideoService, IAdorationService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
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

        /// <summary>Records GetLivestreamAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetLivestreamAsync()
        {
            return Record(nameof(GetLivestreamAsync), null);
        }

        /// <summary>Records SaveProgressAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveProgressAsync(VideoProgressDTO input)
        {
            return Record(nameof(SaveProgressAsync), input);
        }

        /// <summary>Records GetAdorationAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetAdorationAsync(AdorationQueryDTO query)
        {
            return Record(nameof(GetAdorationAsync), query);
        }

        /// <summary>Records SignUpAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SignUpAsync(AdorationDTO input)
        {
            return Record(nameof(SignUpAsync), input);
        }

        /// <summary>Records CancelAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> CancelAsync(int id)
        {
            return Record(nameof(CancelAsync), id);
        }
    }
}
