namespace CatholicConnect.Diocese.API.Legacy
{
    /// <summary>
    /// The background worker of the legacy sync (owner decision O18): every LegacyDioceseApi:QueueIntervalSeconds it lets ILegacySyncProcessor handle the due
    /// rows of dbo.LegacySyncQueue (the saves of the ParishAcutis, Diocese and Parish portals copied to the legacy OptionC database, failures retried), and
    /// every LegacyDioceseApi:RemovedUsersSweepMinutes (and once at start) it sweeps the legacy logins of removed accounts. Runs only in the Diocese API; two
    /// instances never take the same queue row (the claim uses UPDLOCK and READPAST). The processor never throws, so a failing round never stops the host;
    /// each round gets its own dependency injection scope.
    /// </summary>
    public sealed class LegacySyncWorker(IServiceScopeFactory scopeFactory, IOptions<LegacyDioceseApiSetting> options): BackgroundService
    {
        /// <summary>
        /// Runs the rounds until the host stops.
        /// </summary>
        /// <param name="stoppingToken">Signalled when the host stops.</param>
        /// <returns>A task that ends when the host stops.</returns>
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var setting = options.Value;
            var nextSweep = DateTime.UtcNow;
            using var timer = new PeriodicTimer(TimeSpan.FromSeconds(setting.QueueIntervalSeconds));
            do
            {
                using var scope = scopeFactory.CreateScope();
                var processor = scope.ServiceProvider.GetRequiredService<ILegacySyncProcessor>();
                _ = await processor.ProcessDueAsync();
                if (DateTime.UtcNow >= nextSweep)
                {
                    _ = await processor.SweepRemovedUsersAsync();
                    nextSweep = DateTime.UtcNow.AddMinutes(setting.RemovedUsersSweepMinutes);
                }
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
    }
}
