namespace CatholicConnect.Parish.API.Workers
{
    /// <summary>
    /// The background worker of the Mass readings: every ReadingFeed:IntervalHours (and once at start) it lets IReadingService copy the readings of today and the coming days from the
    /// public USCCB page for every day not yet copied. Runs only in the Parish API; a day that is already copied is skipped, so two instances never write the same day twice (the procedure
    /// also never overwrites a text). The service never throws, so a failing round never stops the host; each round gets its own dependency injection scope. With ReadingFeed:Enabled false
    /// the worker does nothing.
    /// </summary>
    public sealed class ReadingFeedWorker(IServiceScopeFactory scopeFactory, IOptions<ReadingFeedSetting> options): BackgroundService
    {
        /// <summary>
        /// Runs the rounds until the host stops.
        /// </summary>
        /// <param name="stoppingToken">Signalled when the host stops.</param>
        /// <returns>A task that ends when the host stops, or at once when the sync is switched off.</returns>
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var setting = options.Value;
            if (!setting.Enabled)
            {
                return;
            }

            using var timer = new PeriodicTimer(TimeSpan.FromHours(Math.Max(setting.IntervalHours, 1)));
            do
            {
                using var scope = scopeFactory.CreateScope();
                var service = scope.ServiceProvider.GetRequiredService<IReadingService>();
                _ = await service.SyncAsync(stoppingToken);
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
    }
}
