namespace CatholicConnect.Event.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of IRoleService: every method answers with the same configured ResultArgs and records its name and arguments.
    /// </summary>
    public sealed class FakeRoleService: FakeTicketingService, IRoleService
    {
        /// <summary>Records GetRoleListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetRoleListAsync(RoleQueryDTO query)
        {
            LastArgument = query;
            return Record(nameof(GetRoleListAsync), 0, 0);
        }

        /// <summary>Records GetRoleByIdAsync.</summary>
        /// <param name="id">The role identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetRoleByIdAsync(int id)
        {
            return Record(nameof(GetRoleByIdAsync), 0, id);
        }

        /// <summary>Records GetRoleOptionsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetRoleOptionsAsync()
        {
            return Record(nameof(GetRoleOptionsAsync), 0, 0);
        }

        /// <summary>Records AddRoleAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddRoleAsync(RoleDTO input)
        {
            LastArgument = input;
            return Record(nameof(AddRoleAsync), 0, 0);
        }

        /// <summary>Records UpdateRoleAsync.</summary>
        /// <param name="id">The role identifier.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateRoleAsync(int id, RoleDTO input)
        {
            LastArgument = input;
            return Record(nameof(UpdateRoleAsync), 0, id);
        }

        /// <summary>Records DeleteRoleAsync.</summary>
        /// <param name="id">The role identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteRoleAsync(int id)
        {
            return Record(nameof(DeleteRoleAsync), 0, id);
        }
    }
}
