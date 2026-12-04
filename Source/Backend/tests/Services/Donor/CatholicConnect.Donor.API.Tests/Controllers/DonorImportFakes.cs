namespace CatholicConnect.Donor.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of IDonorImportService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeDonorImportService: IDonorImportService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Records GetTemplateAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetTemplateAsync()
        {
            Calls.Add(nameof(GetTemplateAsync));
            return Task.FromResult(Answer);
        }

        /// <summary>Records ValidateAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ValidateAsync(DonorImportFileDTO input)
        {
            return Record(nameof(ValidateAsync), input);
        }

        /// <summary>Records CommitAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> CommitAsync(DonorImportCommitDTO input)
        {
            return Record(nameof(CommitAsync), input);
        }

        /// <summary>Records GetRevertListAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetRevertListAsync(DonorImportQueryDTO query)
        {
            return Record(nameof(GetRevertListAsync), query);
        }

        /// <summary>Records RevertAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> RevertAsync()
        {
            return Record(nameof(RevertAsync));
        }

        /// <summary>Records a call and returns the configured answer.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="argument">The argument received.</param>
        /// <returns>The configured answer.</returns>
        private Task<ResultArgs> Record(string name, object? argument = null)
        {
            Calls.Add(name);
            LastArgument = argument;
            return Task.FromResult(Answer);
        }
    }
}
