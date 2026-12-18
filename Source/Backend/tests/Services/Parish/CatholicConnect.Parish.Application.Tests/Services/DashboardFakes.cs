namespace CatholicConnect.Parish.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of IDashboardRepository: answers with the configured dashboard and counts its calls.
    /// </summary>
    public sealed class FakeDashboardRepository: IDashboardRepository
    {
        /// <summary>Gets or sets the dashboard answered by GetAsync, or null when the parish is gone.</summary>
        public DashboardResult? Dashboard { get; set; } = new()
        {
            Parish = new DashboardParishResult { ParishName = "Saint Mary", Patron = "Saint Mary", StartedOn = new DateTime(1950, 1, 1), EstablishedOn = new DateTime(1955, 1, 1) },
            Tiles = [new DashboardTileResult { FeatureId = 5, Total = 12 }]
        };

        /// <summary>Gets or sets a value indicating whether the call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls.</summary>
        public int Calls { get; private set; }

        /// <summary>Counts the call and returns the configured dashboard.</summary>
        /// <returns>The configured dashboard.</returns>
        public Task<DashboardResult?> GetAsync()
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Dashboard);
        }

        /// <summary>Gets or sets the time zone answered by GetTimeZoneIdAsync, or null when the diocese has none.</summary>
        public string? TimeZoneId { get; set; }

        /// <summary>Counts the call and returns the configured time zone.</summary>
        /// <returns>The configured time zone.</returns>
        public Task<string?> GetTimeZoneIdAsync()
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(TimeZoneId);
        }
    }
}
