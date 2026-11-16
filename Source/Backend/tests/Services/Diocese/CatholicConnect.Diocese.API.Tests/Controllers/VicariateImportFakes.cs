namespace CatholicConnect.Diocese.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of IVicariateImportService: every ResultArgs method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeVicariateImportService: IVicariateImportService
    {
        /// <summary>Gets or sets the answer of every ResultArgs method.</summary>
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

        /// <summary>Records GetImportTemplateAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetImportTemplateAsync()
        {
            return Record(nameof(GetImportTemplateAsync));
        }

        /// <summary>Records AnalyzeImportAsync.</summary>
        /// <param name="input">The upload.</param>
        /// <returns>An empty analysis.</returns>
        public Task<VicariateImportAnalysis> AnalyzeImportAsync(VicariateImportDTO input)
        {
            Calls.Add(nameof(AnalyzeImportAsync));
            LastArgument = input;
            return Task.FromResult(new VicariateImportAnalysis());
        }

        /// <summary>Records ValidateImportAsync.</summary>
        /// <param name="input">The upload.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ValidateImportAsync(VicariateImportDTO input)
        {
            return Record(nameof(ValidateImportAsync), input);
        }

        /// <summary>Records CommitImportAsync.</summary>
        /// <param name="input">The upload.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> CommitImportAsync(VicariateImportDTO input)
        {
            return Record(nameof(CommitImportAsync), input);
        }
    }
}
