namespace CatholicConnect.Diocese.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of IPriestService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakePriestService: IPriestService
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

        /// <summary>Records GetPriestListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetPriestListAsync(PriestQueryDTO query)
        {
            return Record(nameof(GetPriestListAsync), query);
        }

        /// <summary>Records GetPriestByIdAsync.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetPriestByIdAsync(int id)
        {
            return Record(nameof(GetPriestByIdAsync), id);
        }

        /// <summary>Records GetPriestOptionsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetPriestOptionsAsync()
        {
            return Record(nameof(GetPriestOptionsAsync));
        }

        /// <summary>Records GetPhotoAsync.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetPhotoAsync(int id)
        {
            return Record(nameof(GetPhotoAsync), id);
        }

        /// <summary>Records GetSignatureAsync.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetSignatureAsync(int id)
        {
            return Record(nameof(GetSignatureAsync), id);
        }

        /// <summary>Records AddPriestAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddPriestAsync(PriestDTO input)
        {
            return Record(nameof(AddPriestAsync), input);
        }

        /// <summary>Records UpdatePriestAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdatePriestAsync(PriestUpdateDTO input)
        {
            return Record(nameof(UpdatePriestAsync), input);
        }

        /// <summary>Records SavePhotoAsync.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SavePhotoAsync(PriestPhotoDTO input)
        {
            return Record(nameof(SavePhotoAsync), input);
        }

        /// <summary>Records SaveSignatureAsync.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveSignatureAsync(PriestSignatureDTO input)
        {
            return Record(nameof(SaveSignatureAsync), input);
        }

        /// <summary>Records DeletePriestAsync.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeletePriestAsync(int id)
        {
            return Record(nameof(DeletePriestAsync), id);
        }

        /// <summary>Records DeletePhotoAsync.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeletePhotoAsync(int id)
        {
            return Record(nameof(DeletePhotoAsync), id);
        }

        /// <summary>Records DeleteSignatureAsync.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteSignatureAsync(int id)
        {
            return Record(nameof(DeleteSignatureAsync), id);
        }
    }
}
