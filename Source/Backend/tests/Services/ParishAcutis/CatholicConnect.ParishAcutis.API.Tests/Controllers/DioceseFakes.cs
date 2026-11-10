namespace CatholicConnect.ParishAcutis.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of IDioceseService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeDioceseService: IDioceseService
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

        /// <summary>Records GetDioceseListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetDioceseListAsync(DioceseQueryDTO query)
        {
            return Record(nameof(GetDioceseListAsync), query);
        }

        /// <summary>Records GetDioceseByIdAsync.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetDioceseByIdAsync(int id)
        {
            return Record(nameof(GetDioceseByIdAsync), id);
        }

        /// <summary>Records GetDioceseOptionsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetDioceseOptionsAsync()
        {
            return Record(nameof(GetDioceseOptionsAsync));
        }

        /// <summary>Records GetDioceseUsersAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetDioceseUsersAsync(DioceseUserQueryDTO query)
        {
            return Record(nameof(GetDioceseUsersAsync), query);
        }

        /// <summary>Records GetDioceseLogoAsync.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetDioceseLogoAsync(int id)
        {
            return Record(nameof(GetDioceseLogoAsync), id);
        }

        /// <summary>Records AddDioceseAsync.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddDioceseAsync(DioceseDTO input)
        {
            return Record(nameof(AddDioceseAsync), input);
        }

        /// <summary>Records UpdateDioceseAsync.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateDioceseAsync(DioceseUpdateDTO input)
        {
            return Record(nameof(UpdateDioceseAsync), input);
        }

        /// <summary>Records DeleteDioceseAsync.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteDioceseAsync(int id)
        {
            return Record(nameof(DeleteDioceseAsync), id);
        }
    }
}
