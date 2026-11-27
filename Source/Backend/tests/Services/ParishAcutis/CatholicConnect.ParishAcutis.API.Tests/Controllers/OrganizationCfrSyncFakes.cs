namespace CatholicConnect.ParishAcutis.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of the EDCommon ICfrSyncService used by OrganizationCfrSyncController: every method answers the configured ResultArgs and records its name and
    /// argument; the two methods the controller never calls throw.
    /// </summary>
    public sealed class FakeEventDonorCfrSyncService: EdICfrSyncService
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

        /// <summary>Records GetCfrSyncStatusAsync.</summary>
        /// <param name="query">The organisation.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetCfrSyncStatusAsync(EdCfrOrganizationDTO query)
        {
            return Record(nameof(GetCfrSyncStatusAsync), query);
        }

        /// <summary>Records GetCfrSyncListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetCfrSyncListAsync(EdCfrSyncListQueryDTO query)
        {
            return Record(nameof(GetCfrSyncListAsync), query);
        }

        /// <summary>Records RunCfrSyncAsync.</summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> RunCfrSyncAsync(EdCfrSyncRunDTO input)
        {
            return Record(nameof(RunCfrSyncAsync), input);
        }

        /// <summary>Not used by the controller.</summary>
        /// <param name="organizationId">The organisation.</param>
        /// <param name="userId">The user.</param>
        /// <returns>Never returns.</returns>
        public Task<ResultArgs> SyncSavedUserAsync(int organizationId, int userId)
        {
            throw new NotSupportedException();
        }

        /// <summary>Not used by the controller.</summary>
        /// <param name="input">The input.</param>
        /// <returns>Never returns.</returns>
        public Task<EdCfrSyncRunResult> SyncOrganizationAsync(EdCfrSyncPushDTO input)
        {
            throw new NotSupportedException();
        }

        /// <summary>Records UpdateCfrEnabledAsync.</summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateCfrEnabledAsync(EdCfrEnableDTO input)
        {
            return Record(nameof(UpdateCfrEnabledAsync), input);
        }
    }
}
