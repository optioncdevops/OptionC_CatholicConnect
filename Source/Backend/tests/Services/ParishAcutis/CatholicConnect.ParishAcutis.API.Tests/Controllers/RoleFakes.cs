namespace CatholicConnect.ParishAcutis.API.Tests.Controllers
{
    /// <summary>
    /// A fake IRoleService for the controller tests: it records the call and the argument and answers with a configured ResultArgs.
    /// </summary>
    public sealed class FakeRoleService: IRoleService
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
        public Task<ResultArgs> Record(string name, object? argument = null)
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
        public Task<ResultArgs> GetRoleListAsync(RoleQueryDTO query)
        {
            return Record(nameof(GetRoleListAsync), query);
        }

        /// <summary>
        /// Records a read call.
        /// </summary>
        /// <param name="key">The key.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetRoleByIdAsync(RoleKeyDTO key)
        {
            return Record(nameof(GetRoleByIdAsync), key);
        }

        /// <summary>
        /// Records an add call.
        /// </summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddRoleAsync(RoleDTO input)
        {
            return Record(nameof(AddRoleAsync), input);
        }

        /// <summary>
        /// Records an update call.
        /// </summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateRoleAsync(RoleUpdateDTO input)
        {
            return Record(nameof(UpdateRoleAsync), input);
        }

        /// <summary>
        /// Records a delete call.
        /// </summary>
        /// <param name="key">The key.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteRoleAsync(RoleKeyDTO key)
        {
            return Record(nameof(DeleteRoleAsync), key);
        }
    }
}
