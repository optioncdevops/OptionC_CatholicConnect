namespace CatholicConnect.Parish.API.Tests.Workers
{
    /// <summary>
    /// Tests for <see cref="StoreReservationExpiryWorker"/>: with the job switched off the worker ends at once and calls nothing; switched on it runs a round at start, in its own
    /// dependency injection scope, asking the order service to expire the configured batch of orders, and it stops with the host. The expiry logic itself is tested through the service.
    /// </summary>
    public class StoreReservationExpiryWorkerTests
    {
        /// <summary>Builds the worker over a fake order service with the given setting.</summary>
        /// <param name="service">The fake order service.</param>
        /// <param name="setting">The setting.</param>
        /// <returns>The worker and the provider that owns the fake (to dispose after the test).</returns>
        private static (StoreReservationExpiryWorker Worker, ServiceProvider Provider) Create(Controllers.FakeStoreOrderService service, StoreOrderExpirySetting setting)
        {
            var provider = new ServiceCollection().AddScoped<IStoreOrderService>(_ => service).BuildServiceProvider();
            var worker = new StoreReservationExpiryWorker(provider.GetRequiredService<IServiceScopeFactory>(), Options.Create(setting));
            return (worker, provider);
        }

        /// <summary>The setting holds its values inside their range and defaults to on, every five minutes, 200 orders.</summary>
        [Fact]
        public void Setting_HasDefaultsAndHoldsTheRange()
        {
            var setting = new StoreOrderExpirySetting();

            Assert.True(setting.Enabled);
            Assert.Equal(5, setting.IntervalMinutes);
            Assert.Equal(200, setting.BatchSize);
            Assert.Equal("StoreOrderExpiry", StoreOrderExpirySetting.SectionName);

            setting.IntervalMinutes = 0;
            setting.BatchSize = 0;
            Assert.Equal(StoreOrderExpirySetting.MinIntervalMinutes, setting.IntervalMinutes);
            Assert.Equal(StoreOrderExpirySetting.MinBatchSize, setting.BatchSize);

            setting.IntervalMinutes = int.MaxValue;
            setting.BatchSize = int.MaxValue;
            Assert.Equal(StoreOrderExpirySetting.MaxIntervalMinutes, setting.IntervalMinutes);
            Assert.Equal(StoreOrderExpirySetting.MaxBatchSize, setting.BatchSize);
        }

        /// <summary>With the job switched off the worker ends at once and never calls the service.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Disabled_EndsAtOnceAndCallsNothing()
        {
            var service = new Controllers.FakeStoreOrderService();
            var (worker, provider) = Create(service, new StoreOrderExpirySetting { Enabled = false });
            await using (provider)
            {
                await worker.StartAsync(CancellationToken.None);
                await worker.ExecuteTask!.WaitAsync(TimeSpan.FromSeconds(5));
                await worker.StopAsync(CancellationToken.None);

                Assert.Empty(service.Calls);
            }
        }

        /// <summary>Switched on, the worker runs a round at start with the configured batch, and stops with the host.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Enabled_RunsARoundAtStartWithTheBatchAndStops()
        {
            var service = new Controllers.FakeStoreOrderService();
            var (worker, provider) = Create(service, new StoreOrderExpirySetting { Enabled = true, IntervalMinutes = 60, BatchSize = 25 });
            await using (provider)
            {
                await worker.StartAsync(CancellationToken.None);
                for (int wait = 0; wait < 500 && service.Calls.Count == 0; wait++)
                {
                    await Task.Delay(10);
                }

                await worker.StopAsync(CancellationToken.None);

                Assert.Equal([nameof(Controllers.FakeStoreOrderService.ExpireOrdersAsync)], service.Calls);
                Assert.Equal(25, service.LastArgument);
            }
        }
    }
}
