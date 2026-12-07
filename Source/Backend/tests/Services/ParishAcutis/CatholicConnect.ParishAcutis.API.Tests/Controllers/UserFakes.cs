namespace CatholicConnect.ParishAcutis.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of IUserService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeUserService: IUserService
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
        public Task<ResultArgs> Record(string name, object? argument = null)
        {
            Calls.Add(name);
            LastArgument = argument;
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetUserListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetUserListAsync(UserQueryDTO query)
        {
            return Record(nameof(GetUserListAsync), query);
        }

        /// <summary>Records GetUserByIdAsync.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetUserByIdAsync(int id)
        {
            return Record(nameof(GetUserByIdAsync), id);
        }

        /// <summary>Records GetRoleListAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetRoleListAsync()
        {
            return Record(nameof(GetRoleListAsync));
        }

        /// <summary>Records GetUserPhotoAsync.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetUserPhotoAsync(int id)
        {
            return Record(nameof(GetUserPhotoAsync), id);
        }

        /// <summary>Records AddUserAsync.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddUserAsync(UserDTO input)
        {
            return Record(nameof(AddUserAsync), input);
        }

        /// <summary>Records UpdateUserAsync.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateUserAsync(UserUpdateDTO input)
        {
            return Record(nameof(UpdateUserAsync), input);
        }

        /// <summary>Records UpdateUserStatusAsync.</summary>
        /// <param name="input">The status change.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateUserStatusAsync(UserStatusDTO input)
        {
            return Record(nameof(UpdateUserStatusAsync), input);
        }

        /// <summary>Records ResetUserPasswordAsync.</summary>
        /// <param name="input">The new password.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ResetUserPasswordAsync(UserPasswordDTO input)
        {
            return Record(nameof(ResetUserPasswordAsync), input);
        }

        /// <summary>Records DeleteUserAsync.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteUserAsync(int id)
        {
            return Record(nameof(DeleteUserAsync), id);
        }
    }

    /// <summary>
    /// Hand-written fake of ILookupService.
    /// </summary>
    public sealed class FakeLookupService: ILookupService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the country received by the last GetStateListAsync call.</summary>
        public int ReceivedCountryId { get; private set; }

        /// <summary>Records GetCountryListAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetCountryListAsync()
        {
            Calls.Add(nameof(GetCountryListAsync));
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetStateListAsync.</summary>
        /// <param name="countryId">The country.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetStateListAsync(int countryId)
        {
            Calls.Add(nameof(GetStateListAsync));
            ReceivedCountryId = countryId;
            return Task.FromResult(Answer);
        }
    }
}
