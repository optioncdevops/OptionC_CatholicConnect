namespace CatholicConnect.ParishAcutis.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of ISeminaryService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeSeminaryService: ISeminaryService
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

        /// <summary>Records GetSeminaryListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetSeminaryListAsync(AcutisSeminaryQueryDTO query)
        {
            return Record(nameof(GetSeminaryListAsync), query);
        }

        /// <summary>Records GetSeminaryByIdAsync.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetSeminaryByIdAsync(int id)
        {
            return Record(nameof(GetSeminaryByIdAsync), id);
        }

        /// <summary>Records GetSeminaryOptionsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetSeminaryOptionsAsync()
        {
            return Record(nameof(GetSeminaryOptionsAsync), null);
        }

        /// <summary>Records AddSeminaryAsync.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddSeminaryAsync(AcutisSeminaryDTO input)
        {
            return Record(nameof(AddSeminaryAsync), input);
        }

        /// <summary>Records UpdateSeminaryAsync.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateSeminaryAsync(AcutisSeminaryUpdateDTO input)
        {
            return Record(nameof(UpdateSeminaryAsync), input);
        }

        /// <summary>Records SetSeminaryStatusAsync.</summary>
        /// <param name="input">The status change.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SetSeminaryStatusAsync(AcutisSeminaryStatusDTO input)
        {
            return Record(nameof(SetSeminaryStatusAsync), input);
        }

        /// <summary>Records TransferSeminaryOwnershipAsync.</summary>
        /// <param name="input">The transfer.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> TransferSeminaryOwnershipAsync(AcutisSeminaryTransferDTO input)
        {
            return Record(nameof(TransferSeminaryOwnershipAsync), input);
        }
    }
}
