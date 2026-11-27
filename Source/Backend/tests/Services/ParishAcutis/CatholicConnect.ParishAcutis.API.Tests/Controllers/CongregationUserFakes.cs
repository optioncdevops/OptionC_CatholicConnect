namespace CatholicConnect.ParishAcutis.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of ICongregationUserService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeCongregationUserService: ICongregationUserService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Records a call and returns the configured answer.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="argument">The argument received.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> Record(string name, object? argument)
        {
            Calls.Add(name);
            LastArgument = argument;
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetUserListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetUserListAsync(CongregationUserQueryDTO query)
        {
            return Record(nameof(GetUserListAsync), query);
        }

        /// <summary>Records AddUserAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddUserAsync(CongregationUserDTO input)
        {
            return Record(nameof(AddUserAsync), input);
        }

        /// <summary>Records UpdateUserAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateUserAsync(CongregationUserUpdateDTO input)
        {
            return Record(nameof(UpdateUserAsync), input);
        }

        /// <summary>Records DeactivateUserAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeactivateUserAsync(CongregationUserKeyDTO input)
        {
            return Record(nameof(DeactivateUserAsync), input);
        }

        /// <summary>Records ResetUserPasswordAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ResetUserPasswordAsync(CongregationUserPasswordDTO input)
        {
            return Record(nameof(ResetUserPasswordAsync), input);
        }
    }
}
