namespace CatholicConnect.Diocese.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of IParishNotificationRepository: answers with the configured values, counts the calls, remembers the last query and can throw.
    /// </summary>
    public sealed class FakeParishNotificationRepository: IParishNotificationRepository
    {
        /// <summary>Gets or sets the notification answered by GetParishNotificationByIdAsync.</summary>
        public ParishNotificationResult? Notification { get; set; }

        /// <summary>Gets or sets the value answered by AddParishNotificationAsync (new id or negative status).</summary>
        public int AddResult { get; set; } = 1;

        /// <summary>Gets or sets the status answered by CancelParishNotificationAsync.</summary>
        public ParishNotificationSaveStatus Status { get; set; } = ParishNotificationSaveStatus.Done;

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the last list query.</summary>
        public ParishNotificationQueryDTO? LastQuery { get; private set; }

        /// <summary>Returns an empty page with the query's paging.</summary>
        /// <param name="query">The query.</param>
        /// <returns>An empty page.</returns>
        public Task<PagedResult<ParishNotificationSummaryResult>> GetParishNotificationListAsync(ParishNotificationQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            Calls++;
            LastQuery = query;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(new PagedResult<ParishNotificationSummaryResult> { PageNumber = query.PageNumber, PageSize = query.PageSize });
        }

        /// <summary>Returns the configured notification.</summary>
        /// <param name="id">Ignored.</param>
        /// <returns>The configured notification.</returns>
        public Task<ParishNotificationResult?> GetParishNotificationByIdAsync(int id)
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Notification);
        }

        /// <summary>Returns one vicariate and two parishes.</summary>
        /// <returns>The options.</returns>
        public Task<ParishNotificationOptionsResult> GetParishNotificationOptionsAsync()
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(new ParishNotificationOptionsResult
            {
                Vicariates = [new ParishNotificationVicariateOptionResult { Id = 3, Name = "North" }],
                Parishes = [new ParishNotificationParishOptionResult { Id = 4, Name = "St Anne", VicariateId = 3 }, new ParishNotificationParishOptionResult { Id = 5, Name = "St Mark" }]
            });
        }

        /// <summary>Returns the configured add result.</summary>
        /// <param name="input">Ignored.</param>
        /// <returns>The configured add result.</returns>
        public Task<int> AddParishNotificationAsync(ParishNotificationDTO input)
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(AddResult);
        }

        /// <summary>Returns the configured status.</summary>
        /// <param name="input">Ignored.</param>
        /// <returns>The configured status.</returns>
        public Task<ParishNotificationSaveStatus> CancelParishNotificationAsync(ParishNotificationCancelDTO input)
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Status);
        }
    }
}
