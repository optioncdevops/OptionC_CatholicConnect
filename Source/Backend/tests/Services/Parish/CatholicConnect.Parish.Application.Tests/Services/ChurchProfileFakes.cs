namespace CatholicConnect.Parish.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of IChurchProfileRepository: answers with the values a test sets.
    /// </summary>
    public sealed class FakeChurchProfileRepository: IChurchProfileRepository
    {
        /// <summary>Gets or sets the diocese answered by GetDioceseAsync.</summary>
        public DioceseProfileResult? Diocese { get; set; }

        /// <summary>Gets or sets the vicariate answered by GetVicariateAsync.</summary>
        public VicariateProfileResult? Vicariate { get; set; }

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls of any method.</summary>
        public int Calls { get; private set; }

        /// <summary>Counts the call and returns the configured diocese.</summary>
        /// <returns>The configured diocese.</returns>
        public Task<DioceseProfileResult?> GetDioceseAsync()
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Diocese);
        }

        /// <summary>Counts the call and returns the configured vicariate.</summary>
        /// <returns>The configured vicariate.</returns>
        public Task<VicariateProfileResult?> GetVicariateAsync()
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Vicariate);
        }
    }

    /// <summary>
    /// Hand-written fake of IParishProfileRepository: answers with the values a test sets and records what it was asked.
    /// </summary>
    public sealed class FakeParishProfileRepository: IParishProfileRepository
    {
        /// <summary>Gets or sets the profile answered by GetProfileAsync.</summary>
        public ParishProfileDetailResult? Profile { get; set; }

        /// <summary>Gets or sets the lists answered by GetOptionsAsync.</summary>
        public ParishProfileOptionsResult Options { get; set; } = new();

        /// <summary>Gets or sets the file name answered by GetLogoFileNameAsync.</summary>
        public string? LogoFileName { get; set; }

        /// <summary>Gets or sets the clergy answered by GetPastorsAsync.</summary>
        public List<ParishClergyResult> Pastors { get; set; } = [];

        /// <summary>Gets or sets the cluster card answered by GetClusterAsync.</summary>
        public ParishClusterDetailResult Cluster { get; set; } = new();

        /// <summary>Gets or sets the page answered by GetPastorHistoryAsync.</summary>
        public PagedResult<PastorHistoryResult> History { get; set; } = new();

        /// <summary>Gets the query received by the last GetPastorHistoryAsync call.</summary>
        public PastorHistoryQueryDTO? ReceivedHistoryQuery { get; private set; }

        /// <summary>Gets or sets the outcome answered by UpdateParishAsync.</summary>
        public ParishProfileSaveResult Outcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls of any method.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the form received by the last UpdateParishAsync call.</summary>
        public ParishProfileUpdateDTO? ReceivedInput { get; private set; }

        /// <summary>Gets the logo file name received by the last UpdateParishAsync call.</summary>
        public string? ReceivedLogoFileName { get; private set; }

        /// <summary>Counts the call and returns the configured profile.</summary>
        /// <returns>The configured profile.</returns>
        public Task<ParishProfileDetailResult?> GetProfileAsync()
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Profile);
        }

        /// <summary>Counts the call and returns the configured lists.</summary>
        /// <returns>The configured lists.</returns>
        public Task<ParishProfileOptionsResult> GetOptionsAsync()
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Options);
        }

        /// <summary>Counts the call and returns the configured file name.</summary>
        /// <returns>The configured file name.</returns>
        public Task<string?> GetLogoFileNameAsync()
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(LogoFileName);
        }

        /// <summary>Counts the call and returns the configured clergy.</summary>
        /// <returns>The configured clergy.</returns>
        public Task<List<ParishClergyResult>> GetPastorsAsync()
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Pastors);
        }

        /// <summary>Counts the call and returns the configured cluster card.</summary>
        /// <returns>The configured cluster card.</returns>
        public Task<ParishClusterDetailResult> GetClusterAsync()
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Cluster);
        }

        /// <summary>Records the query and returns the configured pastor history page.</summary>
        /// <param name="query">The paging values.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<PastorHistoryResult>> GetPastorHistoryAsync(PastorHistoryQueryDTO query)
        {
            Calls++;
            ReceivedHistoryQuery = query;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(History);
        }

        /// <summary>Records the form and the logo name and returns the configured outcome.</summary>
        /// <param name="input">The form.</param>
        /// <param name="logoFileName">The logo name.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ParishProfileSaveResult> UpdateParishAsync(ParishProfileUpdateDTO input, string? logoFileName)
        {
            Calls++;
            ReceivedInput = input;
            ReceivedLogoFileName = logoFileName;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }
    }

    /// <summary>
    /// Hand-written fake of IMissionParishRepository: answers with the values a test sets and records what it was asked.
    /// </summary>
    public sealed class FakeMissionParishRepository: IMissionParishRepository
    {
        /// <summary>Gets or sets the page answered by GetMissionParishListAsync.</summary>
        public PagedResult<MissionParishBaseResult> Page { get; set; } = new();

        /// <summary>Gets or sets the mission parish answered by GetMissionParishByIdAsync.</summary>
        public MissionParishResult? Mission { get; set; }

        /// <summary>Gets or sets the lists answered by GetOptionsAsync.</summary>
        public MissionParishOptionsResult Options { get; set; } = new();

        /// <summary>Gets or sets the outcome answered by the add, update and delete methods.</summary>
        public MissionParishSaveResult Outcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls of any method.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the last query, identifier or form received.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Records the query and returns the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<MissionParishBaseResult>> GetMissionParishListAsync(MissionParishQueryDTO query)
        {
            Calls++;
            ReceivedArgument = query;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Page);
        }

        /// <summary>Records the identifier and returns the configured mission parish.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured mission parish.</returns>
        public Task<MissionParishResult?> GetMissionParishByIdAsync(int id)
        {
            Calls++;
            ReceivedArgument = id;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Mission);
        }

        /// <summary>Counts the call and returns the configured lists.</summary>
        /// <returns>The configured lists.</returns>
        public Task<MissionParishOptionsResult> GetOptionsAsync()
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Options);
        }

        /// <summary>Records the form and returns the configured outcome.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<MissionParishSaveResult> AddMissionParishAsync(MissionParishDTO input)
        {
            Calls++;
            ReceivedArgument = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the form and returns the configured outcome.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<MissionParishSaveResult> UpdateMissionParishAsync(MissionParishUpdateDTO input)
        {
            Calls++;
            ReceivedArgument = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the identifier and returns the configured outcome.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<MissionParishSaveResult> DeleteMissionParishAsync(int id)
        {
            Calls++;
            ReceivedArgument = id;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }
    }
}
