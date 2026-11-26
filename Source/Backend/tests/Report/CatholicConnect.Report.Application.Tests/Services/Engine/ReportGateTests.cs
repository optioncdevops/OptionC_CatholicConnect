namespace CatholicConnect.Report.Application.Tests.Services.Engine
{
    /// <summary>
    /// Tests for <see cref="ReportGate"/>: no more slots than Report:MaxConcurrentRenders are held, disposing a slot frees it once, and waiting stops on cancellation.
    /// </summary>
    public sealed class ReportGateTests
    {
        [Fact]
        public async Task EnterAsync_AllSlotsHeld_WaitsUntilOneIsFreed()
        {
            using var gate = new ReportGate(Options.Create(new ReportSetting { MaxConcurrentRenders = 1 }));
            var first = await gate.EnterAsync(CancellationToken.None);

            var second = gate.EnterAsync(CancellationToken.None);
            Assert.False(second.IsCompleted);

            first.Dispose();
            using var held = await second.WaitAsync(TimeSpan.FromSeconds(5));
        }

        [Fact]
        public async Task EnterAsync_SlotDisposedTwice_FreesItOnlyOnce()
        {
            using var gate = new ReportGate(Options.Create(new ReportSetting { MaxConcurrentRenders = 1 }));
            var slot = await gate.EnterAsync(CancellationToken.None);
            slot.Dispose();
            slot.Dispose();

            using var taken = await gate.EnterAsync(CancellationToken.None);
            Assert.False(gate.EnterAsync(CancellationToken.None).IsCompleted);
        }

        [Fact]
        public async Task EnterAsync_Cancelled_StopsWaiting()
        {
            using var gate = new ReportGate(Options.Create(new ReportSetting { MaxConcurrentRenders = 1 }));
            using var held = await gate.EnterAsync(CancellationToken.None);

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => gate.EnterAsync(new CancellationToken(true)));
        }
    }
}
