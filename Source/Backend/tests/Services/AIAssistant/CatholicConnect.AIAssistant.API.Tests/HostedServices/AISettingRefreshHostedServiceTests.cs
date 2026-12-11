namespace CatholicConnect.AIAssistant.API.Tests.HostedServices
{
    /// <summary>
    /// Tests for <see cref="AISettingRefreshHostedService"/>: it refreshes the stored values once before the host takes requests, then every 30 seconds, survives a failed refresh, and stops cleanly with the host.
    /// </summary>
    public class AISettingRefreshHostedServiceTests
    {
        /// <summary>
        /// A clock whose timers fire at once and remember the wait they were asked for, so a test can run the loop without waiting 30 seconds.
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

            /// <summary>Nothing to release.</summary>
            public ValueTask DisposeAsync()
            {
                return ValueTask.CompletedTask;
            }
        }

        /// <summary>
        /// Starting the service reads the stored values once before it returns, so the first request already uses them.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task StartAsync_RefreshesOnceBeforeItReturns()
        {
            var store = new CountingAISettingStore();
            using var service = new AISettingRefreshHostedService(store, TimeProvider.System);

            await service.StartAsync(CancellationToken.None);

            Assert.True(store.Refreshes >= 1);
            await service.StopAsync(CancellationToken.None);
        }

        /// <summary>
        /// After the start the loop waits 30 seconds, refreshes, and repeats; a failed refresh (the store answers false) does not stop it.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task Loop_RefreshesEveryThirtySecondsAndSurvivesAFailedRefresh()
        {
            var store = new CountingAISettingStore { Succeeds = false };
            var clock = new InstantClock();
            using var service = new AISettingRefreshHostedService(store, clock);

            await service.StartAsync(CancellationToken.None);
            var deadline = DateTime.UtcNow.AddSeconds(10);
            while (Volatile.Read(ref store.Refreshes) < 4 && DateTime.UtcNow < deadline)
            {
                await Task.Delay(10);
            }

            await service.StopAsync(CancellationToken.None);
            Assert.True(store.Refreshes >= 4);
            Assert.All(clock.Waits.Take(3), wait => Assert.Equal(TimeSpan.FromSeconds(AISettingRefreshHostedService.RefreshSeconds), wait));
        }

        /// <summary>
        /// The refresh period is 30 seconds, and the host stops the service without an error while it waits.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task Stop_WhileWaiting_EndsCleanly()
        {
            Assert.Equal(30, AISettingRefreshHostedService.RefreshSeconds);
            var store = new CountingAISettingStore();
            using var service = new AISettingRefreshHostedService(store, TimeProvider.System);
            await service.StartAsync(CancellationToken.None);

            await service.StopAsync(CancellationToken.None);

            Assert.Equal(1, store.Refreshes);
        }
    }
}
