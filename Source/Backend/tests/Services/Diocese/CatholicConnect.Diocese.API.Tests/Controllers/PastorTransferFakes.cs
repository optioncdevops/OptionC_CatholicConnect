namespace CatholicConnect.Diocese.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of IPastorTransferService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakePastorTransferService: IPastorTransferService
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

        /// <summary>Records GetPastorListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetPastorListAsync(PastorTransferQueryDTO query)
        {
            return Record(nameof(GetPastorListAsync), query);
        }

        /// <summary>Records GetParishListAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetParishListAsync()
        {
            return Record(nameof(GetParishListAsync));
        }

        /// <summary>Records GetClusterListAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetClusterListAsync()
        {
            return Record(nameof(GetClusterListAsync));
        }

        /// <summary>Records TransferPastorsAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> TransferPastorsAsync(PastorTransferDTO input)
        {
            return Record(nameof(TransferPastorsAsync), input);
        }
    }
}
