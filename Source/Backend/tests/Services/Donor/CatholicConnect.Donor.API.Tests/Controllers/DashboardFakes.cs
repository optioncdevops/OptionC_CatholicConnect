namespace CatholicConnect.Donor.API.Tests.Controllers
{
    /// <summary>
    /// Records the calls of DashboardController and answers the configured ResultArgs.
    /// </summary>
    public sealed class FakeDashboardService: RecordingFake, IDashboardService
    {
        /// <summary>Records GetDonorDashboardAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetDonorDashboardAsync()
        {
            return Record(nameof(GetDonorDashboardAsync));
        }

        /// <summary>Records GetAdminDashboardAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetAdminDashboardAsync()
        {
            return Record(nameof(GetAdminDashboardAsync));
        }

        /// <summary>Records GetSuperAdminDashboardAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetSuperAdminDashboardAsync()
        {
            return Record(nameof(GetSuperAdminDashboardAsync));
        }

        /// <summary>Records GetNotificationsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetNotificationsAsync()
        {
            return Record(nameof(GetNotificationsAsync));
        }
    }
}
