namespace CatholicConnect.Parish.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of IReadingRepository: returns one Gospel reading, or throws when configured; records the days the sync asks about and saves.
    /// </summary>
    public sealed class FakeReadingRepository: IReadingRepository
    {
        /// <summary>Gets or sets a value indicating whether the method throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets or sets the dates (yyyy-MM-dd) that count as already copied.</summary>
        public HashSet<string> CopiedDates { get; set; } = [];

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the days saved by SaveFeedAsync.</summary>
        public List<ReadingFeedDTO> Saved { get; } = [];

        /// <summary>Gets the last query of GetByDateAsync.</summary>
        public ReadingQueryDTO? LastQuery { get; private set; }

        /// <summary>Records GetTodayAsync.</summary>
        /// <returns>One Gospel reading.</returns>
        public Task<TodayReadingsResult> GetTodayAsync()
        {
            Calls.Add(nameof(GetTodayAsync));
            return Throws ? throw new InvalidOperationException("boom") : Task.FromResult(new TodayReadingsResult { SourceUrl = "https://example.test", Readings = [new ReadingResult { Kind = 5, Reference = "Luke 1:26-38" }] });
        }

        /// <summary>Records GetByDateAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>One Gospel reading with a title.</returns>
        public Task<TodayReadingsResult> GetByDateAsync(ReadingQueryDTO query)
        {
            Calls.Add(nameof(GetByDateAsync));
            LastQuery = query;
            return Throws ? throw new InvalidOperationException("boom") : Task.FromResult(new TodayReadingsResult { Title = "Friday of the Second Week of Advent", Readings = [new ReadingResult { Kind = 5, Reference = "Matthew 11:16-19", Text = "Jesus said to the crowds" }] });
        }

        /// <summary>Records HasFeedDayAsync.</summary>
        /// <param name="date">The argument.</param>
        /// <returns>True when the date is in CopiedDates.</returns>
        public Task<bool> HasFeedDayAsync(string date)
        {
            Calls.Add(nameof(HasFeedDayAsync));
            return Throws ? throw new InvalidOperationException("boom") : Task.FromResult(CopiedDates.Contains(date));
        }

        /// <summary>Records SaveFeedAsync.</summary>
        /// <param name="feed">The argument.</param>
        /// <returns>The number of sections.</returns>
        public Task<int> SaveFeedAsync(ReadingFeedDTO feed)
        {
            ArgumentNullException.ThrowIfNull(feed);
            Calls.Add(nameof(SaveFeedAsync));
            Saved.Add(feed);
            return Throws ? throw new InvalidOperationException("boom") : Task.FromResult(feed.Sections.Count);
        }
    }

    /// <summary>
    /// Hand-written fake of IUsccbReadingFeed: answers one day for every date, or null when configured.
    /// </summary>
    public sealed class FakeUsccbReadingFeed: IUsccbReadingFeed
    {
        /// <summary>Gets or sets a value indicating whether the page cannot be read (the feed answers null).</summary>
        public bool Unavailable { get; set; }

        /// <summary>Gets the dates asked for, in order.</summary>
        public List<string> Dates { get; } = [];

        /// <summary>Records FetchAsync.</summary>
        /// <param name="date">The argument.</param>
        /// <param name="cancellationToken">Ignored.</param>
        /// <returns>A day with a first reading and a Gospel, or null.</returns>
        public Task<ReadingFeedDTO?> FetchAsync(string date, CancellationToken cancellationToken = default)
        {
            Dates.Add(date);
            return Task.FromResult<ReadingFeedDTO?>(Unavailable ? null : new ReadingFeedDTO { Date = date, Title = "A day", Sections = [new ReadingFeedSectionDTO { Kind = 1 }, new ReadingFeedSectionDTO { Kind = 5 }] });
        }
    }

    /// <summary>
    /// Hand-written fake of IReadingPlanRepository: records every call, answers the configured outcome and throws when configured.
    /// </summary>
    public sealed class FakeReadingPlanRepository: IReadingPlanRepository
    {
        /// <summary>Gets or sets the outcome of the toggle.</summary>
        public int Outcome { get; set; } = 1;

        /// <summary>Gets or sets a value indicating whether every method throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Records GetPlanAsync.</summary>
        /// <returns>Two plans with one passage each.</returns>
        public Task<List<ReadingPlanResult>> GetPlanAsync()
        {
            Calls.Add(nameof(GetPlanAsync));
            return Throws ? throw new InvalidOperationException("boom") : Task.FromResult(new List<ReadingPlanResult> { new() { Id = 1, TotalCount = 1, Items = [new ReadingPlanItemResult { PlanId = 1, Position = 1 }] }, new() { Id = 2, TotalCount = 1, Items = [new ReadingPlanItemResult { PlanId = 2, Position = 1 }] } });
        }

        /// <summary>Records CheckItemAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ReadingPlanSaveResult> CheckItemAsync(ReadingPlanItemDTO input)
        {
            Calls.Add(nameof(CheckItemAsync));
            return Throws ? throw new InvalidOperationException("boom") : Task.FromResult(new ReadingPlanSaveResult { Result = Outcome });
        }
    }
}
