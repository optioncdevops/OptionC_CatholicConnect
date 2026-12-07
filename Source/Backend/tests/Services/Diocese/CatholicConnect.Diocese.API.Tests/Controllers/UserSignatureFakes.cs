namespace CatholicConnect.Diocese.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of IUserSignatureService (DPCommon): every method answers with the same configured ResultArgs and records its name, the scope, the
    /// account and the bound input.
    /// </summary>
    public sealed class FakeUserSignatureService: IUserSignatureService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the scope of the last call.</summary>
        public UserSignatureScope? LastScope { get; private set; }

        /// <summary>Gets the account identifier of the last call.</summary>
        public int? LastId { get; private set; }

        /// <summary>Gets the input of the last SaveSignatureAsync call.</summary>
        public UserSignatureImageDTO? LastInput { get; private set; }

        /// <summary>Records GetSignatureAsync.</summary>
        /// <param name="scope">The scope.</param>
        /// <param name="id">The account.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetSignatureAsync(UserSignatureScope scope, int id)
        {
            return Record(nameof(GetSignatureAsync), scope, id);
        }

        /// <summary>Records SaveSignatureAsync and its input.</summary>
        /// <param name="scope">The scope.</param>
        /// <param name="id">The account.</param>
        /// <param name="input">The upload.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveSignatureAsync(UserSignatureScope scope, int id, UserSignatureImageDTO input)
        {
            LastInput = input;
            return Record(nameof(SaveSignatureAsync), scope, id);
        }

        /// <summary>Records DeleteSignatureAsync.</summary>
        /// <param name="scope">The scope.</param>
        /// <param name="id">The account.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteSignatureAsync(UserSignatureScope scope, int id)
        {
            return Record(nameof(DeleteSignatureAsync), scope, id);
        }

        /// <summary>Records a call and returns the configured answer.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="scope">The scope.</param>
        /// <param name="id">The account.</param>
        /// <returns>The configured answer.</returns>
        private Task<ResultArgs> Record(string name, UserSignatureScope scope, int id)
        {
            Calls.Add(name);
            LastScope = scope;
            LastId = id;
            return Task.FromResult(Answer);
        }
    }
}
