namespace CatholicConnect.Report.Application.Services.Engine
{
    /// <summary>
    /// Semaphore implementation of IReportGate, registered as a singleton: Report:MaxConcurrentRenders slots shared by every request of the host.
    /// </summary>
    /// <param name="options">The Report section (MaxConcurrentRenders).</param>
    public sealed class ReportGate(IOptions<ReportSetting> options): IReportGate, IDisposable
    {
        private readonly SemaphoreSlim _slots = new(options.Value.MaxConcurrentRenders, options.Value.MaxConcurrentRenders);

        /// <summary>
        /// Waits for a free slot and returns it; disposing the returned object frees the slot (once, even when disposed twice).
        /// </summary>
        /// <param name="cancellationToken">Stops waiting when the client goes away (OperationCanceledException).</param>
        /// <returns>The slot.</returns>
        public async Task<IDisposable> EnterAsync(CancellationToken cancellationToken)
        {
            await _slots.WaitAsync(cancellationToken);
            return new Slot(_slots);
        }

        /// <summary>
        /// Releases the semaphore when the host stops.
        /// </summary>
        public void Dispose()
        {
            _slots.Dispose();
        }

        /// <summary>
        /// One held slot; frees it on the first Dispose.
        /// </summary>
        /// <param name="slots">The semaphore the slot was taken from.</param>
        private sealed class Slot(SemaphoreSlim slots): IDisposable
        {
            private int _released;

            /// <summary>
            /// Frees the slot the first time it is called.
            /// </summary>
            public void Dispose()
            {
                if (Interlocked.Exchange(ref _released, 1) == 0)
                {
                    slots.Release();
                }
            }
        }
    }
}
