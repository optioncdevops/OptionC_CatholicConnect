namespace CatholicConnect.AIAssistant.API.Tests.Controllers
{
    /// <summary>
    /// A fake IAICustomerKeyService for the controller tests: it records the call and the argument and answers with a configured ResultArgs.
    /// </summary>
    public sealed class FakeAICustomerKeyService: IAICustomerKeyService
    {
        /// <summary>Gets or sets the answer every method returns.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods that were called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the argument of the last call.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>
        /// Records a provider list call.
        /// </summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetAIProviderListAsync()
        {
            Calls.Add(nameof(GetAIProviderListAsync));
            return Task.FromResult(Answer);
        }

        /// <summary>
        /// Records a platform key list call.
        /// </summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetAIPlatformKeyListAsync()
        {
            Calls.Add(nameof(GetAIPlatformKeyListAsync));
            return Task.FromResult(Answer);
        }

        /// <summary>
        /// Records a save call.
        /// </summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveAICustomerKeyAsync(AICustomerApiKeyDTO input)
        {
            Calls.Add(nameof(SaveAICustomerKeyAsync));
            LastArgument = input;
            return Task.FromResult(Answer);
        }

        /// <summary>
        /// Records a key list call.
        /// </summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetAIKeyListAsync(AIKeyQueryDTO query)
        {
            Calls.Add(nameof(GetAIKeyListAsync));
            LastArgument = query;
            return Task.FromResult(Answer);
        }

        /// <summary>
        /// Records a key status call.
        /// </summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateAIKeyStatusAsync(AIKeyStatusDTO input)
        {
            Calls.Add(nameof(UpdateAIKeyStatusAsync));
            LastArgument = input;
            return Task.FromResult(Answer);
        }

        /// <summary>
        /// Records a key limit and models change call.
        /// </summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateAIKeyAsync(AIKeyUpdateDTO input)
        {
            Calls.Add(nameof(UpdateAIKeyAsync));
            LastArgument = input;
            return Task.FromResult(Answer);
        }

        /// <summary>
        /// Records a platform key add call.
        /// </summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddAIPlatformKeyAsync(AIPlatformKeyDTO input)
        {
            Calls.Add(nameof(AddAIPlatformKeyAsync));
            LastArgument = input;
            return Task.FromResult(Answer);
        }
    }

    /// <summary>
    /// A fake IAIAssistantService for the controller tests: it records the call and answers with a configured ResultArgs.
    /// </summary>
    public sealed class FakeAIAssistantService: IAIAssistantService
    {
        /// <summary>Gets or sets the answer every method returns.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.DataRetrievedSuccessfully };

        /// <summary>Gets the names of the methods that were called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>
        /// Records a status call.
        /// </summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetAIAssistantStatusAsync()
        {
            Calls.Add(nameof(GetAIAssistantStatusAsync));
            return Task.FromResult(Answer);
        }
    }
}
