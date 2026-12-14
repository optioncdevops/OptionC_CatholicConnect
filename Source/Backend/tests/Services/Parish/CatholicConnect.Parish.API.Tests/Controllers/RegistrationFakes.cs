namespace CatholicConnect.Parish.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of IPublicRegistrationService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakePublicRegistrationService: IPublicRegistrationService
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

        /// <summary>Records GetFormAsync.</summary>
        /// <param name="key">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetFormAsync(Guid key)
        {
            return Record(nameof(GetFormAsync), key);
        }

        /// <summary>Records SubmitFamilyAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SubmitFamilyAsync(PublicFamilyRegistrationDTO input)
        {
            return Record(nameof(SubmitFamilyAsync), input);
        }

        /// <summary>Records SubmitMemberAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SubmitMemberAsync(PublicMemberRegistrationDTO input)
        {
            return Record(nameof(SubmitMemberAsync), input);
        }
    }

    /// <summary>
    /// Hand-written fake of IRegistrationService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeRegistrationService: IRegistrationService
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

        /// <summary>Records GetRegistrationsAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetRegistrationsAsync(RegistrationQueryDTO query)
        {
            return Record(nameof(GetRegistrationsAsync), query);
        }

        /// <summary>Records GetRegistrationAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetRegistrationAsync(int id)
        {
            return Record(nameof(GetRegistrationAsync), id);
        }

        /// <summary>Records GetLinkAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetLinkAsync()
        {
            return Record(nameof(GetLinkAsync));
        }

        /// <summary>Records SearchFamiliesAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SearchFamiliesAsync(RegistrationFamilyQueryDTO query)
        {
            return Record(nameof(SearchFamiliesAsync), query);
        }

        /// <summary>Records ApproveAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ApproveAsync(RegistrationApproveDTO input)
        {
            return Record(nameof(ApproveAsync), input);
        }

        /// <summary>Records RejectAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> RejectAsync(RegistrationRejectDTO input)
        {
            return Record(nameof(RejectAsync), input);
        }

        /// <summary>Records SetLinkAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SetLinkAsync(RegistrationLinkDTO input)
        {
            return Record(nameof(SetLinkAsync), input);
        }
    }
}
