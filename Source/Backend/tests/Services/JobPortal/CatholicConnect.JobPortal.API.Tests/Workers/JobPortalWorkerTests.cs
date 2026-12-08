namespace CatholicConnect.JobPortal.API.Tests.Workers
{
    /// <summary>
    /// Hand-written fake of IBackgroundJobService: counts the rounds, keeps the holders and signals the first round.
    /// </summary>
    public sealed class FakeBackgroundJobService: IBackgroundJobService
    {
        /// <summary>Gets the holders of the rounds, in order.</summary>
        public List<string> Holders { get; } = [];

        /// <summary>Gets a task that completes at the first round.</summary>
        public TaskCompletionSource FirstRound { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>Records one round.</summary>
        /// <param name="holder">The holder.</param>
        /// <param name="cancellationToken">Unused.</param>
        /// <returns>An empty round.</returns>
        public Task<BackgroundRoundResult> RunRoundAsync(string holder, CancellationToken cancellationToken)
        {
            lock (Holders)
            {
                Holders.Add(holder);
            }

            FirstRound.TrySetResult();
            return Task.FromResult(new BackgroundRoundResult { LeaseTaken = true });
        }
    }

    /// <summary>
    /// Tests for <see cref="JobPortalWorker"/> (PHASE.md D6-12): off by default and returns at once without a round; with RunOnStart one round runs at the start in
    /// its own scope with a holder made of a GUID, the process id and the machine name; the defaults of the settings; the worker is registered as a hosted service.
    /// </summary>
    public class JobPortalWorkerTests
    {
        private readonly FakeBackgroundJobService _service = new();

        /// <summary>Builds the worker over a real scope factory that serves the fake service.</summary>
        /// <param name="setting">The settings.</param>
        /// <returns>The worker.</returns>
        private JobPortalWorker Worker(BackgroundJobSetting setting)
        {
            var provider = new ServiceCollection().AddScoped<IBackgroundJobService>(_ => _service).BuildServiceProvider();
            return new JobPortalWorker(provider.GetRequiredService<IServiceScopeFactory>(), Options.Create(setting));
        }

        [Fact]
        public void Settings_AreOffByDefault_WithTheDesignValues()
        {
            var job = new BackgroundJobSetting();
            var mail = new NoticeMailSetting();

            Assert.Equal((false, false, 15, 10, 200, 50, 180, 1000, 20), (job.Enabled, job.RunOnStart, job.IntervalMinutes, job.LeaseMinutes, job.AlertBatchSize, job.MaxAlertBatchesPerRound, job.NoticeRetentionDays, job.CleanupBatchSize, job.MaxCleanupBatchesPerRound));
            Assert.Equal((false, 24, 100, string.Empty), (mail.Enabled, mail.MaxAgeHours, mail.BatchSize, mail.AppUrl));
            Assert.Equal((1, 1440, 30), (new BackgroundJobSetting { IntervalMinutes = 0 }.IntervalMinutes, new BackgroundJobSetting { IntervalMinutes = 99999 }.IntervalMinutes, new BackgroundJobSetting { NoticeRetentionDays = 1 }.NoticeRetentionDays));
        }

        [Fact]
        public async Task ExecuteAsync_Disabled_ReturnsAtOnceWithoutARound()
        {
            using var worker = Worker(new BackgroundJobSetting { Enabled = false, RunOnStart = true });

            await worker.StartAsync(CancellationToken.None);
            await worker.ExecuteTask!.WaitAsync(TimeSpan.FromSeconds(5));
            await worker.StopAsync(CancellationToken.None);

            Assert.True(worker.ExecuteTask.IsCompletedSuccessfully);
            Assert.Empty(_service.Holders);
        }

        [Fact]
        public async Task ExecuteAsync_EnabledWithRunOnStart_RunsOneRoundWithAHolder()
        {
            using var worker = Worker(new BackgroundJobSetting { Enabled = true, RunOnStart = true, IntervalMinutes = 60 });

            await worker.StartAsync(CancellationToken.None);
            await _service.FirstRound.Task.WaitAsync(TimeSpan.FromSeconds(5));
            await worker.StopAsync(CancellationToken.None);

            string holder = Assert.Single(_service.Holders);
            string[] parts = holder.Split(':');
            Assert.Equal(32, parts[0].Length);
            Assert.Equal(Environment.ProcessId.ToString(System.Globalization.CultureInfo.InvariantCulture), parts[1]);
            Assert.Equal(Environment.MachineName, parts[2]);
        }

        [Fact]
        public void Worker_IsRegisteredAsAHostedService()
        {
            var services = new ServiceCollection();
            services.AddDIServicesSetup(new ConfigurationBuilder().AddInMemoryCollection([new KeyValuePair<string, string?>("ConnectionStrings:ConnString", "Server=none")]).Build());

            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IHostedService) && descriptor.ImplementationType == typeof(JobPortalWorker));
            Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IBackgroundJobService) && descriptor.ImplementationType == typeof(BackgroundJobService));
        }
    }
}
