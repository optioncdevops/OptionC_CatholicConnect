namespace CatholicConnect.Event.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of IUserService: every method answers with the same configured ResultArgs and records its name and arguments.
    /// </summary>
    public sealed class FakeUserService: FakeTicketingService, IUserService
    {
        /// <summary>Records GetUserListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetUserListAsync(UserQueryDTO query)
        {
            LastArgument = query;
            return Record(nameof(GetUserListAsync), 0, 0);
        }

        /// <summary>Records GetUserByIdAsync.</summary>
        /// <param name="id">The user identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetUserByIdAsync(int id)
        {
            return Record(nameof(GetUserByIdAsync), 0, id);
        }

        /// <summary>Records AddUserAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddUserAsync(UserDTO input)
        {
            LastArgument = input;
            return Record(nameof(AddUserAsync), 0, 0);
        }

        /// <summary>Records UpdateUserAsync.</summary>
        /// <param name="id">The user identifier.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateUserAsync(int id, UserBaseDTO input)
        {
            LastArgument = input;
            return Record(nameof(UpdateUserAsync), 0, id);
        }

        /// <summary>Records SetUserPasswordAsync.</summary>
        /// <param name="id">The user identifier.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SetUserPasswordAsync(int id, UserPasswordDTO input)
        {
            LastArgument = input;
            return Record(nameof(SetUserPasswordAsync), 0, id);
        }

        /// <summary>Records DeleteUserAsync.</summary>
        /// <param name="id">The user identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteUserAsync(int id)
        {
            return Record(nameof(DeleteUserAsync), 0, id);
        }
    }
}
