namespace CatholicConnect.Diocese.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of IDioceseLeadershipService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeDioceseLeadershipService: IDioceseLeadershipService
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

        /// <summary>Records GetDioceseLeadershipAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetDioceseLeadershipAsync()
        {
            return Record(nameof(GetDioceseLeadershipAsync));
        }

        /// <summary>Records AddDioceseLeadershipAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddDioceseLeadershipAsync(DioceseLeadershipDTO input)
        {
            return Record(nameof(AddDioceseLeadershipAsync), input);
        }

        /// <summary>Records UpdateDioceseLeadershipAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateDioceseLeadershipAsync(DioceseLeadershipUpdateDTO input)
        {
            return Record(nameof(UpdateDioceseLeadershipAsync), input);
        }

        /// <summary>Records DeleteDioceseLeadershipAsync.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteDioceseLeadershipAsync(int id)
        {
            return Record(nameof(DeleteDioceseLeadershipAsync), id);
        }
    }
}
