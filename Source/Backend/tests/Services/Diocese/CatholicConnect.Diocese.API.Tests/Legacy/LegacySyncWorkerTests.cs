namespace CatholicConnect.Diocese.API.Tests.Legacy
{
    /// <summary>
    /// Tests for <see cref="LegacySyncWorker"/> (owner decision O18): the first round runs at once, handles the due queue rows and runs the first sweep of removed
    /// accounts' logins, each round resolves the processor from its own scope, and the worker stops when the host stops.
    /// </summary>
    public sealed class LegacySyncWorkerTests
    {
        /// <summary>
        /// Fake ILegacySyncProcessor that counts the calls and signals the first round.
        /// </summary>
        private sealed class CountingProcessor: ILegacySyncProcessor
        {
            /// <summary>Gets the number of ProcessDueAsync calls.</summary>
            public int Rounds { get; private set; }

            /// <summary>Gets the number of SweepRemovedUsersAsync calls.</summary>
            public int Sweeps { get; private set; }

            /// <summary>Gets the signal of the first sweep.</summary>
            public TaskCompletionSource FirstSweep { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

            /// <summary>Counts the round.</summary>
            /// <returns>0.</returns>
            public Task<int> ProcessDueAsync()
            {
                Rounds++;
                return Task.FromResult(0);
            }

            /// <summary>Counts the sweep and signals it.</summary>
            /// <returns>0.</returns>
            public Task<int> SweepRemovedUsersAsync()
            {
                Sweeps++;
                FirstSweep.TrySetResult();
                return Task.FromResult(0);
            }
        }

        [Fact]
        public async Task ExecuteAsync_FirstRound_ProcessesTheQueueAndSweepsThenStops()
        {
            var processor = new CountingProcessor();
            var services = new ServiceCollection();
            services.AddScoped<ILegacySyncProcessor>(_ => processor);
            using var provider = services.BuildServiceProvider();
            var setting = new LegacyDioceseApiSetting { QueueIntervalSeconds = 3600, RemovedUsersSweepMinutes = 60 };
            using var worker = new LegacySyncWorker(provider.GetRequiredService<IServiceScopeFactory>(), Options.Create(setting));

            await worker.StartAsync(CancellationToken.None);
            await processor.FirstSweep.Task.WaitAsync(TimeSpan.FromSeconds(10));
            await worker.StopAsync(CancellationToken.None);

            Assert.Equal(1, processor.Rounds);
            Assert.Equal(1, processor.Sweeps);
        }
    }
}
