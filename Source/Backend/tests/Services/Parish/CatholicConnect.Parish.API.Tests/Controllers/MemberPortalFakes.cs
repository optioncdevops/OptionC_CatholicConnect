namespace CatholicConnect.Parish.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of IFamilyProfileService: answers with the configured ResultArgs and records the calls.
    /// </summary>
    public sealed class FakeFamilyProfileService: IFamilyProfileService
    {
        /// <summary>Gets or sets the answer.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Records GetOwnFamilyAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetOwnFamilyAsync()
        {
            Calls.Add(nameof(GetOwnFamilyAsync));
            return Task.FromResult(Answer);
        }
    }

    /// <summary>
    /// Hand-written fake of ISacramentalRecordService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeSacramentalRecordService: ISacramentalRecordService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Records GetViewableMembersAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetViewableMembersAsync()
        {
            Calls.Add(nameof(GetViewableMembersAsync));
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetRecordsAsync.</summary>
        /// <param name="query">The member filter.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetRecordsAsync(SacramentalRecordQueryDTO query)
        {
            Calls.Add(nameof(GetRecordsAsync));
            LastArgument = query;
            return Task.FromResult(Answer);
        }
    }
}
