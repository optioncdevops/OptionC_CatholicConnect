namespace CatholicConnect.ParishAcutis.Application.Tests.Services
{
    /// <summary>
    /// A fake IRoleRepository for the service tests: configured answers, an optional exception, a call counter and the last argument.
    /// </summary>
    public sealed class FakeRoleRepository: IRoleRepository
    {
        /// <summary>Gets or sets the page the list returns.</summary>
        public PagedResult<RoleItemResult> Page { get; set; } = new();

        /// <summary>Gets or sets the role the read returns.</summary>
        public RoleItemResult? Row { get; set; }

        /// <summary>Gets or sets the outcome the add, update and delete return.</summary>
        public RoleSaveResult Outcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the argument of the last call.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>
        /// Returns the configured page.
        /// </summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<RoleItemResult>> GetRoleListAsync(RoleQueryDTO query)
        {
            Calls++;
            ReceivedArgument = query;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Page);
        }

        /// <summary>
        /// Returns the configured role.
        /// </summary>
        /// <param name="key">The key.</param>
        /// <returns>The configured role.</returns>
        public Task<RoleItemResult?> GetRoleByIdAsync(RoleKeyDTO key)
        {
            Calls++;
            ReceivedArgument = key;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Row);
        }

        /// <summary>
        /// Returns the configured outcome.
        /// </summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured outcome.</returns>
        public Task<RoleSaveResult> AddRoleAsync(RoleDTO input)
        {
            Calls++;
            ReceivedArgument = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>
        /// Returns the configured outcome.
        /// </summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured outcome.</returns>
        public Task<RoleSaveResult> UpdateRoleAsync(RoleUpdateDTO input)
        {
            Calls++;
            ReceivedArgument = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>
        /// Returns the configured outcome.
        /// </summary>
        /// <param name="key">The key.</param>
        /// <returns>The configured outcome.</returns>
        public Task<RoleSaveResult> DeleteRoleAsync(RoleKeyDTO key)
        {
            Calls++;
            ReceivedArgument = key;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }
    }
}
