namespace CatholicConnect.Diocese.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of IMinistryGroupRepository: answers with the configured values, records the last query, counts the calls and can throw.
    /// </summary>
    public sealed class FakeMinistryGroupRepository: IMinistryGroupRepository
    {
        /// <summary>Gets or sets the header answered by GetGroupAsync.</summary>
        public MinistryGroupResult? Group { get; set; }

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the last query received.</summary>
        public PagedQueryDTO? LastQuery { get; private set; }

        /// <summary>Returns an empty page with the query's paging.</summary>
        /// <param name="query">The query.</param>
        /// <returns>An empty page.</returns>
        public Task<PagedResult<MinistryGroupSummaryResult>> GetMyGroupsAsync(MinistryGroupQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            Calls++;
            LastQuery = query;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(new PagedResult<MinistryGroupSummaryResult> { PageNumber = query.PageNumber, PageSize = query.PageSize });
        }

        /// <summary>Returns the configured header.</summary>
        /// <param name="ministryId">Ignored.</param>
        /// <returns>The configured header.</returns>
        public Task<MinistryGroupResult?> GetGroupAsync(int ministryId)
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Group);
        }

        /// <summary>Returns an empty page with the query's paging.</summary>
        /// <param name="query">The query.</param>
        /// <returns>An empty page.</returns>
        public Task<PagedResult<MinistryGroupMemberResult>> GetMembersAsync(MinistryGroupDetailQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            Calls++;
            LastQuery = query;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(new PagedResult<MinistryGroupMemberResult> { PageNumber = query.PageNumber, PageSize = query.PageSize });
        }

        /// <summary>Returns an empty page with the query's paging.</summary>
        /// <param name="query">The query.</param>
        /// <returns>An empty page.</returns>
        public Task<PagedResult<ActivitySummaryResult>> GetActivitiesAsync(MinistryGroupDetailQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            Calls++;
            LastQuery = query;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(new PagedResult<ActivitySummaryResult> { PageNumber = query.PageNumber, PageSize = query.PageSize });
        }

        /// <summary>Returns an empty page with the query's paging.</summary>
        /// <param name="query">The query.</param>
        /// <returns>An empty page.</returns>
        public Task<PagedResult<MinistryGroupMeetingResult>> GetMeetingsAsync(MinistryGroupDetailQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            Calls++;
            LastQuery = query;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(new PagedResult<MinistryGroupMeetingResult> { PageNumber = query.PageNumber, PageSize = query.PageSize });
        }
    }
}
