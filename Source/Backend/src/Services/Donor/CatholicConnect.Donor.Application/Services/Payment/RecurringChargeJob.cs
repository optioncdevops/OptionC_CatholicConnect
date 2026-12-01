namespace CatholicConnect.Donor.Application.Services.Payment
{
    /// <summary>
    /// The daily job of the automatic instalments (hosted service, contract v3 section 2). When RecurringCharge:Enabled is true it waits until
    /// RecurringCharge:RunAt (server local time), runs IRecurringChargeService.ChargeDueInstalmentsAsync in its own DI scope (no signed-in user),
    /// and waits for the next day; a failed run is logged by the service and the job goes on. Off by default and in Development.
    /// </summary>
    /// <param name="scopes">Creates the scope of one run.</param>
    /// <param name="options">The RecurringCharge settings.</param>
    /// <param name="clock">The clock.</param>
    public class RecurringChargeJob(IServiceScopeFactory scopes, IOptions<RecurringChargeSetting> options, TimeProvider clock): BackgroundService
    {
        /// <summary>
        /// Runs the job once a day at the configured time until the host stops.
        /// </summary>
        /// <remarks>
        /// Purpose: Charge the due instalments without the donor (Donor owns the schedule).
        /// Business Logic: Disabled -> returns at once. RunOnStart -> one run first. Then the next run is today at RunAt, or tomorrow when that time has passed; each run
        /// creates a scope and calls IRecurringChargeService (which logs its counts and never throws).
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
                await first.ServiceProvider.GetRequiredService<IRecurringChargeService>().ChargeDueInstalmentsAsync(stoppingToken);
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
                await scope.ServiceProvider.GetRequiredService<IRecurringChargeService>().ChargeDueInstalmentsAsync(stoppingToken);
            }
        }
    }
}
