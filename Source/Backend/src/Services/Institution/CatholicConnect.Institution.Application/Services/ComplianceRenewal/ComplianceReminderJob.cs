namespace CatholicConnect.Institution.Application.Services.ComplianceRenewal
{
    /// <summary>
    /// The daily job of the compliance reminders (hosted service, Institutions phase IN5, the Donor RecurringChargeJob pattern). When ComplianceReminder:Enabled is true it
    /// waits until ComplianceReminder:RunAt (server local time), runs IComplianceReminderService.SendRemindersAsync in its own DI scope (no signed-in user) and waits for the
    /// next day; a failed run is logged by the service and the job goes on. Off by default.
    /// </summary>
    /// <param name="scopes">Creates the scope of one run.</param>
    /// <param name="options">The ComplianceReminder settings.</param>
    /// <param name="clock">The clock.</param>
    public class ComplianceReminderJob(IServiceScopeFactory scopes, IOptions<ComplianceReminderSetting> options, TimeProvider clock): BackgroundService
    {
        /// <summary>
        /// Runs the job once a day at the configured time until the host stops.
        /// </summary>
        /// <remarks>
        /// Purpose: Mail the reminders of the items reaching 90, 60, 30 days and the due day.
        /// Business Logic: Disabled -> returns at once. RunOnStart -> one run first. Then the next run is today at RunAt, or tomorrow when that time has passed; each run
        /// creates a scope and calls IComplianceReminderService (which logs its counts and never throws).
        /// Response Details: A task that ends when the host stops.
        /// </remarks>
        /// <param name="stoppingToken">Signals the host's stop.</param>
        /// <returns>A task that ends when the host stops.</returns>
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var setting = options.Value;
            if (!setting.Enabled)
            {
                return;
            }

            if (setting.RunOnStart)
            {
                using var first = scopes.CreateScope();
                await first.ServiceProvider.GetRequiredService<IComplianceReminderService>().SendRemindersAsync(stoppingToken);
            }

            while (!stoppingToken.IsCancellationRequested)
            {
                var now = clock.GetLocalNow();
                var next = new DateTimeOffset(now.Date + setting.RunAt, now.Offset);
                if (next <= now)
                {
                    next = next.AddDays(1);
                }

                await Task.Delay(next - now, clock, stoppingToken);
                using var scope = scopes.CreateScope();
                await scope.ServiceProvider.GetRequiredService<IComplianceReminderService>().SendRemindersAsync(stoppingToken);
            }
        }
    }
}
