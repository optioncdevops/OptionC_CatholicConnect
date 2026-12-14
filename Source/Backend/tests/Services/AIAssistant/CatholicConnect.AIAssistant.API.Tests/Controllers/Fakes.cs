namespace CatholicConnect.AIAssistant.API.Tests.Controllers
{
    /// <summary>
    /// A fake IAICustomerService for the controller tests: it records the call and the argument and answers with a configured ResultArgs.
    /// </summary>
    public sealed class FakeAICustomerService: IAICustomerService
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
        /// <param name="name">The method name.</param>
        /// <param name="argument">The argument it received.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> Record(string name, object argument)
        {
            Calls.Add(name);
            LastArgument = argument;
            return Task.FromResult(Answer);
        }

        /// <summary>
        /// Records a list call.
        /// </summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetAICustomerListAsync(AICustomerQueryDTO query)
        {
            return Record(nameof(GetAICustomerListAsync), query);
        }

        /// <summary>
        /// Records a read call.
        /// </summary>
        /// <param name="key">The key.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetAICustomerByIdAsync(AICustomerKeyDTO key)
        {
            return Record(nameof(GetAICustomerByIdAsync), key);
        }

        /// <summary>
        /// Records an add call.
        /// </summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddAICustomerAsync(AICustomerDTO input)
        {
            return Record(nameof(AddAICustomerAsync), input);
        }

        /// <summary>
        /// Records a key list call.
        /// </summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetAIAccountKeyListAsync(AIAccountKeyQueryDTO query)
        {
            return Record(nameof(GetAIAccountKeyListAsync), query);
        }

        /// <summary>
        /// Records a platform key link call.
        /// </summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddAIAccountPlatformKeyAsync(AIAccountPlatformKeyDTO input)
        {
            return Record(nameof(AddAIAccountPlatformKeyAsync), input);
        }

        /// <summary>
        /// Records a platform key switch call.
        /// </summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateAIAccountPlatformKeyAsync(AIAccountPlatformKeyUpdateDTO input)
        {
            return Record(nameof(UpdateAIAccountPlatformKeyAsync), input);
        }

        /// <summary>
        /// Records an update call.
        /// </summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateAICustomerAsync(AICustomerUpdateDTO input)
        {
            return Record(nameof(UpdateAICustomerAsync), input);
        }

        /// <summary>
        /// Records a model option list call.
        /// </summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetAIAccountModelOptionListAsync(AIAccountModelOptionQueryDTO query)
        {
            return Record(nameof(GetAIAccountModelOptionListAsync), query);
        }
    }

    /// <summary>
    /// A fake IAICustomerUserService for the controller tests: it records the call and the argument and answers with a configured ResultArgs.
    /// </summary>
    public sealed class FakeAICustomerUserService: IAICustomerUserService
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
        /// <param name="name">The method name.</param>
        /// <param name="argument">The argument it received.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> Record(string name, object argument)
        {
            Calls.Add(name);
            LastArgument = argument;
            return Task.FromResult(Answer);
        }

        /// <summary>
        /// Records a list call.
        /// </summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetAICustomerUserListAsync(AICustomerUserQueryDTO query)
        {
            return Record(nameof(GetAICustomerUserListAsync), query);
        }

        /// <summary>
        /// Records a replace-the-set call.
        /// </summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveAICustomerUsersAsync(AICustomerUserSetDTO input)
        {
            return Record(nameof(SaveAICustomerUsersAsync), input);
        }

        /// <summary>
        /// Records an allow-or-stop call.
        /// </summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateAICustomerUserAsync(AICustomerUserDTO input)
        {
            return Record(nameof(UpdateAICustomerUserAsync), input);
        }
    }

    /// <summary>
    /// A fake IStaffAccessService for the filter tests: it records the call and answers with a configured ResultArgs.
    /// </summary>
    public sealed class FakeStaffAccessService: IStaffAccessService
    {
        /// <summary>Gets or sets the answer every call returns.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the number of calls.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the page of the last call.</summary>
        public AIAssistantFeature? LastFeature { get; private set; }

        /// <summary>Gets a value indicating whether the last call asked for a write.</summary>
        public bool LastRequiresWrite { get; private set; }

        /// <summary>
        /// Records the call and returns the configured answer.
        /// </summary>
        /// <param name="feature">The page of the action.</param>
        /// <param name="requiresWrite">True when the action changes data.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> CheckStaffAccessAsync(AIAssistantFeature feature, bool requiresWrite)
        {
            Calls++;
            LastFeature = feature;
            LastRequiresWrite = requiresWrite;
            return Task.FromResult(Answer);
        }
    }

    /// <summary>
    /// Helpers the controller tests share.
    /// </summary>
    public static class ActionResults
    {
        /// <summary>The status code of a result that carries one.</summary>
        /// <param name="result">The action result.</param>
        /// <returns>The HTTP status code.</returns>
        public static int? StatusOf(IActionResult result)
        {
            return result switch
            {
                IStatusCodeActionResult status => status.StatusCode,
                _ => null
            };
        }

        /// <summary>The attributes of a controller method.</summary>
        /// <typeparam name="T">The attribute type.</typeparam>
        /// <param name="controller">The controller type.</param>
        /// <param name="action">The method name.</param>
        /// <returns>The attributes found.</returns>
        public static T[] AttributesOf<T>(Type controller, string action)
            where T : Attribute
        {
            ArgumentNullException.ThrowIfNull(controller);
            return [.. controller.GetMethod(action, BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)!.GetCustomAttributes<T>()];
        }
    }
}
