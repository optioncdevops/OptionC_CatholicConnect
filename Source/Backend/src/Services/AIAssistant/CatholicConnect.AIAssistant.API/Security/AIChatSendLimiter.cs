namespace CatholicConnect.AIAssistant.API.Security
{
    /// <summary>
    /// The limiter of one user for sending chat messages: at most <c>maxConcurrent</c> messages in flight at the same moment AND at most <c>sendsPerMinute</c> messages in one fixed minute. It holds
    /// two framework limiters (a concurrency limiter and a fixed window limiter, neither with a queue) and grants a permit only when both grant one; the concurrency permit is held until the lease
    /// is disposed, which the rate limiting middleware does when the response is complete. A refused attempt does not use up a window permit when the concurrency limit was the reason.
    /// </summary>
    /// <param name="maxConcurrent">The most messages one user may have in flight (1 or more).</param>
    /// <param name="sendsPerMinute">The most messages one user may send in one minute (1 or more).</param>
    public sealed class AIChatSendLimiter(int maxConcurrent, int sendsPerMinute): RateLimiter
    {
        private readonly ConcurrencyLimiter _concurrency = new(new ConcurrencyLimiterOptions { PermitLimit = maxConcurrent, QueueLimit = 0 });
        private readonly FixedWindowRateLimiter _window = new(new FixedWindowRateLimiterOptions { PermitLimit = sendsPerMinute, Window = TimeSpan.FromSeconds(AIChatRateLimit.WindowSeconds), QueueLimit = 0 });

        /// <summary>
        /// Gets how long both limiters have been idle, or null while a message is in flight.
        /// </summary>
        public override TimeSpan? IdleDuration => _concurrency.IdleDuration is { } concurrencyIdle && _window.IdleDuration is { } windowIdle ? (concurrencyIdle < windowIdle ? concurrencyIdle : windowIdle) : null;

        /// <summary>
        /// Gets the statistics of the concurrency limiter.
        /// </summary>
        /// <returns>The statistics.</returns>
        public override RateLimiterStatistics? GetStatistics()
        {
            return _concurrency.GetStatistics();
        }

        /// <summary>
        /// Tries to take a concurrency permit and a window permit.
        /// </summary>
        /// <param name="permitCount">The number of permits (1 for a message).</param>
        /// <returns>A lease that is acquired when both limiters granted the permit; the failing lease of the limiter that refused otherwise.</returns>
        protected override RateLimitLease AttemptAcquireCore(int permitCount)
        {
            var inFlight = _concurrency.AttemptAcquire(permitCount);
            if (!inFlight.IsAcquired)
            {
                return inFlight;
            }

            var inMinute = _window.AttemptAcquire(permitCount);
            if (!inMinute.IsAcquired)
            {
                inFlight.Dispose();
                return inMinute;
            }

            return new AIChatSendLease(inFlight);
        }

        /// <summary>
        /// Takes the permits at once: neither limiter queues, so there is nothing to wait for.
        /// </summary>
        /// <param name="permitCount">The number of permits (1 for a message).</param>
        /// <param name="cancellationToken">The cancellation token (not used: nothing waits).</param>
        /// <returns>The lease of <see cref="AttemptAcquireCore"/>.</returns>
        protected override ValueTask<RateLimitLease> AcquireAsyncCore(int permitCount, CancellationToken cancellationToken)
        {
            return ValueTask.FromResult(AttemptAcquireCore(permitCount));
        }

        /// <summary>
        /// Disposes both limiters.
        /// </summary>
        /// <param name="disposing">True when called from Dispose.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _concurrency.Dispose();
                _window.Dispose();
            }

            base.Dispose(disposing);
        }
    }

    /// <summary>
    /// The lease of an acquired chat send: it holds the concurrency permit and gives it back when disposed.
    /// </summary>
    /// <param name="concurrencyLease">The concurrency lease to release at the end.</param>
    public sealed class AIChatSendLease(RateLimitLease concurrencyLease): RateLimitLease
    {
        /// <summary>
        /// Gets a value indicating whether the permit was granted: always true for this lease.
        /// </summary>
        public override bool IsAcquired => true;

        /// <summary>
        /// Gets the metadata names: none.
        /// </summary>
        public override IEnumerable<string> MetadataNames => [];

        /// <summary>
        /// Looks up a metadata value: there is none.
        /// </summary>
        /// <param name="metadataName">The metadata name.</param>
        /// <param name="metadata">The value; always null.</param>
        /// <returns>False.</returns>
        public override bool TryGetMetadata(string metadataName, out object? metadata)
        {
            metadata = null;
            return false;
        }

        /// <summary>
        /// Gives the concurrency permit back.
        /// </summary>
        /// <param name="disposing">True when called from Dispose.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                concurrencyLease.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}
