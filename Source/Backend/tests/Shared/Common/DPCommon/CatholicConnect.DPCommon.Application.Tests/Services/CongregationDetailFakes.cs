namespace CatholicConnect.DPCommon.Application.Tests.Services
{
    /// <summary>
    /// The recording part shared by the RC1 repository fakes: counts the calls, keeps the type and the argument of the last call, and throws when configured to.
    /// </summary>
    public abstract class CongregationRepositoryFake
    {
        /// <summary>Gets or sets the result of the writes.</summary>
        public int Outcome { get; set; } = 1;

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the type of the last call.</summary>
        public CongregationType? ReceivedType { get; private set; }

        /// <summary>Gets the argument of the last call.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Counts and records a call, then throws when configured to.</summary>
        /// <param name="type">The type.</param>
        /// <param name="argument">The argument.</param>
        public void Record(CongregationType type, object? argument)
        {
            Calls++;
            ReceivedType = type;
            ReceivedArgument = argument;
            if (Throws)
            {
                throw new InvalidOperationException("Database unavailable.");
            }
        }
    }

    /// <summary>
    /// Hand-written fake of ICongregationHouseRepository.
    /// </summary>
    public sealed class FakeCongregationHouseRepository: CongregationRepositoryFake, ICongregationHouseRepository
    {
        /// <summary>Gets or sets the page of GetListAsync.</summary>
        public PagedResult<CongregationHouseListResult> Page { get; set; } = new();

        /// <summary>Gets or sets the answer of GetByIdAsync.</summary>
        public CongregationHouseDetailResult? Detail { get; set; }

        /// <summary>Gets or sets the answer of GetOptionsAsync.</summary>
        public CongregationHouseOptionsResult Options { get; set; } = new();

        /// <summary>Records GetListAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<CongregationHouseListResult>> GetListAsync(CongregationType type, CongregationHouseQueryDTO query)
        {
            Record(type, query);
            return Task.FromResult(Page);
        }

        /// <summary>Records GetByIdAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured house.</returns>
        public Task<CongregationHouseDetailResult?> GetByIdAsync(CongregationType type, int id)
        {
            Record(type, id);
            return Task.FromResult(Detail);
        }

        /// <summary>Records GetOptionsAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="presenceId">The presence.</param>
        /// <returns>The configured options.</returns>
        public Task<CongregationHouseOptionsResult> GetOptionsAsync(CongregationType type, int presenceId)
        {
            Record(type, presenceId);
            return Task.FromResult(Options);
        }

        /// <summary>Records AddAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<int> AddAsync(CongregationType type, CongregationHouseDTO input)
        {
            Record(type, input);
            return Task.FromResult(Outcome);
        }

        /// <summary>Records UpdateAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<int> UpdateAsync(CongregationType type, CongregationHouseUpdateDTO input)
        {
            Record(type, input);
            return Task.FromResult(Outcome);
        }

        /// <summary>Records DeleteAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<int> DeleteAsync(CongregationType type, int id)
        {
            Record(type, id);
            return Task.FromResult(Outcome);
        }
    }

    /// <summary>
    /// Hand-written fake of ICongregationParishRepository.
    /// </summary>
    public sealed class FakeCongregationParishRepository: CongregationRepositoryFake, ICongregationParishRepository
    {
        /// <summary>Gets or sets the page of GetListAsync.</summary>
        public PagedResult<CongregationParishListResult> Page { get; set; } = new();

        /// <summary>Gets or sets the answer of GetParishOptionsAsync.</summary>
        public IReadOnlyList<CongregationParishOptionResult> Parishes { get; set; } = [];

        /// <summary>Records GetListAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<CongregationParishListResult>> GetListAsync(CongregationType type, CongregationParishQueryDTO query)
        {
            Record(type, query);
            return Task.FromResult(Page);
        }

        /// <summary>Records GetParishOptionsAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="query">The query.</param>
        /// <returns>The configured parishes.</returns>
        public Task<IReadOnlyList<CongregationParishOptionResult>> GetParishOptionsAsync(CongregationType type, CongregationParishOptionQueryDTO query)
        {
            Record(type, query);
            return Task.FromResult(Parishes);
        }

        /// <summary>Records AddAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<int> AddAsync(CongregationType type, CongregationParishDTO input)
        {
            Record(type, input);
            return Task.FromResult(Outcome);
        }

        /// <summary>Records UpdateAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<int> UpdateAsync(CongregationType type, CongregationParishUpdateDTO input)
        {
            Record(type, input);
            return Task.FromResult(Outcome);
        }

        /// <summary>Records EndAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<int> EndAsync(CongregationType type, CongregationParishEndDTO input)
        {
            Record(type, input);
            return Task.FromResult(Outcome);
        }

        /// <summary>Records DeleteAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<int> DeleteAsync(CongregationType type, int id)
        {
            Record(type, id);
            return Task.FromResult(Outcome);
        }
    }

    /// <summary>
    /// Hand-written fake of ICongregationDocumentRepository.
    /// </summary>
    public sealed class FakeCongregationDocumentRepository: CongregationRepositoryFake, ICongregationDocumentRepository
    {
        /// <summary>Gets or sets the page of GetListAsync.</summary>
        public PagedResult<CongregationDocumentListResult> Page { get; set; } = new();

        /// <summary>Gets or sets the answer of GetTypeOptionsAsync.</summary>
        public IReadOnlyList<CongregationLookupOptionResult> Types { get; set; } = [];

        /// <summary>Gets or sets the answer of GetFileAsync.</summary>
        public CongregationDocumentFileResult? File { get; set; }

        /// <summary>Gets or sets the stored file name the delete answers with.</summary>
        public string? DeletedFileName { get; set; }

        /// <summary>Records GetListAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<CongregationDocumentListResult>> GetListAsync(CongregationType type, CongregationDocumentQueryDTO query)
        {
            Record(type, query);
            return Task.FromResult(Page);
        }

        /// <summary>Records GetTypeOptionsAsync.</summary>
        /// <param name="type">The type.</param>
        /// <returns>The configured types.</returns>
        public Task<IReadOnlyList<CongregationLookupOptionResult>> GetTypeOptionsAsync(CongregationType type)
        {
            Record(type, null);
            return Task.FromResult(Types);
        }

        /// <summary>Records GetFileAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured file.</returns>
        public Task<CongregationDocumentFileResult?> GetFileAsync(CongregationType type, int id)
        {
            Record(type, id);
            return Task.FromResult(File);
        }

        /// <summary>Records AddAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="input">The record.</param>
        /// <returns>The configured outcome.</returns>
        public Task<int> AddAsync(CongregationType type, CongregationDocumentRecordDTO input)
        {
            Record(type, input);
            return Task.FromResult(Outcome);
        }

        /// <summary>Records DeleteAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured outcome and file name.</returns>
        public Task<CongregationDocumentDeleteResult> DeleteAsync(CongregationType type, int id)
        {
            Record(type, id);
            return Task.FromResult(new CongregationDocumentDeleteResult { Result = Outcome, FileName = DeletedFileName });
        }
    }

    /// <summary>
    /// Hand-written fake of ICongregationMemberRepository.
    /// </summary>
    public sealed class FakeCongregationMemberRepository: CongregationRepositoryFake, ICongregationMemberRepository
    {
        /// <summary>Gets or sets the page of GetListAsync.</summary>
        public PagedResult<CongregationMemberListResult> Page { get; set; } = new();

        /// <summary>Gets or sets the answer of GetByIdAsync.</summary>
        public CongregationMemberDetailResult? Detail { get; set; }

        /// <summary>Gets or sets the answer of GetPersonOptionsAsync.</summary>
        public IReadOnlyList<CongregationMemberPersonOptionResult> Persons { get; set; } = [];

        /// <summary>Records GetListAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<CongregationMemberListResult>> GetListAsync(CongregationType type, CongregationMemberQueryDTO query)
        {
            Record(type, query);
            return Task.FromResult(Page);
        }

        /// <summary>Records GetByIdAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured member.</returns>
        public Task<CongregationMemberDetailResult?> GetByIdAsync(CongregationType type, int id)
        {
            Record(type, id);
            return Task.FromResult(Detail);
        }

        /// <summary>Records GetPersonOptionsAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="query">The search.</param>
        /// <returns>The configured persons.</returns>
        public Task<IReadOnlyList<CongregationMemberPersonOptionResult>> GetPersonOptionsAsync(CongregationType type, CongregationMemberPersonQueryDTO query)
        {
            Record(type, query);
            return Task.FromResult(Persons);
        }

        /// <summary>Records AddAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<int> AddAsync(CongregationType type, CongregationMemberDTO input)
        {
            Record(type, input);
            return Task.FromResult(Outcome);
        }

        /// <summary>Records UpdateAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<int> UpdateAsync(CongregationType type, CongregationMemberUpdateDTO input)
        {
            Record(type, input);
            return Task.FromResult(Outcome);
        }

        /// <summary>Records DeleteAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<int> DeleteAsync(CongregationType type, int id)
        {
            Record(type, id);
            return Task.FromResult(Outcome);
        }
    }

    /// <summary>
    /// Hand-written fake of ICongregationFormationRepository.
    /// </summary>
    public sealed class FakeCongregationFormationRepository: CongregationRepositoryFake, ICongregationFormationRepository
    {
        /// <summary>Gets or sets the page of GetListAsync.</summary>
        public PagedResult<CongregationFormationListResult> Page { get; set; } = new();

        /// <summary>Gets or sets the answer of GetMemberHistoryAsync.</summary>
        public CongregationMemberFormationResult? History { get; set; }

        /// <summary>Gets or sets the answer of GetStageOptionsAsync.</summary>
        public IReadOnlyList<CongregationLookupOptionResult> Stages { get; set; } = [];

        /// <summary>Records GetListAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<CongregationFormationListResult>> GetListAsync(CongregationType type, CongregationFormationQueryDTO query)
        {
            Record(type, query);
            return Task.FromResult(Page);
        }

        /// <summary>Records GetMemberHistoryAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured history.</returns>
        public Task<CongregationMemberFormationResult?> GetMemberHistoryAsync(CongregationType type, int id)
        {
            Record(type, id);
            return Task.FromResult(History);
        }

        /// <summary>Records GetStageOptionsAsync.</summary>
        /// <param name="type">The type.</param>
        /// <returns>The configured stages.</returns>
        public Task<IReadOnlyList<CongregationLookupOptionResult>> GetStageOptionsAsync(CongregationType type)
        {
            Record(type, null);
            return Task.FromResult(Stages);
        }
    }
}
