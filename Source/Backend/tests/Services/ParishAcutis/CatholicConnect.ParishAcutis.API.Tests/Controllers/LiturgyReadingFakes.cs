namespace CatholicConnect.ParishAcutis.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of ILiturgyReadingService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeLiturgyReadingService: ILiturgyReadingService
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
        public Task<ResultArgs> Record(string name, object? argument = null)
        {
            Calls.Add(name);
            LastArgument = argument;
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetReadingListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetReadingListAsync(LiturgyReadingQueryDTO query)
        {
            return Record(nameof(GetReadingListAsync), query);
        }

        /// <summary>Records GetCalendarAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetCalendarAsync(LiturgyCalendarQueryDTO query)
        {
            return Record(nameof(GetCalendarAsync), query);
        }

        /// <summary>Records GetReadingByIdAsync.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetReadingByIdAsync(int id)
        {
            return Record(nameof(GetReadingByIdAsync), id);
        }

        /// <summary>Records AddReadingAsync.</summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddReadingAsync(LiturgyReadingDTO input)
        {
            return Record(nameof(AddReadingAsync), input);
        }

        /// <summary>Records UpdateReadingAsync.</summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateReadingAsync(LiturgyReadingUpdateDTO input)
        {
            return Record(nameof(UpdateReadingAsync), input);
        }

        /// <summary>Records DeleteReadingAsync.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteReadingAsync(int id)
        {
            return Record(nameof(DeleteReadingAsync), id);
        }
    }
}
