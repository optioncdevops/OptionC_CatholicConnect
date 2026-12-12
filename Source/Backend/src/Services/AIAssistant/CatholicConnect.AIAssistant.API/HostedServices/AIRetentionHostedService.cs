namespace CatholicConnect.AIAssistant.API.HostedServices
{
    /// <summary>
    /// The daily retention job of the AI assistant (hosted service). When AIRetention:Enabled is true it waits until AIRetention:RunHourUtc, runs IAIRetentionService.RunAIRetentionAsync in its own DI scope
    /// (the job has no signed-in user), and waits for the next day. The service logs counts only and never throws, so a failed run does not stop the host; what a run left is removed by the next one.
    /// Off by default and in Development. Several instances of the API may run the job at the same hour: the procedure deletes in batches and is safe to repeat.
    /// </summary>
    /// <param name="scopes">Creates the DI scope of one run.</param>
    /// <param name="options">The AIRetention settings.</param>
    /// <param name="clock">The clock, so a test controls the time.</param>
    /// <param name="logger">Logs that the job is on or off.</param>
    public class AIRetentionHostedService(IServiceScopeFactory scopes, IOptions<AIRetentionSetting> options, TimeProvider clock, ILogger<AIRetentionHostedService> logger): BackgroundService
    {
        /// <summary>
        /// Runs the job once a day at the configured hour until the host stops.
        /// </summary>
        /// <remarks>
        /// Purpose: Remove old chat text and old history rows without a person starting it.
        /// Business Logic: Disabled gives one log line and returns at once. Otherwise the next run is today at RunHourUtc, or tomorrow when that hour has passed (AIRetentionSetting.DelayUntilNextRun); each run
        /// creates a scope and calls IAIRetentionService (which logs its counts).
        /// Response Details: A task that ends when the host stops.
        /// </remarks>
        /// <param name="stoppingToken">Signals the host's stop.</param>
        /// <returns>A task that ends when the host stops.</returns>
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var setting = options.Value;
            if (!setting.Enabled)
            {
                AppLogger.LogInformation(logger, null, AIRetentionLogMessages.Disabled);
                return;
            }

            AppLogger.LogInformation(logger, null, AIRetentionLogMessages.Scheduled, setting.RunHourUtc);
            while (!stoppingToken.IsCancellationRequested)
            {
                await Task.Delay(setting.DelayUntilNextRun(clock.GetUtcNow()), clock, stoppingToken);
                await RunOnceAsync();
            }
        }

        /// <summary>
        /// Runs the retention steps once in a new DI scope.
        /// </summary>
        /// <remarks>
        /// Purpose: One run of the job; public so a test (or an operator tool) can run it without waiting for the hour.
        /// Business Logic: Creates a scope, resolves IAIRetentionService and calls RunAIRetentionAsync, which logs counts and reports a failed step instead of throwing.
        /// Response Details: A task that ends when the steps have finished.
        /// </remarks>
        /// <returns>A task that ends when the run has finished.</returns>
        public async Task RunOnceAsync()
        {
            using var scope = scopes.CreateScope();
            await scope.ServiceProvider.GetRequiredService<IAIRetentionService>().RunAIRetentionAsync();
        }
    }
}
