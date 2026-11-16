namespace CatholicConnect.Parish.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of IBaptismRepository: answers with the values a test sets and records what it was asked.
    /// </summary>
    public sealed class FakeBaptismRepository: IBaptismRepository
    {
        /// <summary>Gets or sets the page answered by GetBaptismListAsync.</summary>
        public PagedResult<BaptismListResult> Page { get; set; } = new();

        /// <summary>Gets or sets the entry answered by GetBaptismByIdAsync.</summary>
        public BaptismResult? Baptism { get; set; }

        /// <summary>Gets or sets the defaults answered by GetOptionsAsync.</summary>
        public SacramentOptionsResult Options { get; set; } = new() { IsAutomaticCode = true };

        /// <summary>Gets or sets the data answered by GetCertificateAsync.</summary>
        public SacramentCertificateResult<BaptismResult>? Certificate { get; set; }

        /// <summary>Gets or sets the outcome answered by the add, update and delete methods.</summary>
        public SacramentSaveResult Outcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls of any method.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the last query, identifier or form received.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Records the query and returns the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<BaptismListResult>> GetBaptismListAsync(SacramentQueryDTO query)
        {
            Record(query);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Page);
        }

        /// <summary>Records the identifier and returns the configured entry.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured entry.</returns>
        public Task<BaptismResult?> GetBaptismByIdAsync(int id)
        {
            Record(id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Baptism);
        }

        /// <summary>Counts the call and returns the configured defaults.</summary>
        /// <returns>The configured defaults.</returns>
        public Task<SacramentOptionsResult> GetOptionsAsync()
        {
            Record(null);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Options);
        }

        /// <summary>Records the identifier and returns the configured certificate data.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured certificate data.</returns>
        public Task<SacramentCertificateResult<BaptismResult>?> GetCertificateAsync(int id)
        {
            Record(id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Certificate);
        }

        /// <summary>Records the form and returns the configured outcome.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<SacramentSaveResult> AddBaptismAsync(BaptismDTO input)
        {
            Record(input);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the form and returns the configured outcome.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<SacramentSaveResult> UpdateBaptismAsync(BaptismUpdateDTO input)
        {
            Record(input);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the identifier and returns the configured outcome.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<SacramentSaveResult> DeleteBaptismAsync(int id)
        {
            Record(id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Counts a call and keeps its argument.</summary>
        /// <param name="argument">The argument.</param>
        public void Record(object? argument)
        {
            Calls++;
            ReceivedArgument = argument;
        }
    }

    /// <summary>
    /// Hand-written fake of IEucharistRepository: answers with the values a test sets and records what it was asked.
    /// </summary>
    public sealed class FakeEucharistRepository: IEucharistRepository
    {
        /// <summary>Gets or sets the page answered by GetEucharistListAsync.</summary>
        public PagedResult<EucharistListResult> Page { get; set; } = new();

        /// <summary>Gets or sets the entry answered by GetEucharistByIdAsync.</summary>
        public EucharistResult? Eucharist { get; set; }

        /// <summary>Gets or sets the defaults answered by GetOptionsAsync.</summary>
        public SacramentOptionsResult Options { get; set; } = new() { IsAutomaticCode = true };

        /// <summary>Gets or sets the data answered by GetCertificateAsync.</summary>
        public SacramentCertificateResult<EucharistResult>? Certificate { get; set; }

        /// <summary>Gets or sets the outcome answered by the add, update and delete methods.</summary>
        public SacramentSaveResult Outcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls of any method.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the last query, identifier or form received.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Records the query and returns the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<EucharistListResult>> GetEucharistListAsync(SacramentQueryDTO query)
        {
            Record(query);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Page);
        }

        /// <summary>Records the identifier and returns the configured entry.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured entry.</returns>
        public Task<EucharistResult?> GetEucharistByIdAsync(int id)
        {
            Record(id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Eucharist);
        }

        /// <summary>Counts the call and returns the configured defaults.</summary>
        /// <returns>The configured defaults.</returns>
        public Task<SacramentOptionsResult> GetOptionsAsync()
        {
            Record(null);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Options);
        }

        /// <summary>Records the identifier and returns the configured certificate data.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured certificate data.</returns>
        public Task<SacramentCertificateResult<EucharistResult>?> GetCertificateAsync(int id)
        {
            Record(id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Certificate);
        }

        /// <summary>Records the form and returns the configured outcome.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<SacramentSaveResult> AddEucharistAsync(EucharistDTO input)
        {
            Record(input);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the form and returns the configured outcome.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<SacramentSaveResult> UpdateEucharistAsync(EucharistUpdateDTO input)
        {
            Record(input);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the identifier and returns the configured outcome.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<SacramentSaveResult> DeleteEucharistAsync(int id)
        {
            Record(id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Counts a call and keeps its argument.</summary>
        /// <param name="argument">The argument.</param>
        public void Record(object? argument)
        {
            Calls++;
            ReceivedArgument = argument;
        }
    }

    /// <summary>
    /// Hand-written fake of IConfirmationRepository: answers with the values a test sets and records what it was asked.
    /// </summary>
    public sealed class FakeConfirmationRepository: IConfirmationRepository
    {
        /// <summary>Gets or sets the page answered by GetConfirmationListAsync.</summary>
        public PagedResult<ConfirmationListResult> Page { get; set; } = new();

        /// <summary>Gets or sets the entry answered by GetConfirmationByIdAsync.</summary>
        public ConfirmationResult? Confirmation { get; set; }

        /// <summary>Gets or sets the defaults answered by GetOptionsAsync.</summary>
        public SacramentOptionsResult Options { get; set; } = new() { IsAutomaticCode = true };

        /// <summary>Gets or sets the data answered by GetCertificateAsync.</summary>
        public SacramentCertificateResult<ConfirmationResult>? Certificate { get; set; }

        /// <summary>Gets or sets the outcome answered by the add, update and delete methods.</summary>
        public SacramentSaveResult Outcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls of any method.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the last query, identifier or form received.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Records the query and returns the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<ConfirmationListResult>> GetConfirmationListAsync(SacramentQueryDTO query)
        {
            Record(query);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Page);
        }

        /// <summary>Records the identifier and returns the configured entry.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured entry.</returns>
        public Task<ConfirmationResult?> GetConfirmationByIdAsync(int id)
        {
            Record(id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Confirmation);
        }

        /// <summary>Counts the call and returns the configured defaults.</summary>
        /// <returns>The configured defaults.</returns>
        public Task<SacramentOptionsResult> GetOptionsAsync()
        {
            Record(null);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Options);
        }

        /// <summary>Records the identifier and returns the configured certificate data.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured certificate data.</returns>
        public Task<SacramentCertificateResult<ConfirmationResult>?> GetCertificateAsync(int id)
        {
            Record(id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Certificate);
        }

        /// <summary>Records the form and returns the configured outcome.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<SacramentSaveResult> AddConfirmationAsync(ConfirmationDTO input)
        {
            Record(input);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the form and returns the configured outcome.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<SacramentSaveResult> UpdateConfirmationAsync(ConfirmationUpdateDTO input)
        {
            Record(input);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the identifier and returns the configured outcome.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<SacramentSaveResult> DeleteConfirmationAsync(int id)
        {
            Record(id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Counts a call and keeps its argument.</summary>
        /// <param name="argument">The argument.</param>
        public void Record(object? argument)
        {
            Calls++;
            ReceivedArgument = argument;
        }
    }

    /// <summary>
    /// Hand-written fake of ISacramentMemberRepository: answers with the values a test sets and records what it was asked.
    /// </summary>
    public sealed class FakeSacramentMemberRepository: ISacramentMemberRepository
    {
        /// <summary>Gets or sets the page answered by SearchMembersAsync.</summary>
        public PagedResult<PersonSearchResult> People { get; set; } = new();

        /// <summary>Gets or sets the member answered by GetMemberAsync.</summary>
        public SacramentMemberResult? Member { get; set; }

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls of any method.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the last query or identifier received.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Records the query and returns the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<PersonSearchResult>> SearchMembersAsync(SacramentMemberQueryDTO query)
        {
            Record(query);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(People);
        }

        /// <summary>Records the identifier and returns the configured member.</summary>
        /// <param name="memberId">The identifier.</param>
        /// <returns>The configured member.</returns>
        public Task<SacramentMemberResult?> GetMemberAsync(int memberId)
        {
            Record(memberId);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Member);
        }

        /// <summary>Counts a call and keeps its argument.</summary>
        /// <param name="argument">The argument.</param>
        public void Record(object? argument)
        {
            Calls++;
            ReceivedArgument = argument;
        }
    }

    /// <summary>
    /// Hand-written fake of IMatrimonyRepository: answers with the values a test sets and records what it was asked.
    /// </summary>
    public sealed class FakeMatrimonyRepository: IMatrimonyRepository
    {
        /// <summary>Gets or sets the page answered by GetMatrimonyListAsync.</summary>
        public PagedResult<MatrimonyListResult> Page { get; set; } = new();

        /// <summary>Gets or sets the entry answered by GetMatrimonyByIdAsync.</summary>
        public MatrimonyResult? Matrimony { get; set; }

        /// <summary>Gets or sets the defaults answered by GetOptionsAsync.</summary>
        public SacramentOptionsResult Options { get; set; } = new() { IsAutomaticCode = true };

        /// <summary>Gets or sets the data answered by GetCertificateAsync.</summary>
        public SacramentCertificateResult<MatrimonyResult>? Certificate { get; set; }

        /// <summary>Gets or sets the outcome answered by the add, update and delete methods.</summary>
        public SacramentSaveResult Outcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls of any method.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the last query, identifier or form received.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Records the query and returns the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<MatrimonyListResult>> GetMatrimonyListAsync(SacramentQueryDTO query)
        {
            Record(query);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Page);
        }

        /// <summary>Records the identifier and returns the configured entry.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured entry.</returns>
        public Task<MatrimonyResult?> GetMatrimonyByIdAsync(int id)
        {
            Record(id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Matrimony);
        }

        /// <summary>Counts the call and returns the configured defaults.</summary>
        /// <returns>The configured defaults.</returns>
        public Task<SacramentOptionsResult> GetOptionsAsync()
        {
            Record(null);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Options);
        }

        /// <summary>Records the identifier and returns the configured certificate data.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured certificate data.</returns>
        public Task<SacramentCertificateResult<MatrimonyResult>?> GetCertificateAsync(int id)
        {
            Record(id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Certificate);
        }

        /// <summary>Records the form and returns the configured outcome.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<SacramentSaveResult> AddMatrimonyAsync(MatrimonyDTO input)
        {
            Record(input);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the form and returns the configured outcome.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<SacramentSaveResult> UpdateMatrimonyAsync(MatrimonyUpdateDTO input)
        {
            Record(input);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the identifier and returns the configured outcome.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<SacramentSaveResult> DeleteMatrimonyAsync(int id)
        {
            Record(id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Counts a call and keeps its argument.</summary>
        /// <param name="argument">The argument.</param>
        public void Record(object? argument)
        {
            Calls++;
            ReceivedArgument = argument;
        }
    }

    /// <summary>
    /// Hand-written fake of IAnointingRepository: answers with the values a test sets and records what it was asked.
    /// </summary>
    public sealed class FakeAnointingRepository: IAnointingRepository
    {
        /// <summary>Gets or sets the page answered by GetAnointingListAsync.</summary>
        public PagedResult<AnointingListResult> Page { get; set; } = new();

        /// <summary>Gets or sets the entry answered by GetAnointingByIdAsync.</summary>
        public AnointingResult? Anointing { get; set; }

        /// <summary>Gets or sets the defaults answered by GetOptionsAsync.</summary>
        public SacramentOptionsResult Options { get; set; } = new() { IsAutomaticCode = true };

        /// <summary>Gets or sets the outcome answered by the add, update and delete methods.</summary>
        public SacramentSaveResult Outcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls of any method.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the last query, identifier or form received.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Records the query and returns the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<AnointingListResult>> GetAnointingListAsync(SacramentQueryDTO query)
        {
            Record(query);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Page);
        }

        /// <summary>Records the identifier and returns the configured entry.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured entry.</returns>
        public Task<AnointingResult?> GetAnointingByIdAsync(int id)
        {
            Record(id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Anointing);
        }

        /// <summary>Counts the call and returns the configured defaults.</summary>
        /// <returns>The configured defaults.</returns>
        public Task<SacramentOptionsResult> GetOptionsAsync()
        {
            Record(null);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Options);
        }

        /// <summary>Records the form and returns the configured outcome.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<SacramentSaveResult> AddAnointingAsync(AnointingDTO input)
        {
            Record(input);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the form and returns the configured outcome.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<SacramentSaveResult> UpdateAnointingAsync(AnointingUpdateDTO input)
        {
            Record(input);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the identifier and returns the configured outcome.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<SacramentSaveResult> DeleteAnointingAsync(int id)
        {
            Record(id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Counts a call and keeps its argument.</summary>
        /// <param name="argument">The argument.</param>
        public void Record(object? argument)
        {
            Calls++;
            ReceivedArgument = argument;
        }
    }

    /// <summary>
    /// Hand-written fake of IFuneralRepository: answers with the values a test sets and records what it was asked.
    /// </summary>
    public sealed class FakeFuneralRepository: IFuneralRepository
    {
        /// <summary>Gets or sets the page answered by GetFuneralListAsync.</summary>
        public PagedResult<FuneralListResult> Page { get; set; } = new();

        /// <summary>Gets or sets the entry answered by GetFuneralByIdAsync.</summary>
        public FuneralResult? Funeral { get; set; }

        /// <summary>Gets or sets the defaults answered by GetOptionsAsync.</summary>
        public SacramentOptionsResult Options { get; set; } = new() { IsAutomaticCode = true };

        /// <summary>Gets or sets the data answered by GetCertificateAsync.</summary>
        public SacramentCertificateResult<FuneralResult>? Certificate { get; set; }

        /// <summary>Gets or sets the outcome answered by the add, update and delete methods.</summary>
        public SacramentSaveResult Outcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls of any method.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the last query, identifier or form received.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Records the query and returns the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<FuneralListResult>> GetFuneralListAsync(SacramentQueryDTO query)
        {
            Record(query);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Page);
        }

        /// <summary>Records the identifier and returns the configured entry.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured entry.</returns>
        public Task<FuneralResult?> GetFuneralByIdAsync(int id)
        {
            Record(id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Funeral);
        }

        /// <summary>Counts the call and returns the configured defaults.</summary>
        /// <returns>The configured defaults.</returns>
        public Task<SacramentOptionsResult> GetOptionsAsync()
        {
            Record(null);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Options);
        }

        /// <summary>Records the identifier and returns the configured certificate data.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured certificate data.</returns>
        public Task<SacramentCertificateResult<FuneralResult>?> GetCertificateAsync(int id)
        {
            Record(id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Certificate);
        }

        /// <summary>Records the form and returns the configured outcome.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<SacramentSaveResult> AddFuneralAsync(FuneralDTO input)
        {
            Record(input);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the form and returns the configured outcome.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<SacramentSaveResult> UpdateFuneralAsync(FuneralUpdateDTO input)
        {
            Record(input);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the identifier and returns the configured outcome.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<SacramentSaveResult> DeleteFuneralAsync(int id)
        {
            Record(id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Counts a call and keeps its argument.</summary>
        /// <param name="argument">The argument.</param>
        public void Record(object? argument)
        {
            Calls++;
            ReceivedArgument = argument;
        }
    }
}
