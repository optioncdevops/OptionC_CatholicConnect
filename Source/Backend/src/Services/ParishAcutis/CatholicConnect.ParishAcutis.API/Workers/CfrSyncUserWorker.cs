namespace CatholicConnect.ParishAcutis.API.Workers
{
    /// <summary>
    /// Background worker that pushes the users added or changed in the Diocese and Parish portals to CFR (script 606): one round every minute, each in its own scope.
    /// A user added while its diocese, parish or mission is enabled in CFR reaches CFR within about a minute; a changed e-mail is pushed as a new user entry (CFR retires the old one for this product).
    /// </summary>
    public sealed class CfrSyncUserWorker(IServiceScopeFactory scopeFactory): BackgroundService
    {
        /// <summary>
        /// Runs a round of the user push every CfrSyncUserLimits.IntervalSeconds until the host stops.
        /// </summary>
        /// <param name="stoppingToken">Cancelled when the host stops.</param>
        /// <returns>A task that ends when the host stops.</returns>
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            using var timer = new PeriodicTimer(TimeSpan.FromSeconds(CfrSyncUserLimits.IntervalSeconds));
            do
            {
                using var scope = scopeFactory.CreateScope();
                var processor = scope.ServiceProvider.GetRequiredService<ICfrSyncUserProcessor>();
                _ = await processor.ProcessPendingAsync(stoppingToken);
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
    }
}
