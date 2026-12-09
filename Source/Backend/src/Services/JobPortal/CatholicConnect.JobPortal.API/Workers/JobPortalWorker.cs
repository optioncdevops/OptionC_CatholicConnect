namespace CatholicConnect.JobPortal.API.Workers
{
    /// <summary>
    /// The background worker of Job Portal (phase JP6, PHASE.md D6-12): every BackgroundJob:IntervalMinutes (and once at the start when RunOnStart is true) it lets
    /// IBackgroundJobService run one round (the job alerts, the notice digest when mail is switched on, the clean-up of old read notices) in its own dependency
    /// injection scope, with no signed-in user. One instance at a time does the work: the round takes a lease row in the database (the holder is this process:
    /// a GUID made at the start, the process id and the machine name; no secret, no user data). The service never throws, so a failing round never stops the host.
    /// With BackgroundJob:Enabled false (every committed settings file) the worker returns at once. The Parish PeriodicTimer workers and the Donor RunOnStart
    /// setting are the model.
    /// </summary>
    public sealed class JobPortalWorker(IServiceScopeFactory scopeFactory, IOptions<BackgroundJobSetting> options): BackgroundService
    {
        /// <summary>
        /// Runs the rounds until the host stops.
        /// </summary>
        /// <remarks>
        /// Purpose: The alert run, the digest mail and the clean-up of Job Portal (A2, A5, A6).
        /// Business Logic: Disabled -> returns at once. RunOnStart -> one round first. Then one round per tick of a PeriodicTimer of IntervalMinutes; each round
        /// creates a scope and calls IBackgroundJobService.RunRoundAsync, which logs its counts and never throws.
        /// Response Details: A task that ends when the host stops, or at once when the worker is switched off.
        /// </remarks>
        /// <param name="stoppingToken">Signalled when the host stops.</param>
        /// <returns>A task that ends when the host stops.</returns>
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var setting = options.Value;
            if (!setting.Enabled)
            {
                return;
            }

            string holder = string.Create(CultureInfo.InvariantCulture, $"{Guid.NewGuid():N}:{Environment.ProcessId}:{Environment.MachineName}");
            if (setting.RunOnStart)
            {
                using var first = scopeFactory.CreateScope();
                _ = await first.ServiceProvider.GetRequiredService<IBackgroundJobService>().RunRoundAsync(holder, stoppingToken);
            }

            using var timer = new PeriodicTimer(TimeSpan.FromMinutes(setting.IntervalMinutes));
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                using var scope = scopeFactory.CreateScope();
                _ = await scope.ServiceProvider.GetRequiredService<IBackgroundJobService>().RunRoundAsync(holder, stoppingToken);
            }
        }
    }
}
