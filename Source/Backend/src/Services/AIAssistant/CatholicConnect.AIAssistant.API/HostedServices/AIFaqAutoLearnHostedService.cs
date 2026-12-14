namespace CatholicConnect.AIAssistant.API.HostedServices
{
    /// <summary>
    /// The automatic FAQ job of the AI assistant (hosted service). It waits AIChat:FaqAutoLearnIntervalMinutes, runs IAIFaqAutoLearnService.RunAIFaqAutoLearnAsync in its own DI scope (the job has no signed-in
    /// user) and waits again. The settings are read live before every wait and by the service at every run, so a change on the AI Settings page (the job on or off, the interval, the minimum asks, the batch size)
    /// is used without a restart; the service does nothing while the job, the question statistics or the FAQ answers are switched off. The service logs counts only and never throws, so a failed run does not
    /// stop the host. Several instances of the API may run the job: the procedure that makes the entry locks the question row, so a lost race is a skip.
    /// </summary>
    /// <param name="scopes">Creates the DI scope of one run.</param>
    /// <param name="options">The AIChat settings (the live snapshot of the settings store).</param>
    /// <param name="clock">The clock, so a test controls the waits.</param>
    /// <param name="logger">Logs that the job started.</param>
    public class AIFaqAutoLearnHostedService(IServiceScopeFactory scopes, IOptions<AIChatSetting> options, TimeProvider clock, ILogger<AIFaqAutoLearnHostedService> logger): BackgroundService
    {
        /// <summary>
        /// Runs the job every interval until the host stops.
        /// </summary>
        /// <remarks>
        /// Purpose: Make FAQ entries from the questions people ask most without a person starting it.
        /// Business Logic: Waits FaqAutoLearnIntervalMinutes (read again before every wait, so a changed interval applies from the next wait), then runs one cycle in a new scope; the service itself checks the
        /// on/off settings, so the job can be switched on later without a restart.
        /// Response Details: A task that ends when the host stops.
        /// </remarks>
        /// <param name="stoppingToken">Signals the host's stop.</param>
        /// <returns>A task that ends when the host stops.</returns>
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            AppLogger.LogInformation(logger, null, AIFaqAutoLearnLogMessages.Started, options.Value.FaqAutoLearnIntervalMinutes);
            while (!stoppingToken.IsCancellationRequested)
            {
                await Task.Delay(TimeSpan.FromMinutes(options.Value.FaqAutoLearnIntervalMinutes), clock, stoppingToken);
                await RunOnceAsync();
            }
        }

        /// <summary>
        /// Runs one cycle of the job in a new DI scope.
        /// </summary>
        /// <remarks>
        /// Purpose: One run of the job; public so a test (or an operator tool) can run it without waiting for the interval.
        /// Business Logic: Creates a scope, resolves IAIFaqAutoLearnService and calls RunAIFaqAutoLearnAsync, which logs counts and reports a failure instead of throwing.
        /// Response Details: A task that ends when the cycle has finished.
        /// </remarks>
        /// <returns>A task that ends when the run has finished.</returns>
        public async Task RunOnceAsync()
        {
            using var scope = scopes.CreateScope();
            await scope.ServiceProvider.GetRequiredService<IAIFaqAutoLearnService>().RunAIFaqAutoLearnAsync();
        }
    }
}
