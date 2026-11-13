namespace CatholicConnect.Parish.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of IStaffImportService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeStaffImportService: IStaffImportService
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

        /// <summary>Records GetTemplateAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetTemplateAsync()
        {
            return Record(nameof(GetTemplateAsync));
        }

        /// <summary>Records GetSummaryAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetSummaryAsync()
        {
            return Record(nameof(GetSummaryAsync));
        }

        /// <summary>Records GetRowsAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetRowsAsync(ImportRowQueryDTO query)
        {
            return Record(nameof(GetRowsAsync), query);
        }

        /// <summary>Records UploadAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UploadAsync(ImportFileDTO input)
        {
            return Record(nameof(UploadAsync), input);
        }

        /// <summary>Records ConfirmAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ConfirmAsync(ImportConfirmDTO input)
        {
            return Record(nameof(ConfirmAsync), input);
        }

        /// <summary>Records DiscardAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DiscardAsync()
        {
            return Record(nameof(DiscardAsync));
        }
    }

    /// <summary>
    /// Hand-written fake of IFamilyImportService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeFamilyImportService: IFamilyImportService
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

        /// <summary>Records GetTemplateAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetTemplateAsync()
        {
            return Record(nameof(GetTemplateAsync));
        }

        /// <summary>Records GetSummaryAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetSummaryAsync()
        {
            return Record(nameof(GetSummaryAsync));
        }

        /// <summary>Records GetFamilyRowsAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetFamilyRowsAsync(ImportRowQueryDTO query)
        {
            return Record(nameof(GetFamilyRowsAsync), query);
        }

        /// <summary>Records GetMemberRowsAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMemberRowsAsync(ImportRowQueryDTO query)
        {
            return Record(nameof(GetMemberRowsAsync), query);
        }

        /// <summary>Records UploadAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UploadAsync(ImportFileDTO input)
        {
            return Record(nameof(UploadAsync), input);
        }

        /// <summary>Records ConfirmAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ConfirmAsync(ImportConfirmDTO input)
        {
            return Record(nameof(ConfirmAsync), input);
        }

        /// <summary>Records DiscardAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DiscardAsync()
        {
            return Record(nameof(DiscardAsync));
        }
    }

    /// <summary>
    /// Hand-written fake of ISacramentImportService: every method answers with the same configured ResultArgs and records its name, the register and the argument.
    /// </summary>
    public sealed class FakeSacramentImportService: ISacramentImportService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the register of the last call.</summary>
        public SacramentImportKind? Kind { get; private set; }

        /// <summary>Gets the last argument received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Records a call and returns the configured answer.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="kind">The register.</param>
        /// <param name="argument">The argument received.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> Record(string name, SacramentImportKind kind, object? argument = null)
        {
            Calls.Add(name);
            Kind = kind;
            LastArgument = argument;
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetTemplateAsync.</summary>
        /// <param name="kind">The register.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetTemplateAsync(SacramentImportKind kind)
        {
            return Record(nameof(GetTemplateAsync), kind);
        }

        /// <summary>Records GetSummaryAsync.</summary>
        /// <param name="kind">The register.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetSummaryAsync(SacramentImportKind kind)
        {
            return Record(nameof(GetSummaryAsync), kind);
        }

        /// <summary>Records GetRowsAsync.</summary>
        /// <param name="kind">The register.</param>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetRowsAsync(SacramentImportKind kind, ImportRowQueryDTO query)
        {
            return Record(nameof(GetRowsAsync), kind, query);
        }

        /// <summary>Records UploadAsync.</summary>
        /// <param name="kind">The register.</param>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UploadAsync(SacramentImportKind kind, ImportFileDTO input)
        {
            return Record(nameof(UploadAsync), kind, input);
        }

        /// <summary>Records ConfirmAsync.</summary>
        /// <param name="kind">The register.</param>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ConfirmAsync(SacramentImportKind kind, ImportConfirmDTO input)
        {
            return Record(nameof(ConfirmAsync), kind, input);
        }

        /// <summary>Records DiscardAsync.</summary>
        /// <param name="kind">The register.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DiscardAsync(SacramentImportKind kind)
        {
            return Record(nameof(DiscardAsync), kind);
        }
    }
}
