namespace CatholicConnect.AIAssistant.API.HostedServices
{
    /// <summary>
    /// Keeps the values the service uses for the AIChat and AIRetention settings in step with the database (hosted service). It loads the stored values once before the host starts to take requests, and then
    /// every <see cref="RefreshSeconds"/> seconds, so a change saved on another instance is used here within that time (a change saved in this process is applied at once by IAISettingService). A failed read
    /// never stops the host: the store keeps the last good values and logs a warning.
    /// </summary>
    /// <param name="store">The store that holds the current values.</param>
    /// <param name="clock">The clock the wait uses, so a test controls the time.</param>
    public class AISettingRefreshHostedService(IAISettingStore store, TimeProvider clock): BackgroundService
    {
        /// <summary>How often the stored values are read again, in seconds.</summary>
        public const int RefreshSeconds = 30;

        /// <summary>
        /// Loads the stored values before the host starts to take requests (the rate limit policies are built from the values at their first use), then starts the timed refresh.
        /// </summary>
        /// <remarks>
        /// Purpose: Make the first request already use the stored values.
        /// Business Logic: One refresh, awaited; a failure is logged by the store and the host starts with appsettings and the code defaults.
        /// Response Details: A task that ends when the first refresh and the start of the timed refresh are done.
        /// </remarks>
        /// <param name="cancellationToken">Signals the host's stop.</param>
        /// <returns>A task that ends when the first refresh and the start are done.</returns>
        public override async Task StartAsync(CancellationToken cancellationToken)
        {
            await store.RefreshAsync();
            await base.StartAsync(cancellationToken);
        }

        /// <summary>
        /// Refreshes the stored values every <see cref="RefreshSeconds"/> seconds until the host stops.
        /// </summary>
        /// <remarks>
        /// Purpose: Pick up a change made on another instance of the service.
        /// Business Logic: Waits, then reads the stored values; the store never throws.
        /// Response Details: A task that ends when the host stops.
        /// </remarks>
        /// <param name="stoppingToken">Signals the host's stop.</param>
        /// <returns>A task that ends when the host stops.</returns>
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(RefreshSeconds), clock, stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    return;
                }

                await store.RefreshAsync();
            }
        }
    }
}
