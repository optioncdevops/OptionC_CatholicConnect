namespace CatholicConnect.ParishAcutis.Infrastructure.Interfaces.LegacySync
{
    /// <summary>
    /// Data access of the legacy sync of the Acutis screens (owner decisions O16 to O18): what a new legacy diocese is created from, its link (script 156), and
    /// the background queue dbo.LegacySyncQueue (script 157).
    /// </summary>
    public interface ILegacySyncRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one diocese (also a deleted one) with its administrator and its legacy link.
        /// </summary>
        /// <param name="dioceseId">The diocese identifier.</param>
        /// <returns>The diocese, or null when there is no such diocese.</returns>
        Task<LegacySyncDioceseResult?> GetDioceseAsync(int dioceseId);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Asks for a copy: the waiting queue row of that kind and row becomes due again, or a new row is added.
        /// </summary>
        /// <param name="kind">What to copy.</param>
        /// <param name="entityId">The diocese or parish identifier.</param>
        /// <returns>The rows changed (1).</returns>
        Task<int> EnqueueAsync(LegacySyncKind kind, int entityId);

        /// <summary>
        /// Queues every live main parish of the diocese without a legacy link and without a waiting row.
        /// </summary>
        /// <param name="dioceseId">The diocese identifier.</param>
        /// <returns>The number of rows added.</returns>
        Task<int> EnqueuePendingParishesAsync(int dioceseId);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Stores the legacy link of a live diocese that has none, with the administrator's own legacy login.
        /// </summary>
        /// <param name="dioceseId">The diocese identifier.</param>
        /// <param name="link">The legacy diocese id and the administrator's legacy login (SiteLoginID and user row).</param>
        /// <returns>1 stored, 0 not stored (no such live diocese or already linked), -1 the legacy diocese or login belongs to another row.</returns>
        Task<int> SaveDioceseLinkAsync(int dioceseId, LegacyDioceseLink link);

        #endregion PUT Methods
    }
}
