namespace CatholicConnect.Institution.Application.Tests.Services.ComplianceRenewal
{
    /// <summary>
    /// Tests for <see cref="ComplianceReminderJob"/> (the daily reminder job, IN5): switched off it never sends, RunOnStart sends once at start (in its own scope) and then
    /// waits for the configured time.
    /// </summary>
    public class ComplianceReminderJobTests
    {
        private static ComplianceReminderJob Job(CountingReminderService service, ComplianceReminderSetting setting)
        {
            var provider = new ServiceCollection().AddSingleton<IComplianceReminderService>(service).BuildServiceProvider();
            return new ComplianceReminderJob(provider.GetRequiredService<IServiceScopeFactory>(), Options.Create(setting), TimeProvider.System);
        }

        [Fact]
        public async Task Disabled_NeverSends()
        {
            var service = new CountingReminderService();
            using var job = Job(service, new ComplianceReminderSetting { Enabled = false, RunOnStart = true });

            await job.StartAsync(CancellationToken.None);
            await job.StopAsync(CancellationToken.None);

            Assert.Equal(0, service.Runs);
        }

        [Fact]
        public async Task RunOnStart_SendsOnceThenWaits()
        {
            var service = new CountingReminderService();
            using var job = Job(service, new ComplianceReminderSetting { Enabled = true, RunOnStart = true, RunAt = DateTime.Now.AddHours(-1).TimeOfDay });

            await job.StartAsync(CancellationToken.None);
            await service.FirstRun.Task.WaitAsync(TimeSpan.FromSeconds(10));
            await job.StopAsync(CancellationToken.None);

            Assert.Equal(1, service.Runs);
        }

        /// <summary>
        /// An IComplianceReminderService that counts the runs.
        /// </summary>
        public sealed class CountingReminderService: IComplianceReminderService
        {
            /// <summary>Gets the number of runs.</summary>
            public int Runs { get; private set; }

            /// <summary>Gets the signal of the first run (the job runs on a background thread).</summary>
            public TaskCompletionSource FirstRun { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

            /// <summary>Counts the run.</summary>
            /// <param name="cancellationToken">The stop token.</param>
            /// <returns>A success.</returns>
            public Task<ResultArgs> SendRemindersAsync(CancellationToken cancellationToken = default)
            {
                Runs++;
                FirstRun.TrySetResult();
                return Task.FromResult(new ResultArgs { StatusCode = ErrorCodes.Success });
            }
        }
    }
}
