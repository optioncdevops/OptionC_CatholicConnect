namespace CatholicConnect.ParishAcutis.API.Workers
{
    /// <summary>
    /// The background worker of the CFR sync: every CfrSyncQueueLimits.IntervalSeconds it lets ICfrSyncQueueProcessor handle the due rows of ParishAcutis.CfrSyncQueue (the parishes saved
    /// in Acutis, with their missions and users, pushed to CFR; failures retried later). Runs only in the ParishAcutis API; two instances never take the same queue row (the claim uses
    /// UPDLOCK and READPAST). The processor never throws, so a failing round never stops the host; each round gets its own dependency injection scope.
    /// </summary>
    public sealed class CfrSyncQueueWorker(IServiceScopeFactory scopeFactory): BackgroundService
    {
        /// <summary>
        /// Runs the rounds until the host stops.
        /// </summary>
        /// <param name="stoppingToken">Signalled when the host stops.</param>
        /// <returns>A task that ends when the host stops.</returns>
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            using var timer = new PeriodicTimer(TimeSpan.FromSeconds(CfrSyncQueueLimits.IntervalSeconds));
            do
            {
                using var scope = scopeFactory.CreateScope();
                var processor = scope.ServiceProvider.GetRequiredService<ICfrSyncQueueProcessor>();
                _ = await processor.ProcessDueAsync(stoppingToken);
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
    }
}
