namespace CatholicConnect.Parish.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of IChurchProfileService: every method answers with the same configured ResultArgs and records its name.
    /// </summary>
    public sealed class FakeChurchProfileService: IChurchProfileService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Records GetDioceseAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetDioceseAsync()
        {
            Calls.Add(nameof(GetDioceseAsync));
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetVicariateAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetVicariateAsync()
        {
            Calls.Add(nameof(GetVicariateAsync));
            return Task.FromResult(Answer);
        }
    }

    /// <summary>
    /// Hand-written fake of IParishProfileService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeParishProfileService: IParishProfileService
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

        /// <summary>Records GetProfileAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetProfileAsync()
        {
            return Record(nameof(GetProfileAsync));
        }

        /// <summary>Records GetOptionsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetOptionsAsync()
        {
            return Record(nameof(GetOptionsAsync));
        }

        /// <summary>Records GetLogoAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetLogoAsync()
        {
            return Record(nameof(GetLogoAsync));
        }

        /// <summary>Records GetPastorsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetPastorsAsync()
        {
            return Record(nameof(GetPastorsAsync));
        }

        /// <summary>Records GetClusterAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetClusterAsync()
        {
            return Record(nameof(GetClusterAsync));
        }

        /// <summary>Records GetPastorHistoryAsync.</summary>
        /// <param name="query">The paging values.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetPastorHistoryAsync(PastorHistoryQueryDTO query)
        {
            return Record(nameof(GetPastorHistoryAsync), query);
        }

        /// <summary>Records UpdateParishAsync.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateParishAsync(ParishProfileUpdateDTO input)
        {
            return Record(nameof(UpdateParishAsync), input);
        }
    }

    /// <summary>
    /// Hand-written fake of IMissionParishService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeMissionParishService: IMissionParishService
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

        /// <summary>Records GetMissionParishListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMissionParishListAsync(MissionParishQueryDTO query)
        {
            return Record(nameof(GetMissionParishListAsync), query);
        }

        /// <summary>Records GetMissionParishByIdAsync.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMissionParishByIdAsync(int id)
        {
            return Record(nameof(GetMissionParishByIdAsync), id);
        }

        /// <summary>Records GetOptionsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetOptionsAsync()
        {
            return Record(nameof(GetOptionsAsync));
        }

        /// <summary>Records AddMissionParishAsync.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddMissionParishAsync(MissionParishDTO input)
        {
            return Record(nameof(AddMissionParishAsync), input);
        }

        /// <summary>Records UpdateMissionParishAsync.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateMissionParishAsync(MissionParishUpdateDTO input)
        {
            return Record(nameof(UpdateMissionParishAsync), input);
        }

        /// <summary>Records DeleteMissionParishAsync.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteMissionParishAsync(int id)
        {
            return Record(nameof(DeleteMissionParishAsync), id);
        }
    }
}
