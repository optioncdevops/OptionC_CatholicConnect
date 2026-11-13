namespace CatholicConnect.ParishAcutis.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of ILiturgyReadingImportService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeLiturgyReadingImportService: ILiturgyReadingImportService
    {
        /// <summary>Gets or sets the answer of every method that answers a ResultArgs.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Records GetImportTemplate and returns the configured answer.</summary>
        /// <returns>The configured answer.</returns>
        public ResultArgs GetImportTemplate()
        {
            Calls.Add(nameof(GetImportTemplate));
            return Answer;
        }

        /// <summary>Records AnalyzeImportAsync and returns an empty analysis.</summary>
        /// <param name="input">The upload.</param>
        /// <returns>An empty analysis.</returns>
        public Task<LiturgyImportAnalysis> AnalyzeImportAsync(LiturgyReadingImportDTO input)
        {
            Calls.Add(nameof(AnalyzeImportAsync));
            LastArgument = input;
            return Task.FromResult(new LiturgyImportAnalysis());
        }

        /// <summary>Records ValidateImportAsync and returns the configured answer.</summary>
        /// <param name="input">The upload.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ValidateImportAsync(LiturgyReadingImportDTO input)
        {
            Calls.Add(nameof(ValidateImportAsync));
            LastArgument = input;
            return Task.FromResult(Answer);
        }

        /// <summary>Records CommitImportAsync and returns the configured answer.</summary>
        /// <param name="input">The upload.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> CommitImportAsync(LiturgyReadingImportDTO input)
        {
            Calls.Add(nameof(CommitImportAsync));
            LastArgument = input;
            return Task.FromResult(Answer);
        }
    }
}
