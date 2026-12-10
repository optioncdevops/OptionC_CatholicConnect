namespace CatholicConnect.AIAssistant.API.Tests.HostedServices
{
    /// <summary>
    /// Tests for <see cref="AIRetentionHostedService"/>: off means it does nothing, on means it waits until the run hour and then runs the service in its own scope every time, one run can be started
    /// directly, and it stops cleanly with the host.
    /// </summary>
    public class AIRetentionHostedServiceTests
    {
        /// <summary>A retention service fake that counts how many times the daily run was called.</summary>
        private sealed class CountingRetentionService: IAIRetentionService
        {
            /// <summary>The number of runs so far.</summary>
            public int Runs;

            /// <summary>Counts the run and answers a success.</summary>
            public Task<ResultArgs> RunAIRetentionAsync()
            {
                Interlocked.Increment(ref Runs);
                return Task.FromResult(new ResultArgs());
            }
        }

        /// <summary>
        /// A clock with a fixed time whose timers fire at once and remember the wait they were asked for, so a test can run the daily loop without waiting.
        /// </summary>
        private sealed class InstantClock(DateTimeOffset now): TimeProvider
        {
            /// <summary>The waits the loop asked for, in order.</summary>
            public List<TimeSpan> Waits { get; } = [];

            /// <summary>The fixed time of this clock.</summary>
            public override DateTimeOffset GetUtcNow()
            {
                return now;
            }

            /// <summary>Records the wait and fires the callback on the thread pool at once.</summary>
            public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
            {
                lock (Waits)
                {
                    Waits.Add(dueTime);
                }

                ThreadPool.QueueUserWorkItem(_ => callback(state));
                return new NoopTimer();
            }
        }

        /// <summary>A timer that does nothing (the instant clock fires the callback itself).</summary>
        private sealed class NoopTimer: ITimer
        {
            /// <summary>Accepts any change.</summary>
            public bool Change(TimeSpan dueTime, TimeSpan period)
            {
                return true;
            }

            /// <summary>Nothing to release.</summary>
            public void Dispose()
            {
            }

            /// <summary>Completes at once.</summary>
            public ValueTask DisposeAsync()
            {
                return ValueTask.CompletedTask;
            }
        }

        private static readonly DateTimeOffset _noon = new(2026, 5, 10, 12, 0, 0, TimeSpan.Zero);

        private static ServiceProvider Services(CountingRetentionService service)
        {
            var services = new ServiceCollection();
            services.AddScoped<IAIRetentionService>(_ => service);
            return services.BuildServiceProvider();
        }

        private static AIRetentionHostedService Job(ServiceProvider provider, AIRetentionSetting setting, TimeProvider clock)
        {
            return new AIRetentionHostedService(provider.GetRequiredService<IServiceScopeFactory>(), Options.Create(setting), clock, NullLogger<AIRetentionHostedService>.Instance);
        }

        /// <summary>
        /// With the setting off (the default) the job returns at once and never runs the service.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task StartAsync_Disabled_NeverRunsTheService()
        {
            var service = new CountingRetentionService();
            using var provider = Services(service);
            var clock = new InstantClock(_noon);
            var job = Job(provider, new AIRetentionSetting(), clock);

            await job.StartAsync(CancellationToken.None);
            await job.ExecuteTask!;
            await job.StopAsync(CancellationToken.None);

            Assert.Equal(0, service.Runs);
            Assert.Empty(clock.Waits);
        }

        /// <summary>
        /// One run starts the service once in a new scope without waiting for the hour.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task RunOnceAsync_RunsTheServiceOnce()
        {
            var service = new CountingRetentionService();
            using var provider = Services(service);

            await Job(provider, new AIRetentionSetting { Enabled = true }, new InstantClock(_noon)).RunOnceAsync();

            Assert.Equal(1, service.Runs);
        }

        /// <summary>
        /// With the setting on the job waits for the run hour (the wait is the one the setting computes), runs the service after each wait, and stops cleanly when the host stops.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task StartAsync_Enabled_WaitsForTheRunHourThenRunsEveryTime()
        {
            var service = new CountingRetentionService();
            using var provider = Services(service);
            var clock = new InstantClock(_noon);
            var setting = new AIRetentionSetting { Enabled = true, RunHourUtc = 14 };
            var job = Job(provider, setting, clock);

            await job.StartAsync(CancellationToken.None);
            var deadline = DateTime.UtcNow.AddSeconds(10);
            while (Volatile.Read(ref service.Runs) < 2 && DateTime.UtcNow < deadline)
            {
                await Task.Delay(10);
            }

            await job.StopAsync(CancellationToken.None);

            Assert.True(service.Runs >= 2);
            lock (clock.Waits)
            {
                Assert.All(clock.Waits, wait => Assert.Equal(TimeSpan.FromHours(2), wait));
            }
        }

        /// <summary>
        /// The job is registered once as a hosted service, together with its setting, so the host starts it.
        /// </summary>
        [Fact]
        public void ServiceExtension_RegistersTheHostedServiceAndTheSetting()
        {
            var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["ApplicationFilePath:Doc_BasePath"] = Path.GetTempPath() }).Build();
            using var provider = new ServiceCollection().AddLogging().AddDIServicesSetup(configuration).BuildServiceProvider();

            Assert.Single(provider.GetServices<Microsoft.Extensions.Hosting.IHostedService>().OfType<AIRetentionHostedService>());
            Assert.False(provider.GetRequiredService<IOptions<AIRetentionSetting>>().Value.Enabled);
            Assert.NotNull(provider.GetRequiredService<TimeProvider>());
        }

        /// <summary>
        /// The committed settings files carry no AIRetention section (owner instruction 2026-12-10: the values are the code defaults, overridden on the AI Settings page): a section there would be a second, silent source.
        /// </summary>
        /// <param name="environment">The environment of the settings file.</param>
        [Theory]
        [InlineData("Development")]
        [InlineData("Pilot")]
        [InlineData("Staging")]
        [InlineData("Live")]
        public void AppSettingsFiles_CarryNoRetentionSection(string environment)
        {
            string backend = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "..", ".."));
            string path = Path.Combine(backend, "src", "Services", "AIAssistant", "CatholicConnect.AIAssistant.API", $"appsettings.{environment}.json");
            var section = new ConfigurationBuilder().AddJsonFile(path, optional: false).Build().GetSection(AIRetentionSetting.SectionName);

            Assert.Empty(section.GetChildren());
        }
    }
}
