namespace CatholicConnect.Parish.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of IDailyReadingService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeDailyReadingService: IDailyReadingService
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

        /// <summary>Records GetReadingsAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetReadingsAsync(DailyReadingQueryDTO query)
        {
            return Record(nameof(GetReadingsAsync), query);
        }

        /// <summary>Records GetReadingAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetReadingAsync(int id)
        {
            return Record(nameof(GetReadingAsync), id);
        }

        /// <summary>Records AddReadingAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddReadingAsync(DailyReadingDTO input)
        {
            return Record(nameof(AddReadingAsync), input);
        }

        /// <summary>Records UpdateReadingAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateReadingAsync(DailyReadingUpdateDTO input)
        {
            return Record(nameof(UpdateReadingAsync), input);
        }

        /// <summary>Records DeleteReadingAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteReadingAsync(int id)
        {
            return Record(nameof(DeleteReadingAsync), id);
        }
    }

    /// <summary>
    /// Hand-written fake of ISongService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeSongService: ISongService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received, or null for the options read.</summary>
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

        /// <summary>Records GetSongsAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetSongsAsync(SongQueryDTO query)
        {
            return Record(nameof(GetSongsAsync), query);
        }

        /// <summary>Records GetSongAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetSongAsync(int id)
        {
            return Record(nameof(GetSongAsync), id);
        }

        /// <summary>Records GetOptionsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetOptionsAsync()
        {
            return Record(nameof(GetOptionsAsync), null);
        }

        /// <summary>Records AddSongAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddSongAsync(SongDTO input)
        {
            return Record(nameof(AddSongAsync), input);
        }

        /// <summary>Records AddCategoryAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddCategoryAsync(SongCategoryDTO input)
        {
            return Record(nameof(AddCategoryAsync), input);
        }

        /// <summary>Records UpdateSongAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateSongAsync(SongUpdateDTO input)
        {
            return Record(nameof(UpdateSongAsync), input);
        }

        /// <summary>Records DeleteSongAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteSongAsync(int id)
        {
            return Record(nameof(DeleteSongAsync), id);
        }
    }
}
