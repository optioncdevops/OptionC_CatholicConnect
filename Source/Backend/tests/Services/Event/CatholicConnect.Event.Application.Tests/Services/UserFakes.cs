namespace CatholicConnect.Event.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of IUserRepository: answers with the values a test sets and records what it was asked.
    /// </summary>
    public sealed class FakeUserRepository: IUserRepository
    {
        /// <summary>Gets or sets the page answered by GetUserListAsync.</summary>
        public PagedResult<UserResult> Users { get; set; } = new();

        /// <summary>Gets or sets the user answered by GetUserByIdAsync (null: not staff of the organisation).</summary>
        public UserResult? User { get; set; } = new() { UserId = 4 };

        /// <summary>Gets or sets the outcome answered by the write methods.</summary>
        public ContentSaveResult Outcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> CallNames { get; } = [];

        /// <summary>Gets the last query or body received.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Gets the last user identifier received.</summary>
        public int ReceivedId { get; private set; }

        /// <summary>Records the query and returns the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<UserResult>> GetUserListAsync(UserQueryDTO query)
        {
            CallNames.Add(nameof(GetUserListAsync));
            ReceivedArgument = query;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Users);
        }

        /// <summary>Records the identifier and returns the configured user.</summary>
        /// <param name="id">The user identifier.</param>
        /// <returns>The configured user.</returns>
        public Task<UserResult?> GetUserByIdAsync(int id)
        {
            CallNames.Add(nameof(GetUserByIdAsync));
            ReceivedId = id;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(User);
        }

        /// <summary>Records the body and returns the configured outcome.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ContentSaveResult> AddUserAsync(UserDTO input)
        {
            CallNames.Add(nameof(AddUserAsync));
            ReceivedArgument = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the identifier and body and returns the configured outcome.</summary>
        /// <param name="id">The user identifier.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ContentSaveResult> UpdateUserAsync(int id, UserBaseDTO input)
        {
            CallNames.Add(nameof(UpdateUserAsync));
            ReceivedId = id;
            ReceivedArgument = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the identifier and body and returns the configured outcome.</summary>
        /// <param name="id">The user identifier.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ContentSaveResult> SetUserPasswordAsync(int id, UserPasswordDTO input)
        {
            CallNames.Add(nameof(SetUserPasswordAsync));
            ReceivedId = id;
            ReceivedArgument = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the identifier and returns the configured outcome.</summary>
        /// <param name="id">The user identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ContentSaveResult> DeleteUserAsync(int id)
        {
            CallNames.Add(nameof(DeleteUserAsync));
            ReceivedId = id;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }
    }
}
