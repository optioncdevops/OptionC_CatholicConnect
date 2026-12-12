namespace CatholicConnect.AIAssistant.API.Tests.HostedServices
{
    /// <summary>
    /// Tests for <see cref="AIFaqAutoLearnHostedService"/>: it waits the interval of the setting (read again before every wait), runs the service in its own scope every time, one run can be started
    /// directly, it stops cleanly with the host, and the host registers it with its service.
    /// </summary>
    public class AIFaqAutoLearnHostedServiceTests
    {
        /// <summary>An auto-learn service fake that counts the runs and can change a setting while it runs.</summary>
        private sealed class CountingAutoLearnService: IAIFaqAutoLearnService
        {
            /// <summary>The number of runs so far.</summary>
            public int Runs;

            /// <summary>An action run inside every call (for example a change of a setting), or null.</summary>
            public Action? OnRun { get; set; }

            /// <summary>Counts the run, runs the action and answers a success.</summary>
            public Task<ResultArgs> RunAIFaqAutoLearnAsync()
            {
                Interlocked.Increment(ref Runs);
                OnRun?.Invoke();
                return Task.FromResult(new ResultArgs());
            }
        }

        /// <summary>
        /// A clock whose timers fire at once and remember the wait they were asked for, so a test can run the loop without waiting.
        /// </summary>
        private sealed class InstantClock: TimeProvider
        {
            /// <summary>The waits the loop asked for, in order.</summary>
            public List<TimeSpan> Waits { get; } = [];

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

        private static ServiceProvider Services(CountingAutoLearnService service)
        {
            var services = new ServiceCollection();
            services.AddScoped<IAIFaqAutoLearnService>(_ => service);
            return services.BuildServiceProvider();
        }

        private static AIFaqAutoLearnHostedService Job(ServiceProvider provider, AIChatSetting setting, TimeProvider clock)
        {
            return new AIFaqAutoLearnHostedService(provider.GetRequiredService<IServiceScopeFactory>(), Options.Create(setting), clock, NullLogger<AIFaqAutoLearnHostedService>.Instance);
        }

        /// <summary>
        /// One run starts the service once in a new scope without waiting for the interval.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task RunOnceAsync_RunsTheServiceOnce()
        {
            var service = new CountingAutoLearnService();
            using var provider = Services(service);
            var clock = new InstantClock();

            await Job(provider, new AIChatSetting(), clock).RunOnceAsync();

            Assert.Equal(1, service.Runs);
            Assert.Empty(clock.Waits);
        }

        /// <summary>
        /// The job waits the interval of the setting, runs the service after each wait, and stops cleanly when the host stops. The interval is read again before every wait: a value changed during the first
        /// run (on the AI Settings page) is the wait that follows.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task StartAsync_WaitsTheIntervalThenRunsEveryTime_AndReadsTheIntervalAgain()
        {
            var setting = new AIChatSetting { FaqAutoLearnIntervalMinutes = 30 };
            var service = new CountingAutoLearnService { OnRun = () => setting.FaqAutoLearnIntervalMinutes = 10 };
            using var provider = Services(service);
            var clock = new InstantClock();
            var job = Job(provider, setting, clock);

            await job.StartAsync(CancellationToken.None);
            var deadline = DateTime.UtcNow.AddSeconds(10);
            while (Volatile.Read(ref service.Runs) < 3 && DateTime.UtcNow < deadline)
            {
                await Task.Delay(10);
            }

            await job.StopAsync(CancellationToken.None);

            Assert.True(service.Runs >= 3);
            lock (clock.Waits)
            {
                Assert.Equal(TimeSpan.FromMinutes(30), clock.Waits[0]);
                Assert.All(clock.Waits.Skip(1), wait => Assert.Equal(TimeSpan.FromMinutes(10), wait));
            }
        }

        /// <summary>
        /// A host that stops while the job waits ends it at once, with no run.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task StopAsync_WhileWaiting_EndsTheJobWithoutARun()
        {
            var service = new CountingAutoLearnService();
            using var provider = Services(service);
            var job = Job(provider, new AIChatSetting(), TimeProvider.System);

            await job.StartAsync(CancellationToken.None);
            await job.StopAsync(CancellationToken.None);

            Assert.Equal(0, service.Runs);
        }

        /// <summary>
        /// The job is registered once as a hosted service, together with its scoped service, and the settings of the job are on by default.
        /// </summary>
        [Fact]
        public void ServiceExtension_RegistersTheHostedServiceAndTheService()
        {
            var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["ApplicationFilePath:Doc_BasePath"] = Path.GetTempPath() }).Build();
            var services = new ServiceCollection().AddLogging().AddDIServicesSetup(configuration);
            using var provider = services.BuildServiceProvider();

            Assert.Single(provider.GetServices<Microsoft.Extensions.Hosting.IHostedService>().OfType<AIFaqAutoLearnHostedService>());
            var descriptor = Assert.Single(services, item => item.ServiceType == typeof(IAIFaqAutoLearnService));
            Assert.Equal((typeof(CatholicConnect.AIAssistant.Application.Services.AIFaq.AIFaqAutoLearnService), ServiceLifetime.Scoped), (descriptor.ImplementationType, descriptor.Lifetime));
            var setting = provider.GetRequiredService<IOptions<AIChatSetting>>().Value;
            Assert.Equal((true, 3, 30, 20), (setting.FaqAutoLearnEnabled, setting.FaqAutoLearnMinAsks, setting.FaqAutoLearnIntervalMinutes, setting.FaqAutoLearnBatchSize));
        }
    }
}
