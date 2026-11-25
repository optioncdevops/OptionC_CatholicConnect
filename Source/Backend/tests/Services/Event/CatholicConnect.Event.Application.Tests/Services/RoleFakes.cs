namespace CatholicConnect.Event.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of IRoleRepository: answers with the values a test sets and records what it was asked.
    /// </summary>
    public sealed class FakeRoleRepository: IRoleRepository
    {
        /// <summary>Gets or sets the page answered by GetRoleListAsync.</summary>
        public PagedResult<OrganizationRoleResult> Roles { get; set; } = new();

        /// <summary>Gets or sets the role answered by GetRoleByIdAsync (null: not a role of the organisation).</summary>
        public OrganizationRoleResult? Role { get; set; } = new() { RoleId = 1001, RoleName = "Coordinator" };

        /// <summary>Gets or sets the options answered by GetRoleOptionsAsync.</summary>
        public List<RoleOptionResult> Options { get; set; } = [new() { RoleId = 2, RoleName = "Event Manager" }];

        /// <summary>Gets or sets the outcome answered by the write methods.</summary>
        public ContentSaveResult Outcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> CallNames { get; } = [];

        /// <summary>Gets the last query or body received.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Gets the last role identifier received.</summary>
        public int ReceivedId { get; private set; }

        /// <summary>Records the query and returns the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<OrganizationRoleResult>> GetRoleListAsync(RoleQueryDTO query)
        {
            CallNames.Add(nameof(GetRoleListAsync));
            ReceivedArgument = query;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Roles);
        }

        /// <summary>Records the identifier and returns the configured role.</summary>
        /// <param name="id">The role identifier.</param>
        /// <returns>The configured role.</returns>
        public Task<OrganizationRoleResult?> GetRoleByIdAsync(int id)
        {
            CallNames.Add(nameof(GetRoleByIdAsync));
            ReceivedId = id;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Role);
        }

        /// <summary>Records the call and returns the configured options.</summary>
        /// <returns>The configured options.</returns>
        public Task<List<RoleOptionResult>> GetRoleOptionsAsync()
        {
            CallNames.Add(nameof(GetRoleOptionsAsync));
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Options);
        }

        /// <summary>Records the body and returns the configured outcome.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ContentSaveResult> AddRoleAsync(RoleDTO input)
        {
            CallNames.Add(nameof(AddRoleAsync));
            ReceivedArgument = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the identifier and body and returns the configured outcome.</summary>
        /// <param name="id">The role identifier.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ContentSaveResult> UpdateRoleAsync(int id, RoleDTO input)
        {
            CallNames.Add(nameof(UpdateRoleAsync));
            ReceivedId = id;
            ReceivedArgument = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the identifier and returns the configured outcome.</summary>
        /// <param name="id">The role identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ContentSaveResult> DeleteRoleAsync(int id)
        {
            CallNames.Add(nameof(DeleteRoleAsync));
            ReceivedId = id;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }
    }
}
