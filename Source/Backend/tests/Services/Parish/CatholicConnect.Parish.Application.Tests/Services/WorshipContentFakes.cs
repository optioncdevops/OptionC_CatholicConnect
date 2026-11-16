namespace CatholicConnect.Parish.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of IDailyReadingRepository: configured answers, a throw switch and a record of the calls.
    /// </summary>
    public sealed class FakeDailyReadingRepository: IDailyReadingRepository
    {
        /// <summary>Gets or sets the page answered by GetListAsync.</summary>
        public PagedResult<DailyReadingListResult> Page { get; set; } = new();

        /// <summary>Gets or sets the reading answered by GetByIdAsync.</summary>
        public DailyReadingResult? Reading { get; set; } = new() { Id = 3, Title = "Advent" };

        /// <summary>Gets or sets the outcome answered by the add, update and delete methods.</summary>
        public WorshipContentSaveResult Outcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Records the query and returns the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<DailyReadingListResult>> GetListAsync(DailyReadingQueryDTO query)
        {
            Record(nameof(GetListAsync), query);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Page);
        }

        /// <summary>Records the identifier and returns the configured reading.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured reading.</returns>
        public Task<DailyReadingResult?> GetByIdAsync(int id)
        {
            Record(nameof(GetByIdAsync), id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Reading);
        }

        /// <summary>Records the form and returns the configured outcome.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<WorshipContentSaveResult> AddAsync(DailyReadingDTO input)
        {
            Record(nameof(AddAsync), input);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the form and returns the configured outcome.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<WorshipContentSaveResult> UpdateAsync(DailyReadingUpdateDTO input)
        {
            Record(nameof(UpdateAsync), input);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the identifier and returns the configured outcome.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<WorshipContentSaveResult> DeleteAsync(int id)
        {
            Record(nameof(DeleteAsync), id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records a call.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="argument">The argument received.</param>
        public void Record(string name, object? argument)
        {
            Calls.Add(name);
            ReceivedArgument = argument;
        }
    }

    /// <summary>
    /// Hand-written fake of ISongRepository: configured answers, a throw switch and a record of the calls.
    /// </summary>
    public sealed class FakeSongRepository: ISongRepository
    {
        /// <summary>Gets or sets the page answered by GetListAsync.</summary>
        public PagedResult<SongListResult> Page { get; set; } = new();

        /// <summary>Gets or sets the song answered by GetByIdAsync.</summary>
        public SongResult? Song { get; set; } = new() { Id = 3, CategoryId = 2, Title = "Amazing Grace" };

        /// <summary>Gets or sets the categories answered by GetCategoriesAsync.</summary>
        public List<LookupResult> Categories { get; set; } = [new LookupResult()];

        /// <summary>Gets or sets the outcome answered by the add, update and delete methods.</summary>
        public WorshipContentSaveResult Outcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets the outcome answered by AddCategoryAsync.</summary>
        public WorshipContentSaveResult CategoryOutcome { get; set; } = new() { Result = 5 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received, or null for the categories read.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Records the query and returns the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<SongListResult>> GetListAsync(SongQueryDTO query)
        {
            Record(nameof(GetListAsync), query);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Page);
        }

        /// <summary>Records the identifier and returns the configured song.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured song.</returns>
        public Task<SongResult?> GetByIdAsync(int id)
        {
            Record(nameof(GetByIdAsync), id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Song);
        }

        /// <summary>Records the call and returns the configured categories.</summary>
        /// <returns>The configured categories.</returns>
        public Task<List<LookupResult>> GetCategoriesAsync()
        {
            Record(nameof(GetCategoriesAsync), null);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Categories);
        }

        /// <summary>Records the form and returns the configured outcome.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<WorshipContentSaveResult> AddAsync(SongDTO input)
        {
            Record(nameof(AddAsync), input);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the category form and returns the configured category outcome.</summary>
        /// <param name="input">The category form.</param>
        /// <returns>The configured category outcome.</returns>
        public Task<WorshipContentSaveResult> AddCategoryAsync(SongCategoryDTO input)
        {
            Record(nameof(AddCategoryAsync), input);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(CategoryOutcome);
        }

        /// <summary>Records the form and returns the configured outcome.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<WorshipContentSaveResult> UpdateAsync(SongUpdateDTO input)
        {
            Record(nameof(UpdateAsync), input);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the identifier and returns the configured outcome.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<WorshipContentSaveResult> DeleteAsync(int id)
        {
            Record(nameof(DeleteAsync), id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records a call.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="argument">The argument received.</param>
        public void Record(string name, object? argument)
        {
            Calls.Add(name);
            ReceivedArgument = argument;
        }
    }
}
