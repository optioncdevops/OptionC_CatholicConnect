namespace CatholicConnect.Diocese.API.Tests.Controllers
{
    /// <summary>
    /// A service double for the four ministry controllers: records the name of the call, the kind and the argument, and answers a preset ResultArgs.
    /// </summary>
    public sealed class FakeMinistryService: IMinistryService
    {
        /// <summary>Gets or sets the answer every call returns.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the calls, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the kind of the last call.</summary>
        public MinistryKind? LastKind { get; private set; }

        /// <summary>Gets the argument of the last call.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>
        /// Records a call and returns the preset answer.
        /// </summary>
        /// <param name="name">The name of the called method.</param>
        /// <param name="kind">The kind the controller passed.</param>
        /// <param name="argument">The argument the controller passed.</param>
        /// <returns>The preset answer.</returns>
        public Task<ResultArgs> Record(string name, MinistryKind kind, object? argument)
        {
            Calls.Add(name);
            LastKind = kind;
            LastArgument = argument;
            return Task.FromResult(Answer);
        }

        /// <summary>Records the list call.</summary>
        /// <param name="kind">The kind of body.</param>
        /// <param name="query">The query.</param>
        /// <returns>The preset answer.</returns>
        public Task<ResultArgs> GetMinistryListAsync(MinistryKind kind, MinistryQueryDTO query)
        {
            return Record(nameof(GetMinistryListAsync), kind, query);
        }

        /// <summary>Records the "Ministries" page call (no kind: the call is for every kind).</summary>
        /// <param name="query">The query.</param>
        /// <returns>The preset answer.</returns>
        public Task<ResultArgs> GetAllMinistryListAsync(MinistryOverviewQueryDTO query)
        {
            Calls.Add(nameof(GetAllMinistryListAsync));
            LastArgument = query;
            return Task.FromResult(Answer);
        }

        /// <summary>Records the get call.</summary>
        /// <param name="kind">The kind of body.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>The preset answer.</returns>
        public Task<ResultArgs> GetMinistryByIdAsync(MinistryKind kind, int id)
        {
            return Record(nameof(GetMinistryByIdAsync), kind, id);
        }

        /// <summary>Records the options call.</summary>
        /// <param name="kind">The kind of body.</param>
        /// <param name="query">The query.</param>
        /// <returns>The preset answer.</returns>
        public Task<ResultArgs> GetMinistryOptionsAsync(MinistryKind kind, MinistryPersonQueryDTO query)
        {
            return Record(nameof(GetMinistryOptionsAsync), kind, query);
        }

        /// <summary>Records the add call.</summary>
        /// <param name="kind">The kind of body.</param>
        /// <param name="input">The body.</param>
        /// <returns>The preset answer.</returns>
        public Task<ResultArgs> AddMinistryAsync(MinistryKind kind, MinistryDTO input)
        {
            return Record(nameof(AddMinistryAsync), kind, input);
        }

        /// <summary>Records the update call.</summary>
        /// <param name="kind">The kind of body.</param>
        /// <param name="input">The body.</param>
        /// <returns>The preset answer.</returns>
        public Task<ResultArgs> UpdateMinistryAsync(MinistryKind kind, MinistryUpdateDTO input)
        {
            return Record(nameof(UpdateMinistryAsync), kind, input);
        }

        /// <summary>Records the delete call.</summary>
        /// <param name="kind">The kind of body.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>The preset answer.</returns>
        public Task<ResultArgs> DeleteMinistryAsync(MinistryKind kind, int id)
        {
            return Record(nameof(DeleteMinistryAsync), kind, id);
        }
    }

    /// <summary>
    /// A service double for the association process controller: records the name of the call and the argument and answers a preset ResultArgs.
    /// </summary>
    public sealed class FakeAssociationProcessService: IAssociationProcessService
    {
        /// <summary>Gets or sets the answer every call returns.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the calls, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the arguments of the last call.</summary>
        public object?[] LastArguments { get; private set; } = [];

        /// <summary>
        /// Records a call and returns the preset answer.
        /// </summary>
        /// <param name="name">The name of the called method.</param>
        /// <param name="arguments">The arguments the controller passed.</param>
        /// <returns>The preset answer.</returns>
        public Task<ResultArgs> Record(string name, params object?[] arguments)
        {
            Calls.Add(name);
            LastArguments = arguments;
            return Task.FromResult(Answer);
        }

        /// <summary>Records the list call.</summary>
        /// <param name="associationId">The association.</param>
        /// <returns>The preset answer.</returns>
        public Task<ResultArgs> GetProcessesAsync(int associationId)
        {
            return Record(nameof(GetProcessesAsync), associationId);
        }

        /// <summary>Records the add call.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The preset answer.</returns>
        public Task<ResultArgs> AddProcessAsync(AssociationProcessDTO input)
        {
            return Record(nameof(AddProcessAsync), input);
        }

        /// <summary>Records the update call.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The preset answer.</returns>
        public Task<ResultArgs> UpdateProcessAsync(AssociationProcessUpdateDTO input)
        {
            return Record(nameof(UpdateProcessAsync), input);
        }

        /// <summary>Records the activate call.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The preset answer.</returns>
        public Task<ResultArgs> ActivateProcessAsync(AssociationProcessSwitchDTO input)
        {
            return Record(nameof(ActivateProcessAsync), input);
        }

        /// <summary>Records the deactivate call.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The preset answer.</returns>
        public Task<ResultArgs> DeactivateProcessAsync(AssociationProcessSwitchDTO input)
        {
            return Record(nameof(DeactivateProcessAsync), input);
        }

        /// <summary>Records the delete call.</summary>
        /// <param name="associationId">The association.</param>
        /// <param name="id">The process.</param>
        /// <returns>The preset answer.</returns>
        public Task<ResultArgs> DeleteProcessAsync(int associationId, int id)
        {
            return Record(nameof(DeleteProcessAsync), associationId, id);
        }
    }
}
