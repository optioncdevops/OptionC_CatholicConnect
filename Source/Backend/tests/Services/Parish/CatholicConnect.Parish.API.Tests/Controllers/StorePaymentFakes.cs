namespace CatholicConnect.Parish.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of IStorePaymentService: every method answers with the same configured ResultArgs and records its name and its argument.
    /// </summary>
    public sealed class FakeStorePaymentService: IStorePaymentService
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
        public Task<ResultArgs> Record(string name, object? argument)
        {
            Calls.Add(name);
            LastArgument = argument;
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetPaymentStatusAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetPaymentStatusAsync(StoreOrderIdDTO input)
        {
            return Record(nameof(GetPaymentStatusAsync), input);
        }

        /// <summary>Records StartPaymentAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> StartPaymentAsync(StorePaymentStartDTO input)
        {
            return Record(nameof(StartPaymentAsync), input);
        }

        /// <summary>Records ConfirmReturnAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ConfirmReturnAsync(StorePaymentReturnDTO input)
        {
            return Record(nameof(ConfirmReturnAsync), input);
        }

        /// <summary>Records PayOrderAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> PayOrderAsync(StorePayOrderDTO input)
        {
            return Record(nameof(PayOrderAsync), input);
        }
    }

    /// <summary>
    /// Hand-written fake of IStorePaymentWebhookService: answers the configured ResultArgs and records the key and the body.
    /// </summary>
    public sealed class FakeStorePaymentWebhookService: IStorePaymentWebhookService
    {
        /// <summary>Gets or sets the answer of ApplyWebhookAsync.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the keys received.</summary>
        public List<string?> Keys { get; } = [];

        /// <summary>Records the key and answers the configured result.</summary>
        /// <param name="pathKey">The key of the URL.</param>
        /// <param name="body">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ApplyWebhookAsync(string? pathKey, JsonElement body)
        {
            Keys.Add(pathKey);
            return Task.FromResult(Answer);
        }
    }

    /// <summary>
    /// Hand-written fake of IStorePaymentOfficeService: every method answers with the same configured ResultArgs and records its name and its argument.
    /// </summary>
    public sealed class FakeStorePaymentOfficeService: IStorePaymentOfficeService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received, or null for the methods that take none.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Records a call and returns the configured answer.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="argument">The argument received.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> Record(string name, object? argument)
        {
            Calls.Add(name);
            LastArgument = argument;
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetPaymentSettingsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetPaymentSettingsAsync()
        {
            return Record(nameof(GetPaymentSettingsAsync), null);
        }

        /// <summary>Records GetPaymentsAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetPaymentsAsync(StorePaymentQueryDTO query)
        {
            return Record(nameof(GetPaymentsAsync), query);
        }

        /// <summary>Records GetPaymentAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetPaymentAsync(StorePaymentIdDTO input)
        {
            return Record(nameof(GetPaymentAsync), input);
        }

        /// <summary>Records GetPaymentReportAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetPaymentReportAsync(StorePaymentReportQueryDTO query)
        {
            return Record(nameof(GetPaymentReportAsync), query);
        }

        /// <summary>Records ExportPaymentsAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ExportPaymentsAsync(StorePaymentQueryDTO query)
        {
            return Record(nameof(ExportPaymentsAsync), query);
        }

        /// <summary>Records SavePaymentSettingsAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SavePaymentSettingsAsync(StorePaymentSettingDTO input)
        {
            return Record(nameof(SavePaymentSettingsAsync), input);
        }

        /// <summary>Records GetPaymentAccountAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetPaymentAccountAsync()
        {
            return Record(nameof(GetPaymentAccountAsync), null);
        }

        /// <summary>Records SavePaymentAccountAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SavePaymentAccountAsync(StorePaymentAccountDTO input)
        {
            return Record(nameof(SavePaymentAccountAsync), input);
        }

        /// <summary>Records RequestRefundAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> RequestRefundAsync(StorePaymentRefundRequestDTO input)
        {
            return Record(nameof(RequestRefundAsync), input);
        }

        /// <summary>Records RetryRefundAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> RetryRefundAsync(StorePaymentRefundIdDTO input)
        {
            return Record(nameof(RetryRefundAsync), input);
        }

        /// <summary>Records MarkRefundDoneAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> MarkRefundDoneAsync(StorePaymentRefundDoneDTO input)
        {
            return Record(nameof(MarkRefundDoneAsync), input);
        }
    }

    /// <summary>
    /// Hand-written fake of IStorePaymentCallbackService: answers a configured signature check and a configured callback answer and records what it received.
    /// </summary>
    public sealed class FakeStorePaymentCallbackService: IStorePaymentCallbackService
    {
        /// <summary>Gets or sets the answer of ApplyCallbackAsync.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets or sets a value indicating whether the signature check passes.</summary>
        public bool SignatureValid { get; set; } = true;

        /// <summary>Gets the signature and body of the checks received, in order.</summary>
        public List<(string? Signature, string Body)> Checks { get; } = [];

        /// <summary>Gets the callbacks applied, in order.</summary>
        public List<StorePaymentCallbackDTO> Applied { get; } = [];

        /// <summary>Records the check and answers the configured result.</summary>
        /// <param name="signature">The signature.</param>
        /// <param name="body">The raw body.</param>
        /// <returns>The configured answer.</returns>
        public ResultArgs CheckSignature(string? signature, string body)
        {
            Checks.Add((signature, body));
            return SignatureValid ? new ResultArgs { StatusCode = ErrorCodes.Success } : new ResultArgs { StatusCode = ErrorCodes.UnAuthorized, StatusMessage = StorePaymentMessages.SignatureInvalid };
        }

        /// <summary>Records the callback and answers the configured result.</summary>
        /// <param name="input">The callback.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ApplyCallbackAsync(StorePaymentCallbackDTO input)
        {
            Applied.Add(input);
            return Task.FromResult(Answer);
        }
    }

    /// <summary>
    /// Hand-written fake of IStorePaymentJobService: records the batches of the rounds it was asked to run.
    /// </summary>
    public sealed class FakeStorePaymentJobService: IStorePaymentJobService
    {
        /// <summary>Gets the batches received, in order.</summary>
        public List<int> Batches { get; } = [];

        /// <summary>Records the round.</summary>
        /// <param name="batch">The batch size.</param>
        /// <returns>A success answer.</returns>
        public Task<ResultArgs> RunAsync(int batch)
        {
            Batches.Add(batch);
            return Task.FromResult(new ResultArgs());
        }
    }
}
