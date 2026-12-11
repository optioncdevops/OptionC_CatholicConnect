namespace CatholicConnect.EDCommon.Application.Tests
{
    /// <summary>
    /// Hand-written fake of ICfrSyncRepository: answers with the values a test sets, applies the source rules of dbo.usp_CfrSync_Manage ActionId 3 to its users and
    /// records the audit rows, the saves and the source queries it was given.
    /// </summary>
    public sealed class FakeCfrSyncRepository: ICfrSyncRepository
    {
        /// <summary>Gets or sets the overview answered by GetCfrSyncStatusAsync (null = the organisation does not exist); a save of the switch updates its enabled flags like the procedure does.</summary>
        public CfrSyncOverviewResult? Overview { get; set; } = new() { HasPrimaryAdmin = true, HasEventAccess = true, HasDonorAccess = true, AdminName = "Ann Lee" };

        /// <summary>Gets or sets the organisation row answered by GetCfrSyncSourceAsync (null = the organisation does not exist).</summary>
        public CfrOrganizationSourceResult? Organization { get; set; } = new() { OrganizationId = 12, OrganizationName = "Org" };

        /// <summary>Gets or sets the eligible users of the organisation, the first one flagged as primary administrator.</summary>
        public List<CfrUserSourceResult> Users { get; set; } = [new() { UserId = 34, OrganizationId = 12, FirstName = "Ann", LastName = "Lee", LoginEmail = "ann@example.org", IsPrimaryAdmin = true }];

        /// <summary>Gets or sets the page answered by GetCfrSyncListAsync.</summary>
        public PagedResult<CfrSyncListRowResult> Page { get; set; } = new() { Items = [new CfrSyncListRowResult { EntityType = CfrSyncConstants.OrganizationEntity, Identifier = "12", Status = "Success" }], TotalCount = 1, PageNumber = 1, PageSize = 20 };

        /// <summary>Gets or sets the outcome answered by UpdateCfrEnabledAsync.</summary>
        public CfrSyncSaveResult Outcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets a value indicating whether every read and save throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets or sets a value indicating whether writing an audit row throws.</summary>
        public bool AuditThrows { get; set; }

        /// <summary>Gets the source queries received, in order.</summary>
        public List<CfrSourceQueryDTO> SourceQueries { get; } = [];

        /// <summary>Gets the list queries received.</summary>
        public List<CfrSyncListQueryDTO> ListQueries { get; } = [];

        /// <summary>Gets the switches saved.</summary>
        public List<CfrEnableDTO> Saved { get; } = [];

        /// <summary>Gets the audit rows written.</summary>
        public List<CfrAuditDTO> Audit { get; } = [];

        /// <summary>Returns the configured overview; a test that sets only the combined flags (IsEnabled, HasBeenMigrated) gets both products enabled and migrated, as the procedure reports for an organisation enabled before the per-product switch.</summary>
        /// <param name="organizationId">The organisation.</param>
        /// <returns>The configured overview.</returns>
        public Task<CfrSyncOverviewResult?> GetCfrSyncStatusAsync(int organizationId)
        {
            if (Overview is not null && !Overview.IsEventEnabled && !Overview.IsDonorEnabled && (Overview.IsEnabled || Overview.HasBeenMigrated))
            {
                Overview.IsEventEnabled = true;
                Overview.IsDonorEnabled = true;
            }

            if (Overview is not null && !Overview.EventMigrated && !Overview.DonorMigrated && Overview.HasBeenMigrated)
            {
                Overview.EventMigrated = true;
                Overview.DonorMigrated = true;
            }

            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Overview);
        }

        /// <summary>Records the query and returns the configured page.</summary>
        /// <param name="query">The organisation, paging, search and sort.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<CfrSyncListRowResult>> GetCfrSyncListAsync(CfrSyncListQueryDTO query)
        {
            ListQueries.Add(query);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Page);
        }

        /// <summary>Records the query and returns the organisation and the users the procedure would return for it.</summary>
        /// <param name="query">The organisation and which users to read.</param>
        /// <returns>The source data.</returns>
        public Task<CfrSyncSourceResult> GetCfrSyncSourceAsync(CfrSourceQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            SourceQueries.Add(query);
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            var users = query.UserId is not null
                ? Users.Where(user => user.UserId == query.UserId)
                : (query.PrimaryOnly ? Users.Where(user => user.IsPrimaryAdmin) : Users);
            return Task.FromResult(new CfrSyncSourceResult { Organization = Organization, Users = [.. users.Take(query.BatchSize)] });
        }

        /// <summary>Records the audit row and returns a done outcome.</summary>
        /// <param name="input">The audit row.</param>
        /// <returns>The done outcome.</returns>
        public Task<CfrSyncSaveResult> AddCfrAuditAsync(CfrAuditDTO input)
        {
            Audit.Add(input);
            return AuditThrows ? throw new InvalidOperationException("test") : Task.FromResult(new CfrSyncSaveResult { Result = 1 });
        }

        /// <summary>Records the switch and returns the configured outcome.</summary>
        /// <param name="input">The switch.</param>
        /// <returns>The configured outcome.</returns>
        public Task<CfrSyncSaveResult> UpdateCfrEnabledAsync(CfrEnableDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            Saved.Add(input);
            if (!Throws && Overview is not null)
            {
                if (input.ProductId is null or 1)
                {
                    Overview.IsEventEnabled = input.IsEnabled;
                }

                if (input.ProductId is null or 2)
                {
                    Overview.IsDonorEnabled = input.IsEnabled;
                }

                Overview.IsEnabled = Overview.IsEventEnabled || Overview.IsDonorEnabled;
            }

            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }
    }

    /// <summary>
    /// Hand-written fake of ICfrSyncClient: answers each request with the next configured answer (success when none is left) and records the requests.
    /// </summary>
    public sealed class FakeCfrSyncClient: ICfrSyncClient
    {
        /// <summary>Gets or sets a value indicating whether CFR.Sync counts as configured.</summary>
        public bool Configured { get; set; } = true;

        /// <summary>Gets or sets a value indicating whether every request throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the answers handed out in order.</summary>
        public Queue<CfrSyncHttpResult> Answers { get; } = new();

        /// <summary>Gets the requests sent: method, path and the JSON text of the body.</summary>
        public List<(HttpMethod Method, string Path, string Body, EDApp Product)> Requests { get; } = [];

        /// <summary>Gets a value indicating whether CFR.Sync counts as configured.</summary>
        public bool IsConfigured => Configured;

        /// <summary>Tells whether one product counts as configured (all of them when Configured is true, none otherwise).</summary>
        /// <param name="product">The CFR product.</param>
        /// <returns>True when Configured is true.</returns>
        public bool IsConfiguredFor(EDApp product)
        {
            return Configured;
        }

        /// <summary>Records the request and returns the next answer.</summary>
        /// <param name="product">The CFR product the request goes to.</param>
        /// <param name="method">The HTTP method.</param>
        /// <param name="pathAndQuery">The path.</param>
        /// <param name="payload">The body.</param>
        /// <returns>The next answer, or a 200 with the outcome Created.</returns>
        public Task<CfrSyncHttpResult> SendAsync(EDApp product, HttpMethod method, string pathAndQuery, object payload)
        {
            Requests.Add((method, pathAndQuery, System.Text.Json.JsonSerializer.Serialize(payload), product));
            return Throws ? throw new HttpRequestException("test") : Task.FromResult(Answers.Count > 0 ? Answers.Dequeue() : new CfrSyncHttpResult { Success = true, StatusCode = 200, Outcome = "Created" });
        }
    }

    /// <summary>
    /// The signed-in users of the CFR sync tests.
    /// </summary>
    public static class TestUsers
    {
        /// <summary>Returns a signed-in SuperAdmin.</summary>
        /// <returns>The user context.</returns>
        public static UserContextData SuperAdmin()
        {
            return new UserContextData { UserId = 7, OrganizationId = 1, RoleId = 1 };
        }

        /// <summary>Returns a request without a user.</summary>
        /// <returns>The empty user context.</returns>
        public static UserContextData Anonymous()
        {
            return new UserContextData();
        }
    }
}
