namespace CatholicConnect.Donor.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of ICfrSyncService for the services that send a saved user to CFR: records the saved users it was given and never throws.
    /// </summary>
    public sealed class FakeCfrSyncService: ICfrSyncService
    {
        /// <summary>Gets the (organisation, user) pairs SyncSavedUserAsync was called with.</summary>
        public List<(int OrganizationId, int UserId)> SavedUsers { get; } = [];

        /// <summary>Records the saved user and answers an empty result.</summary>
        /// <param name="organizationId">The user's organisation.</param>
        /// <param name="userId">The saved user.</param>
        /// <returns>An empty ResultArgs.</returns>
        public Task<ResultArgs> SyncSavedUserAsync(int organizationId, int userId)
        {
            SavedUsers.Add((organizationId, userId));
            return Task.FromResult(new ResultArgs());
        }

        /// <summary>Not used by the services under test.</summary>
        /// <param name="query">The organisation.</param>
        /// <returns>An empty ResultArgs.</returns>
        public Task<ResultArgs> GetCfrSyncStatusAsync(CfrOrganizationDTO query)
        {
            return Task.FromResult(new ResultArgs());
        }

        /// <summary>Not used by the services under test.</summary>
        /// <param name="query">The organisation, paging, search and sort.</param>
        /// <returns>An empty ResultArgs.</returns>
        public Task<ResultArgs> GetCfrSyncListAsync(CfrSyncListQueryDTO query)
        {
            return Task.FromResult(new ResultArgs());
        }

        /// <summary>Not used by the services under test.</summary>
        /// <param name="input">The organisation and the optional users.</param>
        /// <returns>An empty ResultArgs.</returns>
        public Task<ResultArgs> RunCfrSyncAsync(CfrSyncRunDTO input)
        {
            return Task.FromResult(new ResultArgs());
        }

        /// <summary>Not used by the services under test.</summary>
        /// <param name="input">The organisation, the optional users and the primary-only flag.</param>
        /// <returns>An empty run result.</returns>
        public Task<CfrSyncRunResult> SyncOrganizationAsync(CfrSyncPushDTO input)
        {
            return Task.FromResult(new CfrSyncRunResult());
        }

        /// <summary>Not used by the services under test.</summary>
        /// <param name="input">The organisation and the switch.</param>
        /// <returns>An empty ResultArgs.</returns>
        public Task<ResultArgs> UpdateCfrEnabledAsync(CfrEnableDTO input)
        {
            return Task.FromResult(new ResultArgs());
        }
    }
}
