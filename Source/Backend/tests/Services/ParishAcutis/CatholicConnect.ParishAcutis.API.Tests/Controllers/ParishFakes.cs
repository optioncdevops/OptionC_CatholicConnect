namespace CatholicConnect.ParishAcutis.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of IParishService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeParishService: IParishService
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

        /// <summary>Records GetParishListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetParishListAsync(ParishQueryDTO query)
        {
            return Record(nameof(GetParishListAsync), query);
        }

        /// <summary>Records GetParishByIdAsync.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetParishByIdAsync(int id)
        {
            return Record(nameof(GetParishByIdAsync), id);
        }

        /// <summary>Records GetParishOptionsAsync.</summary>
        /// <param name="dioceseId">The diocese.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetParishOptionsAsync(int? dioceseId)
        {
            return Record(nameof(GetParishOptionsAsync), dioceseId);
        }

        /// <summary>Records GetParishUsersAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetParishUsersAsync(ParishUserQueryDTO query)
        {
            return Record(nameof(GetParishUsersAsync), query);
        }

        /// <summary>Records GetParishLogoAsync.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetParishLogoAsync(int id)
        {
            return Record(nameof(GetParishLogoAsync), id);
        }

        /// <summary>Records AddParishAsync.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddParishAsync(ParishDTO input)
        {
            return Record(nameof(AddParishAsync), input);
        }

        /// <summary>Records UpdateParishAsync.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateParishAsync(ParishUpdateDTO input)
        {
            return Record(nameof(UpdateParishAsync), input);
        }

        /// <summary>Records DeleteParishAsync.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteParishAsync(int id)
        {
            return Record(nameof(DeleteParishAsync), id);
        }
    }
}
