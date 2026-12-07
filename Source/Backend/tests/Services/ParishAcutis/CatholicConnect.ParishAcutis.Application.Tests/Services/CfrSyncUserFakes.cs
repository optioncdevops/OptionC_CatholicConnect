namespace CatholicConnect.ParishAcutis.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of ICfrSyncUserRepository: answers the configured pending users per kind and records the queries and the saved results.
    /// </summary>
    public sealed class FakeCfrSyncUserRepository: ICfrSyncUserRepository
    {
        /// <summary>Gets the users answered for the Diocese page.</summary>
        public List<CfrSyncUserItemResult> DiocesePending { get; } = [];

        /// <summary>Gets the users answered for the Parish page.</summary>
        public List<CfrSyncUserItemResult> ParishPending { get; } = [];

        /// <summary>Gets the queries received, in order.</summary>
        public List<CfrSyncUserQueryDTO> Queries { get; } = [];

        /// <summary>Gets the results saved, in order.</summary>
        public List<CfrSyncUserResultDTO> Saved { get; } = [];

        /// <summary>Gets or sets a value indicating whether the first save throws.</summary>
        public bool SaveThrows { get; set; }

        /// <summary>Answers the users configured for the kind of the query.</summary>
        /// <param name="query">The kind, the batch size and the attempt limit.</param>
        /// <returns>The configured users.</returns>
        public Task<List<CfrSyncUserItemResult>> GetPendingCfrSyncUsersAsync(CfrSyncUserQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            Queries.Add(query);
            return Task.FromResult(query.Kind == CfrSyncKind.Diocese ? DiocesePending : ParishPending);
        }

        /// <summary>Records the result of a push.</summary>
        /// <param name="input">The result.</param>
        /// <returns>1.</returns>
        public Task<int> SaveCfrSyncUserResultAsync(CfrSyncUserResultDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            if (SaveThrows)
            {
                SaveThrows = false;
                throw new InvalidOperationException("test");
            }

            Saved.Add(input);
            return Task.FromResult(1);
        }
    }
}
