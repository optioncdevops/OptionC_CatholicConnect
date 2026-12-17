namespace CatholicConnect.Diocese.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of ILegacyDioceseReader: answers the configured school groups (null for a legacy failure) or throws the configured exception,
    /// and records the call.
    /// </summary>
    public sealed class FakeLegacyDioceseReader: ILegacyDioceseReader
    {
        /// <summary>Gets or sets the groups answered; null stands for a legacy answer that is a failure.</summary>
        public List<LegacySchoolGroupResult>? Groups { get; set; } = [];

        /// <summary>Gets or sets the exception thrown instead of an answer, or null.</summary>
        public Exception? Throws { get; set; }

        /// <summary>Gets the call target of the last call.</summary>
        public LegacyForwardResult? LastTarget { get; private set; }

        /// <summary>Records the call and answers the configured groups or throws.</summary>
        /// <param name="target">The allowed call.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>The configured groups.</returns>
        public Task<List<LegacySchoolGroupResult>?> GetSchoolGroupsAsync(LegacyForwardResult target, CancellationToken cancellationToken)
        {
            LastTarget = target;
            return Throws is null ? Task.FromResult(Groups) : throw Throws;
        }
    }
}
