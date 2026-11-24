namespace CatholicConnect.ParishAcutis.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of ILegacySyncService for the DioceseService and ParishService tests: records every call and answers Result (owner decisions O16 to O18).
    /// </summary>
    public sealed class FakeLegacySyncService: ILegacySyncService
    {
        /// <summary>Gets the calls made, as "SyncDioceseAsync:id:password" or "QueueAsync:Kind:id".</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets or sets the answer of every method (false simulates a failure).</summary>
        public bool Result { get; set; } = true;

        /// <summary>Records the call and answers Result.</summary>
        /// <param name="dioceseId">The diocese identifier.</param>
        /// <param name="password">The password passed on.</param>
        /// <returns>Result.</returns>
        public Task<bool> SyncDioceseAsync(int dioceseId, string? password)
        {
            Calls.Add($"{nameof(SyncDioceseAsync)}:{dioceseId}:{password}");
            return Task.FromResult(Result);
        }

        /// <summary>Records the call and answers Result.</summary>
        /// <param name="kind">What to copy.</param>
        /// <param name="entityId">The row identifier.</param>
        /// <returns>Result.</returns>
        public Task<bool> QueueAsync(LegacySyncKind kind, int entityId)
        {
            Calls.Add($"{nameof(QueueAsync)}:{kind}:{entityId}");
            return Task.FromResult(Result);
        }
    }

    /// <summary>
    /// Hand-written fake of ILegacySyncRepository: dioceses are set by the test; stored links and queue requests are recorded.
    /// </summary>
    public sealed class FakeLegacySyncRepository: ILegacySyncRepository
    {
        /// <summary>Gets the dioceses by id.</summary>
        public Dictionary<int, LegacySyncDioceseResult> Dioceses { get; } = [];

        /// <summary>Gets or sets the answer of SaveDioceseLinkAsync.</summary>
        public int DioceseLinkResult { get; set; } = 1;

        /// <summary>Gets the stored diocese links (diocese id, link).</summary>
        public List<(int DioceseId, LegacyDioceseLink Link)> SavedDioceseLinks { get; } = [];

        /// <summary>Gets the queue requests, as "Kind:entityId".</summary>
        public List<string> Enqueued { get; } = [];

        /// <summary>Gets the dioceses whose pending parishes were queued.</summary>
        public List<int> PendingParishDioceses { get; } = [];

        /// <summary>Gets or sets a value indicating whether every call throws (the exception path).</summary>
        public bool Throw { get; set; }

        /// <summary>Answers the diocese or null; throws when Throw.</summary>
        /// <param name="dioceseId">The diocese identifier.</param>
        /// <returns>The diocese or null.</returns>
        public Task<LegacySyncDioceseResult?> GetDioceseAsync(int dioceseId)
        {
            return Throw ? throw new InvalidOperationException("e2e") : Task.FromResult(Dioceses.GetValueOrDefault(dioceseId));
        }

        /// <summary>Records the request and answers 1; throws when Throw.</summary>
        /// <param name="kind">What to copy.</param>
        /// <param name="entityId">The row identifier.</param>
        /// <returns>1.</returns>
        public Task<int> EnqueueAsync(LegacySyncKind kind, int entityId)
        {
            if (Throw)
            {
                throw new InvalidOperationException("e2e");
            }

            Enqueued.Add($"{kind}:{entityId}");
            return Task.FromResult(1);
        }

        /// <summary>Records the diocese and answers 1.</summary>
        /// <param name="dioceseId">The diocese identifier.</param>
        /// <returns>1.</returns>
        public Task<int> EnqueuePendingParishesAsync(int dioceseId)
        {
            PendingParishDioceses.Add(dioceseId);
            return Task.FromResult(1);
        }

        /// <summary>Records the link and answers DioceseLinkResult.</summary>
        /// <param name="dioceseId">The diocese identifier.</param>
        /// <param name="link">The legacy ids.</param>
        /// <returns>DioceseLinkResult.</returns>
        public Task<int> SaveDioceseLinkAsync(int dioceseId, LegacyDioceseLink link)
        {
            SavedDioceseLinks.Add((dioceseId, link));
            return Task.FromResult(DioceseLinkResult);
        }
    }

    /// <summary>
    /// Hand-written fake of the shared ILegacyDioceseSyncClient: records the requests and answers what the test sets.
    /// </summary>
    public sealed class FakeLegacyDioceseSyncClient: ILegacyDioceseSyncClient
    {
        /// <summary>Gets or sets a value indicating whether the client is configured.</summary>
        public bool IsConfigured { get; set; } = true;

        /// <summary>Gets or sets the answer of CreateDioceseAsync (null = legacy failure).</summary>
        public LegacyDioceseLink? DioceseLink { get; set; } = new() { LegacyDioceseId = 501, LegacySiteLoginId = 601, LegacyUserId = 602 };

        /// <summary>Gets or sets the answer of CreateParishAsync (null = legacy failure).</summary>
        public int? ParishId { get; set; } = -701;

        /// <summary>Gets or sets the answer of the delete calls.</summary>
        public bool DeleteResult { get; set; } = true;

        /// <summary>Gets the diocese create requests.</summary>
        public List<LegacyDioceseCreateRequest> DioceseRequests { get; } = [];

        /// <summary>Gets the parish create requests.</summary>
        public List<LegacyParishCreateRequest> ParishRequests { get; } = [];

        /// <summary>Gets the delete calls, as "Diocese:id" or "Parish:dioceseId:parishId".</summary>
        public List<string> Deletes { get; } = [];

        /// <summary>Records the request and answers DioceseLink.</summary>
        /// <param name="request">The request.</param>
        /// <param name="cancellationToken">Not used.</param>
        /// <returns>DioceseLink.</returns>
        public Task<LegacyDioceseLink?> CreateDioceseAsync(LegacyDioceseCreateRequest request, CancellationToken cancellationToken = default)
        {
            DioceseRequests.Add(request);
            return Task.FromResult(DioceseLink);
        }

        /// <summary>Records the call and answers DeleteResult.</summary>
        /// <param name="legacyDioceseId">The legacy diocese id.</param>
        /// <param name="cancellationToken">Not used.</param>
        /// <returns>DeleteResult.</returns>
        public Task<bool> DeleteDioceseAsync(int legacyDioceseId, CancellationToken cancellationToken = default)
        {
            Deletes.Add($"Diocese:{legacyDioceseId}");
            return Task.FromResult(DeleteResult);
        }

        /// <summary>Records the request and answers ParishId.</summary>
        /// <param name="request">The request.</param>
        /// <param name="cancellationToken">Not used.</param>
        /// <returns>ParishId.</returns>
        public Task<int?> CreateParishAsync(LegacyParishCreateRequest request, CancellationToken cancellationToken = default)
        {
            ParishRequests.Add(request);
            return Task.FromResult(ParishId);
        }

        /// <summary>Records the call and answers DeleteResult.</summary>
        /// <param name="legacyDioceseId">The legacy diocese id.</param>
        /// <param name="legacyParishId">The legacy parish id.</param>
        /// <param name="cancellationToken">Not used.</param>
        /// <returns>DeleteResult.</returns>
        public Task<bool> DeleteParishAsync(int legacyDioceseId, int legacyParishId, CancellationToken cancellationToken = default)
        {
            Deletes.Add($"Parish:{legacyDioceseId}:{legacyParishId}");
            return Task.FromResult(DeleteResult);
        }

        /// <summary>Gets or sets the answer of the update calls (false = legacy refusal).</summary>
        public bool UpdateResult { get; set; } = true;

        /// <summary>Gets or sets the answer of SyncUserAsync (null = legacy failure).</summary>
        public LegacyUserLink? UserLink { get; set; } = new() { LegacySiteLoginId = 801, LegacyUserId = 901 };

        /// <summary>Gets or sets the answer of DisableUserAsync.</summary>
        public bool DisableResult { get; set; } = true;

        /// <summary>Gets the diocese update requests.</summary>
        public List<LegacyDioceseUpdateRequest> DioceseUpdates { get; } = [];

        /// <summary>Gets the parish update requests.</summary>
        public List<LegacyParishUpdateRequest> ParishUpdates { get; } = [];

        /// <summary>Gets the user sync requests.</summary>
        public List<LegacyUserSyncRequest> UserRequests { get; } = [];

        /// <summary>Gets the disable calls, as "legacyDioceseId:legacySiteLoginId".</summary>
        public List<string> Disables { get; } = [];

        /// <summary>Records the request and answers UpdateResult.</summary>
        /// <param name="request">The request.</param>
        /// <param name="cancellationToken">Not used.</param>
        /// <returns>UpdateResult.</returns>
        public Task<bool> UpdateDioceseAsync(LegacyDioceseUpdateRequest request, CancellationToken cancellationToken = default)
        {
            DioceseUpdates.Add(request);
            return Task.FromResult(UpdateResult);
        }

        /// <summary>Records the request and answers UpdateResult.</summary>
        /// <param name="request">The request.</param>
        /// <param name="cancellationToken">Not used.</param>
        /// <returns>UpdateResult.</returns>
        public Task<bool> UpdateParishAsync(LegacyParishUpdateRequest request, CancellationToken cancellationToken = default)
        {
            ParishUpdates.Add(request);
            return Task.FromResult(UpdateResult);
        }

        /// <summary>Records the request and answers UserLink.</summary>
        /// <param name="request">The request.</param>
        /// <param name="cancellationToken">Not used.</param>
        /// <returns>UserLink.</returns>
        public Task<LegacyUserLink?> SyncUserAsync(LegacyUserSyncRequest request, CancellationToken cancellationToken = default)
        {
            UserRequests.Add(request);
            return Task.FromResult(UserLink);
        }

        /// <summary>Records the call and answers DisableResult.</summary>
        /// <param name="legacyDioceseId">The legacy diocese id.</param>
        /// <param name="legacySiteLoginId">The SiteLoginID.</param>
        /// <param name="cancellationToken">Not used.</param>
        /// <returns>DisableResult.</returns>
        public Task<bool> DisableUserAsync(int legacyDioceseId, int legacySiteLoginId, CancellationToken cancellationToken = default)
        {
            Disables.Add($"{legacyDioceseId}:{legacySiteLoginId}");
            return Task.FromResult(DisableResult);
        }
    }
}
