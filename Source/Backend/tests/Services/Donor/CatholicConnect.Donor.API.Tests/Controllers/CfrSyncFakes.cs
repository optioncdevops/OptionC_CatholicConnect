namespace CatholicConnect.Donor.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of ICfrSyncService for the controller tests: answers every call with the configured ResultArgs and records which method was called and with what.
    /// </summary>
    public sealed class FakeCfrSyncService: ICfrSyncService
    {
        /// <summary>Gets or sets the answer returned by every ResultArgs method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the argument of the last call.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Records the call and returns the configured answer.</summary>
        /// <param name="query">The organisation.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetCfrSyncStatusAsync(CfrOrganizationDTO query)
        {
            Calls.Add(nameof(GetCfrSyncStatusAsync));
            LastArgument = query;
            return Task.FromResult(Answer);
        }

        /// <summary>Records the call and returns the configured answer.</summary>
        /// <param name="query">The organisation, paging, search and sort.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetCfrSyncListAsync(CfrSyncListQueryDTO query)
        {
            Calls.Add(nameof(GetCfrSyncListAsync));
            LastArgument = query;
            return Task.FromResult(Answer);
        }

        /// <summary>Records the call and returns the configured answer.</summary>
        /// <param name="input">The organisation and the optional users.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> RunCfrSyncAsync(CfrSyncRunDTO input)
        {
            Calls.Add(nameof(RunCfrSyncAsync));
            LastArgument = input;
            return Task.FromResult(Answer);
        }

        /// <summary>Records the call and returns the configured answer.</summary>
        /// <param name="organizationId">The user's organisation.</param>
        /// <param name="userId">The saved user.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SyncSavedUserAsync(int organizationId, int userId)
        {
            Calls.Add(nameof(SyncSavedUserAsync));
            LastArgument = (organizationId, userId);
            return Task.FromResult(Answer);
        }

        /// <summary>Records the call and returns an empty run result.</summary>
        /// <param name="input">The organisation, the optional users and the primary-only flag.</param>
        /// <returns>An empty run result.</returns>
        public Task<CfrSyncRunResult> SyncOrganizationAsync(CfrSyncPushDTO input)
        {
            Calls.Add(nameof(SyncOrganizationAsync));
            LastArgument = input;
            return Task.FromResult(new CfrSyncRunResult());
        }

        /// <summary>Records the call and returns the configured answer.</summary>
        /// <param name="input">The organisation and the switch.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateCfrEnabledAsync(CfrEnableDTO input)
        {
            Calls.Add(nameof(UpdateCfrEnabledAsync));
            LastArgument = input;
            return Task.FromResult(Answer);
        }
    }
}
