namespace CatholicConnect.Parish.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of IBaptismService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeBaptismService: IBaptismService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Records a call and returns the configured answer.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="argument">The argument received.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> Record(string name, object? argument = null)
        {
            Calls.Add(name);
            LastArgument = argument;
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetBaptismListAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetBaptismListAsync(SacramentQueryDTO query)
        {
            return Record(nameof(GetBaptismListAsync), query);
        }

        /// <summary>Records GetBaptismByIdAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetBaptismByIdAsync(int id)
        {
            return Record(nameof(GetBaptismByIdAsync), id);
        }

        /// <summary>Records GetOptionsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetOptionsAsync()
        {
            return Record(nameof(GetOptionsAsync));
        }

        /// <summary>Records GetCertificateAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetCertificateAsync(int id)
        {
            return Record(nameof(GetCertificateAsync), id);
        }

        /// <summary>Records AddBaptismAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddBaptismAsync(BaptismDTO input)
        {
            return Record(nameof(AddBaptismAsync), input);
        }

        /// <summary>Records UpdateBaptismAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateBaptismAsync(BaptismUpdateDTO input)
        {
            return Record(nameof(UpdateBaptismAsync), input);
        }

        /// <summary>Records DeleteBaptismAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteBaptismAsync(int id)
        {
            return Record(nameof(DeleteBaptismAsync), id);
        }
    }

    /// <summary>
    /// Hand-written fake of IEucharistService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeEucharistService: IEucharistService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Records a call and returns the configured answer.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="argument">The argument received.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> Record(string name, object? argument = null)
        {
            Calls.Add(name);
            LastArgument = argument;
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetEucharistListAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetEucharistListAsync(SacramentQueryDTO query)
        {
            return Record(nameof(GetEucharistListAsync), query);
        }

        /// <summary>Records GetEucharistByIdAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetEucharistByIdAsync(int id)
        {
            return Record(nameof(GetEucharistByIdAsync), id);
        }

        /// <summary>Records GetOptionsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetOptionsAsync()
        {
            return Record(nameof(GetOptionsAsync));
        }

        /// <summary>Records GetCertificateAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetCertificateAsync(int id)
        {
            return Record(nameof(GetCertificateAsync), id);
        }

        /// <summary>Records AddEucharistAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddEucharistAsync(EucharistDTO input)
        {
            return Record(nameof(AddEucharistAsync), input);
        }

        /// <summary>Records UpdateEucharistAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateEucharistAsync(EucharistUpdateDTO input)
        {
            return Record(nameof(UpdateEucharistAsync), input);
        }

        /// <summary>Records DeleteEucharistAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteEucharistAsync(int id)
        {
            return Record(nameof(DeleteEucharistAsync), id);
        }
    }

    /// <summary>
    /// Hand-written fake of IConfirmationService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeConfirmationService: IConfirmationService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Records a call and returns the configured answer.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="argument">The argument received.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> Record(string name, object? argument = null)
        {
            Calls.Add(name);
            LastArgument = argument;
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetConfirmationListAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetConfirmationListAsync(SacramentQueryDTO query)
        {
            return Record(nameof(GetConfirmationListAsync), query);
        }

        /// <summary>Records GetConfirmationByIdAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetConfirmationByIdAsync(int id)
        {
            return Record(nameof(GetConfirmationByIdAsync), id);
        }

        /// <summary>Records GetOptionsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetOptionsAsync()
        {
            return Record(nameof(GetOptionsAsync));
        }

        /// <summary>Records GetCertificateAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetCertificateAsync(int id)
        {
            return Record(nameof(GetCertificateAsync), id);
        }

        /// <summary>Records AddConfirmationAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddConfirmationAsync(ConfirmationDTO input)
        {
            return Record(nameof(AddConfirmationAsync), input);
        }

        /// <summary>Records UpdateConfirmationAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateConfirmationAsync(ConfirmationUpdateDTO input)
        {
            return Record(nameof(UpdateConfirmationAsync), input);
        }

        /// <summary>Records DeleteConfirmationAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteConfirmationAsync(int id)
        {
            return Record(nameof(DeleteConfirmationAsync), id);
        }
    }

    /// <summary>
    /// Hand-written fake of ISacramentMemberService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeSacramentMemberService: ISacramentMemberService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Records a call and returns the configured answer.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="argument">The argument received.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> Record(string name, object? argument = null)
        {
            Calls.Add(name);
            LastArgument = argument;
            return Task.FromResult(Answer);
        }

        /// <summary>Records SearchMembersAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SearchMembersAsync(SacramentMemberQueryDTO query)
        {
            return Record(nameof(SearchMembersAsync), query);
        }

        /// <summary>Records GetMemberAsync.</summary>
        /// <param name="memberId">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMemberAsync(int memberId)
        {
            return Record(nameof(GetMemberAsync), memberId);
        }
    }

    /// <summary>
    /// Hand-written fake of IMatrimonyService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeMatrimonyService: IMatrimonyService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Records a call and returns the configured answer.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="argument">The argument received.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> Record(string name, object? argument = null)
        {
            Calls.Add(name);
            LastArgument = argument;
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetMatrimonyListAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMatrimonyListAsync(SacramentQueryDTO query)
        {
            return Record(nameof(GetMatrimonyListAsync), query);
        }

        /// <summary>Records GetMatrimonyByIdAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMatrimonyByIdAsync(int id)
        {
            return Record(nameof(GetMatrimonyByIdAsync), id);
        }

        /// <summary>Records GetOptionsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetOptionsAsync()
        {
            return Record(nameof(GetOptionsAsync));
        }

        /// <summary>Records GetCertificateAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetCertificateAsync(int id)
        {
            return Record(nameof(GetCertificateAsync), id);
        }

        /// <summary>Records AddMatrimonyAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddMatrimonyAsync(MatrimonyDTO input)
        {
            return Record(nameof(AddMatrimonyAsync), input);
        }

        /// <summary>Records UpdateMatrimonyAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateMatrimonyAsync(MatrimonyUpdateDTO input)
        {
            return Record(nameof(UpdateMatrimonyAsync), input);
        }

        /// <summary>Records DeleteMatrimonyAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteMatrimonyAsync(int id)
        {
            return Record(nameof(DeleteMatrimonyAsync), id);
        }
    }

    /// <summary>
    /// Hand-written fake of IAnointingService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeAnointingService: IAnointingService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Records a call and returns the configured answer.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="argument">The argument received.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> Record(string name, object? argument = null)
        {
            Calls.Add(name);
            LastArgument = argument;
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetAnointingListAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetAnointingListAsync(SacramentQueryDTO query)
        {
            return Record(nameof(GetAnointingListAsync), query);
        }

        /// <summary>Records GetAnointingByIdAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetAnointingByIdAsync(int id)
        {
            return Record(nameof(GetAnointingByIdAsync), id);
        }

        /// <summary>Records GetOptionsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetOptionsAsync()
        {
            return Record(nameof(GetOptionsAsync));
        }

        /// <summary>Records AddAnointingAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddAnointingAsync(AnointingDTO input)
        {
            return Record(nameof(AddAnointingAsync), input);
        }

        /// <summary>Records UpdateAnointingAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateAnointingAsync(AnointingUpdateDTO input)
        {
            return Record(nameof(UpdateAnointingAsync), input);
        }

        /// <summary>Records DeleteAnointingAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteAnointingAsync(int id)
        {
            return Record(nameof(DeleteAnointingAsync), id);
        }
    }

    /// <summary>
    /// Hand-written fake of IFuneralService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeFuneralService: IFuneralService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Records a call and returns the configured answer.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="argument">The argument received.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> Record(string name, object? argument = null)
        {
            Calls.Add(name);
            LastArgument = argument;
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetFuneralListAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetFuneralListAsync(SacramentQueryDTO query)
        {
            return Record(nameof(GetFuneralListAsync), query);
        }

        /// <summary>Records GetFuneralByIdAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetFuneralByIdAsync(int id)
        {
            return Record(nameof(GetFuneralByIdAsync), id);
        }

        /// <summary>Records GetOptionsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetOptionsAsync()
        {
            return Record(nameof(GetOptionsAsync));
        }

        /// <summary>Records GetCertificateAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetCertificateAsync(int id)
        {
            return Record(nameof(GetCertificateAsync), id);
        }

        /// <summary>Records AddFuneralAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddFuneralAsync(FuneralDTO input)
        {
            return Record(nameof(AddFuneralAsync), input);
        }

        /// <summary>Records UpdateFuneralAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateFuneralAsync(FuneralUpdateDTO input)
        {
            return Record(nameof(UpdateFuneralAsync), input);
        }

        /// <summary>Records DeleteFuneralAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteFuneralAsync(int id)
        {
            return Record(nameof(DeleteFuneralAsync), id);
        }
    }
}
