namespace CatholicConnect.Seminary.API.Tests.Fakes
{
    /// <summary>
    /// Hand-written fake of IEvaluationService for the controller tests: every call is recorded with its argument and answers the configured ResultArgs.
    /// </summary>
    public sealed class FakeEvaluationService: IEvaluationService
    {
        /// <summary>Gets or sets the answer of every call (200 by default).</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the calls in order: the method name and its argument.</summary>
        public List<(string Method, object? Argument)> Calls { get; } = [];

        /// <summary>Records a call.</summary>
        /// <param name="method">The method.</param>
        /// <param name="argument">The argument, or null.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> Record(string method, object? argument)
        {
            Calls.Add((method, argument));
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetListAsync(EvaluationQueryDTO query)
        {
            return Record(nameof(GetListAsync), query);
        }

        /// <summary>Records GetByIdAsync.</summary>
        /// <param name="id">The evaluation.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetByIdAsync(int id)
        {
            return Record(nameof(GetByIdAsync), id);
        }

        /// <summary>Records GetLookupsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetLookupsAsync()
        {
            return Record(nameof(GetLookupsAsync), null);
        }

        /// <summary>Records OpenCycleAsync.</summary>
        /// <param name="input">The cycle.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> OpenCycleAsync(OpenCycleDTO input)
        {
            return Record(nameof(OpenCycleAsync), input);
        }

        /// <summary>Records CreateCorrectionAsync.</summary>
        /// <param name="input">The evaluation.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> CreateCorrectionAsync(EvaluationRefDTO input)
        {
            return Record(nameof(CreateCorrectionAsync), input);
        }

        /// <summary>Records SaveDraftAsync.</summary>
        /// <param name="input">The draft.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveDraftAsync(EvaluationDraftDTO input)
        {
            return Record(nameof(SaveDraftAsync), input);
        }

        /// <summary>Records SubmitAsync.</summary>
        /// <param name="input">The draft.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SubmitAsync(EvaluationDraftDTO input)
        {
            return Record(nameof(SubmitAsync), input);
        }

        /// <summary>Records WaiveSelfEvaluationAsync.</summary>
        /// <param name="input">The waiver.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> WaiveSelfEvaluationAsync(WaiveSelfEvaluationDTO input)
        {
            return Record(nameof(WaiveSelfEvaluationAsync), input);
        }

        /// <summary>Records VoteAsync.</summary>
        /// <param name="input">The vote.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> VoteAsync(VoteDTO input)
        {
            return Record(nameof(VoteAsync), input);
        }

        /// <summary>Records CloseReviewAsync.</summary>
        /// <param name="input">The evaluation.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> CloseReviewAsync(EvaluationRefDTO input)
        {
            return Record(nameof(CloseReviewAsync), input);
        }

        /// <summary>Records SendBackAsync.</summary>
        /// <param name="input">The send back.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SendBackAsync(SendBackDTO input)
        {
            return Record(nameof(SendBackAsync), input);
        }

        /// <summary>Records SignAsync.</summary>
        /// <param name="input">The signature.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SignAsync(SignEvaluationDTO input)
        {
            return Record(nameof(SignAsync), input);
        }

        /// <summary>Records ReleaseAsync.</summary>
        /// <param name="input">The evaluation.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ReleaseAsync(EvaluationRefDTO input)
        {
            return Record(nameof(ReleaseAsync), input);
        }
    }
}
