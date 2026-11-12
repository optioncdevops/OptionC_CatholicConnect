namespace CatholicConnect.Parish.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of ISupportDataService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeSupportDataService: ISupportDataService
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

        /// <summary>Records GetSupportDataListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetSupportDataListAsync(SupportDataQueryDTO query)
        {
            return Record(nameof(GetSupportDataListAsync), query);
        }

        /// <summary>Records GetSupportDataByIdAsync.</summary>
        /// <param name="key">The key.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetSupportDataByIdAsync(SupportDataKeyDTO key)
        {
            return Record(nameof(GetSupportDataByIdAsync), key);
        }

        /// <summary>Records GetStudyLevelOptionListAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetStudyLevelOptionListAsync()
        {
            return Record(nameof(GetStudyLevelOptionListAsync));
        }

        /// <summary>Records AddSupportDataAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddSupportDataAsync(SupportDataDTO input)
        {
            return Record(nameof(AddSupportDataAsync), input);
        }

        /// <summary>Records UpdateSupportDataAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateSupportDataAsync(SupportDataUpdateDTO input)
        {
            return Record(nameof(UpdateSupportDataAsync), input);
        }

        /// <summary>Records DeleteSupportDataAsync.</summary>
        /// <param name="key">The key.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteSupportDataAsync(SupportDataKeyDTO key)
        {
            return Record(nameof(DeleteSupportDataAsync), key);
        }
    }
}
