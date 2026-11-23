namespace CatholicConnect.Donor.Application.Tests.Services
{
    /// <summary>
    /// In-memory IDashboardRepository: answers the configured dashboards, records the user or organisation each call received and can throw.
    /// </summary>
    public sealed class FakeDashboardRepository: IDashboardRepository
    {
        /// <summary>Gets or sets the Donor dashboard answered.</summary>
        public DonorDashboardResult DonorDashboard { get; set; } = new();

        /// <summary>Gets or sets the Admin dashboard answered.</summary>
        public AdminDashboardResult AdminDashboard { get; set; } = new();

        /// <summary>Gets or sets the Super Admin counters answered.</summary>
        public SuperAdminDashboardResult SuperAdminDashboard { get; set; } = new();

        /// <summary>Gets or sets the notifications answered.</summary>
        public DashboardNotificationResult Notifications { get; set; } = new();

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the user or organisation id each call received, in order (none for the Super Admin counters).</summary>
        public List<int> Ids { get; } = [];

        /// <summary>Answers the configured Donor dashboard.</summary>
        /// <param name="userId">The donor.</param>
        /// <returns>The dashboard.</returns>
        public Task<DonorDashboardResult> GetDonorDashboardAsync(int userId)
        {
            Calls.Add(nameof(GetDonorDashboardAsync));
            Ids.Add(userId);
            return Throws ? throw new InvalidOperationException("Test failure.") : Task.FromResult(DonorDashboard);
        }

        /// <summary>Answers the configured Admin dashboard.</summary>
        /// <param name="organizationId">The organisation.</param>
        /// <returns>The dashboard.</returns>
        public Task<AdminDashboardResult> GetAdminDashboardAsync(int organizationId)
        {
            Calls.Add(nameof(GetAdminDashboardAsync));
            Ids.Add(organizationId);
            return Throws ? throw new InvalidOperationException("Test failure.") : Task.FromResult(AdminDashboard);
        }

        /// <summary>Answers the configured Super Admin counters.</summary>
        /// <returns>The counters.</returns>
        public Task<SuperAdminDashboardResult> GetSuperAdminDashboardAsync()
        {
            Calls.Add(nameof(GetSuperAdminDashboardAsync));
            return Throws ? throw new InvalidOperationException("Test failure.") : Task.FromResult(SuperAdminDashboard);
        }

        /// <summary>Answers the configured notifications.</summary>
        /// <param name="userId">The donor.</param>
        /// <returns>The notifications.</returns>
        public Task<DashboardNotificationResult> GetNotificationsAsync(int userId)
        {
            Calls.Add(nameof(GetNotificationsAsync));
            Ids.Add(userId);
            return Throws ? throw new InvalidOperationException("Test failure.") : Task.FromResult(Notifications);
        }
    }
}
