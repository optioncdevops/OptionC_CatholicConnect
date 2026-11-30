namespace CatholicConnect.Parish.API.Workers
{
    /// <summary>
    /// The background worker of the Virtual Store payment job (Phase D): every StorePaymentJob:IntervalMinutes it lets IStorePaymentJobService expire the abandoned online payment
    /// attempts and send the refunds that are due again to the payment gateway. Runs only in the Parish API; two instances never take the same row (the procedure claims the rows with
    /// UPDLOCK and READPAST). The service never throws, so a failing round never stops the host; each round gets its own dependency injection scope. With StorePaymentJob:Enabled false
    /// the worker does nothing.
    /// </summary>
    public sealed class StorePaymentJobWorker(IServiceScopeFactory scopeFactory, IOptions<StorePaymentJobSetting> options): BackgroundService
    {
        /// <summary>
        /// Runs the rounds until the host stops.
        /// </summary>
        /// <param name="stoppingToken">Signalled when the host stops.</param>
        /// <returns>A task that ends when the host stops, or at once when the job is switched off.</returns>
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var setting = options.Value;
            if (!setting.Enabled)
            {
                return;
            }

            using var timer = new PeriodicTimer(TimeSpan.FromMinutes(setting.IntervalMinutes));
            do
            {
                using var scope = scopeFactory.CreateScope();
                var service = scope.ServiceProvider.GetRequiredService<IStorePaymentJobService>();
                _ = await service.RunAsync(setting.BatchSize);
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
    }
}
