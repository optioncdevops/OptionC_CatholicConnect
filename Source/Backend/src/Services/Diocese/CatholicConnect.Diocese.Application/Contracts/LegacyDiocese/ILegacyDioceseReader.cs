namespace CatholicConnect.Diocese.Application.Contracts.LegacyDiocese
{
    /// <summary>
    /// Reads from the legacy OptionC Diocese API on the server's own behalf (not a forwarded call of the browser), as the diocese's legacy user,
    /// for a check that needs legacy data before a write is forwarded. Implemented in the API project next to the forwarder.
    /// </summary>
    public interface ILegacyDioceseReader
    {
        /// <summary>
        /// Reads the school groups of the caller's legacy diocese (legacy SchoolGroup/GetSchoolGroupListPage).
        /// </summary>
        /// <param name="target">The allowed call whose legacy diocese and login are used.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>The groups (empty when the diocese has none), or null when the legacy API answered with a failure.</returns>
        /// <exception cref="HttpRequestException">The legacy API could not be reached.</exception>
        Task<List<LegacySchoolGroupResult>?> GetSchoolGroupsAsync(LegacyForwardResult target, CancellationToken cancellationToken);
    }
}
