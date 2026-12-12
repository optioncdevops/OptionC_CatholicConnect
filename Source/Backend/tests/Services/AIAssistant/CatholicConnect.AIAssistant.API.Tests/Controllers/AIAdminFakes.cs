namespace CatholicConnect.AIAssistant.API.Tests.Controllers
{
    /// <summary>
    /// The shared part of the controller test fakes of the three staff pages: it records the names of the methods called and the last argument, and answers with a configured ResultArgs.
    /// </summary>
    public abstract class FakeServiceBase
    {
        /// <summary>Gets or sets the answer every method returns.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods that were called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the argument of the last call.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>
        /// Records one call and returns the configured answer.
        /// </summary>
        /// <param name="method">The method name.</param>
        /// <param name="argument">The argument, or null.</param>
        /// <returns>The configured answer.</returns>
        protected Task<ResultArgs> Record(string method, object? argument)
        {
            Calls.Add(method);
            LastArgument = argument;
            return Task.FromResult(Answer);
        }
    }

    /// <summary>
    /// A fake IAIUsageService for the controller tests.
    /// </summary>
    public sealed class FakeAIUsageService: FakeServiceBase, IAIUsageService
    {
        /// <summary>Records a usage list read.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetAIUsageListAsync(AIUsageQueryDTO query)
        {
            return Record(nameof(GetAIUsageListAsync), query);
        }

        /// <summary>Records a summary read.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetAIUsageSummaryAsync(AIUsageSummaryQueryDTO query)
        {
            return Record(nameof(GetAIUsageSummaryAsync), query);
        }
    }

    /// <summary>
    /// A fake IAIProviderService for the controller tests.
    /// </summary>
    public sealed class FakeAIProviderService: FakeServiceBase, IAIProviderService
    {
        /// <summary>Records a catalogue read.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetAIProviderCatalogListAsync()
        {
            return Record(nameof(GetAIProviderCatalogListAsync), null);
        }

        /// <summary>Records a model list read.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetAIModelListAsync(AIModelQueryDTO query)
        {
            return Record(nameof(GetAIModelListAsync), query);
        }

        /// <summary>Records a weight list read.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetAITokenWeightListAsync()
        {
            return Record(nameof(GetAITokenWeightListAsync), null);
        }

        /// <summary>Records a model add.</summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveAIModelAsync(AIModelDTO input)
        {
            return Record(nameof(SaveAIModelAsync), input);
        }

        /// <summary>Records a provider update.</summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateAIProviderAsync(AIProviderUpdateDTO input)
        {
            return Record(nameof(UpdateAIProviderAsync), input);
        }

        /// <summary>Records a model update.</summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateAIModelAsync(AIModelUpdateDTO input)
        {
            return Record(nameof(UpdateAIModelAsync), input);
        }

        /// <summary>Records a weight update.</summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateAITokenWeightAsync(AITokenWeightDTO input)
        {
            return Record(nameof(UpdateAITokenWeightAsync), input);
        }

        /// <summary>Records a provider add.</summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddAIProviderAsync(AIProviderAddDTO input)
        {
            return Record(nameof(AddAIProviderAsync), input);
        }
    }
}
