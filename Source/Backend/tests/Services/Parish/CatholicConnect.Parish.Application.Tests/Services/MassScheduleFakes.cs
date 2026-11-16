namespace CatholicConnect.Parish.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of IMassScheduleRepository: configured answers, a throw switch and a record of the calls.
    /// </summary>
    public sealed class FakeMassScheduleRepository: IMassScheduleRepository
    {
        /// <summary>Gets or sets the churches answered by GetChurchesAsync.</summary>
        public List<MassChurchResult> Churches { get; set; } = [new MassChurchResult { Id = 12, Name = "St. Mary" }];

        /// <summary>Gets or sets the rows answered by GetScheduleAsync.</summary>
        public List<MassScheduleRowResult> Rows { get; set; } = [new MassScheduleRowResult { ScheduleId = 3, TypeId = 1 }];

        /// <summary>Gets or sets the schedule answered by GetByIdAsync.</summary>
        public MassScheduleResult? Schedule { get; set; } = new() { Id = 3, ChurchId = 12, TypeId = 1 };

        /// <summary>Gets or sets the lists answered by GetOptionsAsync.</summary>
        public MassScheduleOptionsResult Options { get; set; } = new();

        /// <summary>Gets or sets the places answered by GetPlacesAsync.</summary>
        public List<MassPlaceResult> Places { get; set; } = [new MassPlaceResult { Id = 2, Name = "Main Church" }];

        /// <summary>Gets or sets the outcome answered by the schedule add, update and delete methods.</summary>
        public MassScheduleSaveResult Outcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets the outcome answered by the place save and delete methods.</summary>
        public MassScheduleSaveResult PlaceOutcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received, or null for the reads that take none.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Records the call and returns the configured churches.</summary>
        /// <returns>The configured churches.</returns>
        public Task<List<MassChurchResult>> GetChurchesAsync()
        {
            Record(nameof(GetChurchesAsync), null);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Churches);
        }

        /// <summary>Records the church and returns the configured rows.</summary>
        /// <param name="churchId">The church.</param>
        /// <returns>The configured rows.</returns>
        public Task<List<MassScheduleRowResult>> GetScheduleAsync(int churchId)
        {
            Record(nameof(GetScheduleAsync), churchId);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Rows);
        }

        /// <summary>Records the identifier and returns the configured schedule.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured schedule.</returns>
        public Task<MassScheduleResult?> GetByIdAsync(int id)
        {
            Record(nameof(GetByIdAsync), id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Schedule);
        }

        /// <summary>Records the call and returns the configured lists.</summary>
        /// <returns>The configured lists.</returns>
        public Task<MassScheduleOptionsResult> GetOptionsAsync()
        {
            Record(nameof(GetOptionsAsync), null);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Options);
        }

        /// <summary>Records the form and returns the configured outcome.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<MassScheduleSaveResult> AddAsync(MassScheduleDTO input)
        {
            Record(nameof(AddAsync), input);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the form and returns the configured outcome.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<MassScheduleSaveResult> UpdateAsync(MassScheduleUpdateDTO input)
        {
            Record(nameof(UpdateAsync), input);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the identifier and returns the configured outcome.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<MassScheduleSaveResult> DeleteAsync(int id)
        {
            Record(nameof(DeleteAsync), id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the call and returns the configured places.</summary>
        /// <returns>The configured places.</returns>
        public Task<List<MassPlaceResult>> GetPlacesAsync()
        {
            Record(nameof(GetPlacesAsync), null);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Places);
        }

        /// <summary>Records the place and returns the configured place outcome.</summary>
        /// <param name="input">The place.</param>
        /// <returns>The configured place outcome.</returns>
        public Task<MassScheduleSaveResult> SavePlaceAsync(MassPlaceDTO input)
        {
            Record(nameof(SavePlaceAsync), input);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(PlaceOutcome);
        }

        /// <summary>Records the identifier and returns the configured place outcome.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured place outcome.</returns>
        public Task<MassScheduleSaveResult> DeletePlaceAsync(int id)
        {
            Record(nameof(DeletePlaceAsync), id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(PlaceOutcome);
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
    /// Hand-written fake of ILiturgyCalendarRepository: configured readings, a throw switch and a record of the calls.
    /// </summary>
    public sealed class FakeLiturgyCalendarRepository: ILiturgyCalendarRepository
    {
        /// <summary>Gets or sets the readings answered by GetReadingsAsync.</summary>
        public List<LiturgyReadingResult> Readings { get; set; } = [new LiturgyReadingResult { Id = 5, LiturgyDate = new DateTime(2026, 11, 29), Title = "First Sunday Of Advent" }];

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Records the query and returns the configured readings.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured readings.</returns>
        public Task<List<LiturgyReadingResult>> GetReadingsAsync(LiturgyCalendarQueryDTO query)
        {
            Calls.Add(nameof(GetReadingsAsync));
            ReceivedArgument = query;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Readings);
        }
    }
}
