namespace CatholicConnect.Parish.API.Workers
{
    /// <summary>
    /// The background worker of the Virtual Store expiry (Phase C): every StoreOrderExpiry:IntervalMinutes it lets IStoreOrderService close the open orders whose hold has ended,
    /// which releases the stock their reservations held. Runs only in the Parish API; two instances never close the same order (the procedure claims the rows with UPDLOCK and
    /// READPAST). The service never throws, so a failing round never stops the host; each round gets its own dependency injection scope. With StoreOrderExpiry:Enabled false the
    /// worker does nothing.
    /// </summary>
    public sealed class StoreReservationExpiryWorker(IServiceScopeFactory scopeFactory, IOptions<StoreOrderExpirySetting> options): BackgroundService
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
                var service = scope.ServiceProvider.GetRequiredService<IStoreOrderService>();
                _ = await service.ExpireOrdersAsync(setting.BatchSize);
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
    }
}
