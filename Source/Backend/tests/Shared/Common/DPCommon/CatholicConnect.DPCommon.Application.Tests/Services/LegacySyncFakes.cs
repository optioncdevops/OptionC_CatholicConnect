namespace CatholicConnect.DPCommon.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of ILegacySyncRepository for the DPCommon legacy sync tests (owner decisions O16 to O18): rows are set by the test; every write is
    /// recorded.
    /// </summary>
    public sealed class FakeLegacySyncRepository: ILegacySyncRepository
    {
        /// <summary>Gets the dioceses by id.</summary>
        public Dictionary<int, LegacySyncDioceseResult> Dioceses { get; } = [];

        /// <summary>Gets the parishes by id.</summary>
        public Dictionary<int, LegacySyncParishResult> Parishes { get; } = [];

        /// <summary>Gets the accounts by id.</summary>
        public Dictionary<int, LegacySyncUserResult> Users { get; } = [];

        /// <summary>Gets or sets the removed-account logins answered by GetRemovedUsersAsync.</summary>
        public List<LegacySyncRemovedUserResult> RemovedUsers { get; set; } = [];

        /// <summary>Gets or sets the queue rows answered by ClaimAsync.</summary>
        public List<LegacySyncQueueItemResult> DueItems { get; set; } = [];

        /// <summary>Gets or sets the answer of SaveDioceseLinkAsync.</summary>
        public int DioceseLinkResult { get; set; } = 1;

        /// <summary>Gets or sets the answer of SaveParishLinkAsync.</summary>
        public int ParishLinkResult { get; set; } = 1;

        /// <summary>Gets or sets the answer of SaveUserLinkAsync.</summary>
        public int UserLinkResult { get; set; } = 1;

        /// <summary>Gets the stored diocese links (diocese id, link).</summary>
        public List<(int DioceseId, LegacyDioceseLink Link)> SavedDioceseLinks { get; } = [];

        /// <summary>Gets the stored parish links (parish id, legacy parish id).</summary>
        public List<(int ParishId, int LegacyParishId)> SavedParishLinks { get; } = [];

        /// <summary>Gets the stored account logins (account id, legacy diocese id, login).</summary>
        public List<(int UserId, int LegacyDioceseId, LegacyUserLink Link)> SavedUserLinks { get; } = [];

        /// <summary>Gets the logins marked disabled, as "userId:legacySiteLoginId".</summary>
        public List<string> DisabledUsers { get; } = [];

        /// <summary>Gets the queue requests, as "Kind:entityId".</summary>
        public List<string> Enqueued { get; } = [];

        /// <summary>Gets the dioceses whose pending parishes were queued.</summary>
        public List<int> PendingParishDioceses { get; } = [];

        /// <summary>Gets the completed queue rows, as "id:version".</summary>
        public List<string> Completed { get; } = [];

        /// <summary>Gets the failed queue rows.</summary>
        public List<LegacySyncQueueFailureDTO> Failures { get; } = [];

        /// <summary>Gets the arguments of the last claim (max rows, lock seconds).</summary>
        public (int MaxRows, int LockSeconds)? LastClaim { get; private set; }

        /// <summary>Gets or sets a value indicating whether every call throws (the exception path).</summary>
        public bool Throw { get; set; }

        /// <summary>Gets or sets the queue row whose CompleteAsync throws (a failure of one row of a batch); 0 for none.</summary>
        public long ThrowOnCompleteId { get; set; }

        /// <summary>Answers the diocese or null.</summary>
        /// <param name="dioceseId">The diocese identifier.</param>
        /// <returns>The diocese or null.</returns>
        public Task<LegacySyncDioceseResult?> GetDioceseAsync(int dioceseId)
        {
            return Throw ? throw new InvalidOperationException("e2e") : Task.FromResult(Dioceses.GetValueOrDefault(dioceseId));
        }

        /// <summary>Answers the parish or null.</summary>
        /// <param name="parishId">The parish identifier.</param>
        /// <returns>The parish or null.</returns>
        public Task<LegacySyncParishResult?> GetParishAsync(int parishId)
        {
            return Throw ? throw new InvalidOperationException("e2e") : Task.FromResult(Parishes.GetValueOrDefault(parishId));
        }

        /// <summary>Answers the account or null.</summary>
        /// <param name="userId">The account identifier.</param>
        /// <returns>The account or null.</returns>
        public Task<LegacySyncUserResult?> GetUserAsync(int userId)
        {
            return Throw ? throw new InvalidOperationException("e2e") : Task.FromResult(Users.GetValueOrDefault(userId));
        }

        /// <summary>Answers RemovedUsers, at most maxRows.</summary>
        /// <param name="maxRows">The most rows.</param>
        /// <returns>The logins.</returns>
        public Task<List<LegacySyncRemovedUserResult>> GetRemovedUsersAsync(int maxRows)
        {
            return Throw ? throw new InvalidOperationException("e2e") : Task.FromResult(RemovedUsers.Take(maxRows).ToList());
        }

        /// <summary>Records the request and answers 1.</summary>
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

        /// <summary>Records the diocese and answers 2.</summary>
        /// <param name="dioceseId">The diocese identifier.</param>
        /// <returns>2.</returns>
        public Task<int> EnqueuePendingParishesAsync(int dioceseId)
        {
            if (Throw)
            {
                throw new InvalidOperationException("e2e");
            }

            PendingParishDioceses.Add(dioceseId);
            return Task.FromResult(2);
        }

        /// <summary>Records the claim and answers DueItems, at most maxRows.</summary>
        /// <param name="maxRows">The most rows.</param>
        /// <param name="lockSeconds">The claim length.</param>
        /// <returns>The rows.</returns>
        public Task<List<LegacySyncQueueItemResult>> ClaimAsync(int maxRows, int lockSeconds)
        {
            if (Throw)
            {
                throw new InvalidOperationException("e2e");
            }

            LastClaim = (maxRows, lockSeconds);
            return Task.FromResult(DueItems.Take(maxRows).ToList());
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

        /// <summary>Records the link and answers ParishLinkResult.</summary>
        /// <param name="parishId">The parish identifier.</param>
        /// <param name="legacyParishId">The legacy parish id.</param>
        /// <returns>ParishLinkResult.</returns>
        public Task<int> SaveParishLinkAsync(int parishId, int legacyParishId)
        {
            SavedParishLinks.Add((parishId, legacyParishId));
            return Task.FromResult(ParishLinkResult);
        }

        /// <summary>Records the login and answers UserLinkResult.</summary>
        /// <param name="userId">The account identifier.</param>
        /// <param name="legacyDioceseId">The legacy diocese id.</param>
        /// <param name="link">The login.</param>
        /// <returns>UserLinkResult.</returns>
        public Task<int> SaveUserLinkAsync(int userId, int legacyDioceseId, LegacyUserLink link)
        {
            SavedUserLinks.Add((userId, legacyDioceseId, link));
            return Task.FromResult(UserLinkResult);
        }

        /// <summary>Records the login and answers 1.</summary>
        /// <param name="userId">The account identifier.</param>
        /// <param name="legacySiteLoginId">The SiteLoginID.</param>
        /// <returns>1.</returns>
        public Task<int> SetUserDisabledAsync(int userId, int legacySiteLoginId)
        {
            DisabledUsers.Add($"{userId}:{legacySiteLoginId}");
            return Task.FromResult(1);
        }

        /// <summary>Records the row and answers 1.</summary>
        /// <param name="id">The queue row identifier.</param>
        /// <param name="version">The claimed version.</param>
        /// <returns>1.</returns>
        public Task<int> CompleteAsync(long id, int version)
        {
            if (id == ThrowOnCompleteId)
            {
                throw new InvalidOperationException("e2e");
            }

            Completed.Add($"{id}:{version}");
            return Task.FromResult(1);
        }

        /// <summary>Records the failure and answers 1.</summary>
        /// <param name="failure">The failure.</param>
        /// <returns>1.</returns>
        public Task<int> FailAsync(LegacySyncQueueFailureDTO failure)
        {
            ArgumentNullException.ThrowIfNull(failure);
            Failures.Add(failure);
            return Task.FromResult(1);
        }
    }

    /// <summary>
    /// Hand-written fake of ILegacySyncService for the processor tests: records the calls and answers Outcome.
    /// </summary>
    public sealed class FakeLegacySyncService: ILegacySyncService
    {
        /// <summary>Gets the calls made, as "Method:id".</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets or sets the outcome of every queue operation.</summary>
        public LegacySyncOutcome Outcome { get; set; } = LegacySyncOutcome.Done;

        /// <summary>Records the call and answers Outcome.</summary>
        /// <param name="dioceseId">The diocese identifier.</param>
        /// <returns>Outcome.</returns>
        public Task<LegacySyncOutcome> SyncDioceseAsync(int dioceseId)
        {
            Calls.Add($"{nameof(SyncDioceseAsync)}:{dioceseId}");
            return Task.FromResult(Outcome);
        }

        /// <summary>Records the call and answers Outcome.</summary>
        /// <param name="parishId">The parish identifier.</param>
        /// <returns>Outcome.</returns>
        public Task<LegacySyncOutcome> SyncParishAsync(int parishId)
        {
            Calls.Add($"{nameof(SyncParishAsync)}:{parishId}");
            return Task.FromResult(Outcome);
        }

        /// <summary>Records the call and answers 0.</summary>
        /// <param name="userId">The account identifier.</param>
        /// <returns>0.</returns>
        public Task<int?> SyncUserAsync(int userId)
        {
            Calls.Add($"{nameof(SyncUserAsync)}:{userId}");
            return Task.FromResult<int?>(0);
        }

        /// <summary>Records the call and answers 3.</summary>
        /// <returns>3.</returns>
        public Task<int> DisableRemovedUsersAsync()
        {
            Calls.Add(nameof(DisableRemovedUsersAsync));
            return Task.FromResult(3);
        }

        /// <summary>Records the call and answers Outcome.</summary>
        /// <param name="dioceseId">The diocese identifier.</param>
        /// <returns>Outcome.</returns>
        public Task<LegacySyncOutcome> DeleteDioceseAsync(int dioceseId)
        {
            Calls.Add($"{nameof(DeleteDioceseAsync)}:{dioceseId}");
            return Task.FromResult(Outcome);
        }

        /// <summary>Records the call and answers Outcome.</summary>
        /// <param name="parishId">The parish identifier.</param>
        /// <returns>Outcome.</returns>
        public Task<LegacySyncOutcome> DeleteParishAsync(int parishId)
        {
            Calls.Add($"{nameof(DeleteParishAsync)}:{parishId}");
            return Task.FromResult(Outcome);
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
