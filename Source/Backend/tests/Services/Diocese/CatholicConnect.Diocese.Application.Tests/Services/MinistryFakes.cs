namespace CatholicConnect.Diocese.Application.Tests.Services
{
    /// <summary>
    /// A repository double for MinistryService: records the kind of each call and answers preset values; it can be told to throw.
    /// </summary>
    public sealed class FakeMinistryRepository: IMinistryRepository
    {
        /// <summary>Gets or sets the body the get call returns.</summary>
        public MinistryResult? Ministry { get; set; }

        /// <summary>Gets or sets the outcome the add, update and delete calls return.</summary>
        public MinistryOutcomeResult Outcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the kind of the last call.</summary>
        public MinistryKind? LastKind { get; private set; }

        /// <summary>Gets the last body of an add or update.</summary>
        public MinistryBaseDTO? LastInput { get; private set; }

        /// <summary>
        /// Counts a call and throws when told to.
        /// </summary>
        /// <param name="kind">The kind of the call.</param>
        public void Touch(MinistryKind kind)
        {
            Calls++;
            LastKind = kind;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }
        }

        /// <summary>Returns an empty page.</summary>
        /// <param name="kind">The kind of body.</param>
        /// <param name="query">The query.</param>
        /// <returns>A page with the query's paging.</returns>
        public Task<PagedResult<MinistrySummaryResult>> GetMinistryListAsync(MinistryKind kind, MinistryQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            Touch(kind);
            return Task.FromResult(new PagedResult<MinistrySummaryResult> { PageNumber = query.PageNumber, PageSize = query.PageSize });
        }

        /// <summary>Gets the query of the last "Ministries" page call.</summary>
        public MinistryOverviewQueryDTO? LastOverviewQuery { get; private set; }

        /// <summary>Returns an empty page of every kind and records the query; throws when told to.</summary>
        /// <param name="query">The query.</param>
        /// <returns>A page with the query's paging.</returns>
        public Task<PagedResult<MinistryOverviewResult>> GetAllMinistryListAsync(MinistryOverviewQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            Calls++;
            LastOverviewQuery = query;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            return Task.FromResult(new PagedResult<MinistryOverviewResult> { PageNumber = query.PageNumber, PageSize = query.PageSize });
        }

        /// <summary>Returns the preset body.</summary>
        /// <param name="kind">The kind of body.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>The body or null.</returns>
        public Task<MinistryResult?> GetMinistryByIdAsync(MinistryKind kind, int id)
        {
            Touch(kind);
            return Task.FromResult(Ministry);
        }

        /// <summary>Returns empty options.</summary>
        /// <param name="kind">The kind of body.</param>
        /// <param name="query">The query.</param>
        /// <returns>Empty lists.</returns>
        public Task<MinistryOptionsResult> GetMinistryOptionsAsync(MinistryKind kind, MinistryPersonQueryDTO query)
        {
            Touch(kind);
            return Task.FromResult(new MinistryOptionsResult());
        }

        /// <summary>Returns the preset outcome.</summary>
        /// <param name="kind">The kind of body.</param>
        /// <param name="input">The body.</param>
        /// <returns>The outcome.</returns>
        public Task<MinistryOutcomeResult> AddMinistryAsync(MinistryKind kind, MinistryDTO input)
        {
            Touch(kind);
            LastInput = input;
            return Task.FromResult(Outcome);
        }

        /// <summary>Returns the preset outcome.</summary>
        /// <param name="kind">The kind of body.</param>
        /// <param name="input">The body.</param>
        /// <returns>The outcome.</returns>
        public Task<MinistryOutcomeResult> UpdateMinistryAsync(MinistryKind kind, MinistryUpdateDTO input)
        {
            Touch(kind);
            LastInput = input;
            return Task.FromResult(Outcome);
        }

        /// <summary>Returns the preset outcome.</summary>
        /// <param name="kind">The kind of body.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>The outcome.</returns>
        public Task<MinistryOutcomeResult> DeleteMinistryAsync(MinistryKind kind, int id)
        {
            Touch(kind);
            return Task.FromResult(Outcome);
        }
    }

    /// <summary>
    /// A repository double for AssociationProcessService: answers a preset code and can be told to throw.
    /// </summary>
    public sealed class FakeAssociationProcessRepository: IAssociationProcessRepository
    {
        /// <summary>Gets or sets the code every write returns (an add returns it as the new id when positive).</summary>
        public int Code { get; set; } = 1;

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the last value of the active switch.</summary>
        public bool? LastActive { get; private set; }

        /// <summary>
        /// Counts a call and throws when told to.
        /// </summary>
        public void Touch()
        {
            Calls++;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }
        }

        /// <summary>Returns an empty list.</summary>
        /// <param name="associationId">The association.</param>
        /// <returns>The list.</returns>
        public Task<List<AssociationProcessResult>> GetProcessesAsync(int associationId)
        {
            Touch();
            return Task.FromResult(new List<AssociationProcessResult> { new() { Id = 1, MinistryId = associationId } });
        }

        /// <summary>Returns the preset code.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The code.</returns>
        public Task<int> AddProcessAsync(AssociationProcessDTO input)
        {
            Touch();
            return Task.FromResult(Code);
        }

        /// <summary>Returns the preset code.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The code.</returns>
        public Task<int> UpdateProcessAsync(AssociationProcessUpdateDTO input)
        {
            Touch();
            return Task.FromResult(Code);
        }

        /// <summary>Returns the preset code.</summary>
        /// <param name="input">The body.</param>
        /// <param name="active">The switch.</param>
        /// <returns>The code.</returns>
        public Task<int> SetActiveAsync(AssociationProcessSwitchDTO input, bool active)
        {
            Touch();
            LastActive = active;
            return Task.FromResult(Code);
        }

        /// <summary>Returns the preset code.</summary>
        /// <param name="associationId">The association.</param>
        /// <param name="id">The process.</param>
        /// <returns>The code.</returns>
        public Task<int> DeleteProcessAsync(int associationId, int id)
        {
            Touch();
            return Task.FromResult(Code);
        }
    }
}
