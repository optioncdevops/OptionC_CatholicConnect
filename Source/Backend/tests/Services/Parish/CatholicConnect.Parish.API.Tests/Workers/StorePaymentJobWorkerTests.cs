namespace CatholicConnect.Parish.API.Tests.Workers
{
    /// <summary>
    /// Tests for <see cref="StorePaymentJobWorker"/> and <see cref="StorePaymentJobSetting"/>: with the job switched off the worker ends at once and calls nothing; switched on it runs
    /// a round at start, in its own dependency injection scope, with the configured batch, and stops with the host; the setting holds its values inside their range.
    /// </summary>
    public class StorePaymentJobWorkerTests
    {
        /// <summary>Builds the worker over a fake job service with the given setting.</summary>
        /// <param name="service">The fake job service.</param>
        /// <param name="setting">The setting.</param>
        /// <returns>The worker and the provider that owns the fake (to dispose after the test).</returns>
        private static (StorePaymentJobWorker Worker, ServiceProvider Provider) Create(Controllers.FakeStorePaymentJobService service, StorePaymentJobSetting setting)
        {
            var provider = new ServiceCollection().AddScoped<IStorePaymentJobService>(_ => service).BuildServiceProvider();
            var worker = new StorePaymentJobWorker(provider.GetRequiredService<IServiceScopeFactory>(), Options.Create(setting));
            return (worker, provider);
        }

        /// <summary>The setting defaults to on, every minute, 200 rows, in the section StorePaymentJob, and holds the range.</summary>
        [Fact]
        public void Setting_HasDefaultsAndHoldsTheRange()
        {
            var setting = new StorePaymentJobSetting();

            Assert.True(setting.Enabled);
            Assert.Equal(1, setting.IntervalMinutes);
            Assert.Equal(200, setting.BatchSize);
            Assert.Equal("StorePaymentJob", StorePaymentJobSetting.SectionName);

            setting.IntervalMinutes = 0;
            setting.BatchSize = 0;
            Assert.Equal(StorePaymentJobSetting.MinIntervalMinutes, setting.IntervalMinutes);
            Assert.Equal(StorePaymentJobSetting.MinBatchSize, setting.BatchSize);

            setting.IntervalMinutes = int.MaxValue;
            setting.BatchSize = int.MaxValue;
            Assert.Equal(StorePaymentJobSetting.MaxIntervalMinutes, setting.IntervalMinutes);
            Assert.Equal(StorePaymentJobSetting.MaxBatchSize, setting.BatchSize);
        }

        /// <summary>With the job switched off the worker ends at once and never calls the service.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Disabled_EndsAtOnceAndCallsNothing()
        {
            var service = new Controllers.FakeStorePaymentJobService();
            var (worker, provider) = Create(service, new StorePaymentJobSetting { Enabled = false });
            await using (provider)
            {
                await worker.StartAsync(CancellationToken.None);
                await worker.ExecuteTask!.WaitAsync(TimeSpan.FromSeconds(5));
                await worker.StopAsync(CancellationToken.None);

                Assert.Empty(service.Batches);
            }
        }

        /// <summary>Switched on, the worker runs a round at start with the configured batch, and stops with the host.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Enabled_RunsARoundAtStartWithTheBatchAndStops()
        {
            var service = new Controllers.FakeStorePaymentJobService();
            var (worker, provider) = Create(service, new StorePaymentJobSetting { Enabled = true, IntervalMinutes = 60, BatchSize = 25 });
            await using (provider)
            {
                await worker.StartAsync(CancellationToken.None);
                for (int wait = 0; wait < 500 && service.Batches.Count == 0; wait++)
                {
                    await Task.Delay(10);
                }

                await worker.StopAsync(CancellationToken.None);

                Assert.Equal([25], service.Batches);
            }
        }
    }
}
