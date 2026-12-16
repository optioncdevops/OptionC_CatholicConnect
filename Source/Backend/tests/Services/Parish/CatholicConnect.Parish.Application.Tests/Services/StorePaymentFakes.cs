namespace CatholicConnect.Parish.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of IStorePaymentRepository: every read answers a configured result and every write a configured outcome; it records the calls and the arguments and can throw
    /// on every call.
    /// </summary>
    public sealed class FakeStorePaymentRepository: IStorePaymentRepository
    {
        /// <summary>Gets or sets the settings answered by GetSettingsAsync.</summary>
        public StorePaymentSettingResult Settings { get; set; } = new() { OnlinePaymentEnabled = true, AllowPayAtPickup = true, PaymentHoldMinutes = 30, HasAccount = true, HasKey = true, IsActive = true, IsCardEnabled = true, CanPay = true, AccountReady = true };

        /// <summary>Gets or sets the status answered by GetPaymentStatusAsync, or null for an order that is not the member's.</summary>
        public StorePaymentStatusResult? Status { get; set; } = new() { OrderId = 7, OrderNumber = "O-000007", OrderStatus = 12, StatusName = "Awaiting Payment", PaymentMode = 2, PaymentStatus = 1, PaymentStatusName = "Awaiting", Amount = 25.50m, CanRetry = true };

        /// <summary>Gets or sets the queue answered by GetPaymentsAsync.</summary>
        public StorePaymentQueueResult Queue { get; set; } = new() { Page = new PagedResult<StorePaymentRowResult> { Items = [new StorePaymentRowResult { AttemptId = 41, PaymentNumber = "PA-000041" }], TotalCount = 1, PageNumber = 1, PageSize = 10 }, Cards = new StorePaymentCardsResult { PaidCount = 1 } };

        /// <summary>Gets or sets the payment answered by GetPaymentAsync, or null for a payment that is not the parish's.</summary>
        public StorePaymentDetailResult? Payment { get; set; } = new()
        {
            Header = new StorePaymentHeaderResult { AttemptId = 41, OrderId = 7, Amount = 25.50m, Currency = "USD", GatewayReference = "FAKE-41", Status = 4 },
            Refunds = [new StorePaymentRefundRowResult { RefundId = 5, RefundNumber = "RF-000005", Amount = 10m, Status = 5, AttemptCount = 1 }]
        };

        /// <summary>Gets or sets the report answered by GetReportAsync.</summary>
        public StorePaymentReportResult Report { get; set; } = new() { Days = [new StorePaymentReportDayResult { PaidCount = 1, PaidAmount = 25.50m }], Totals = new StorePaymentReportTotalsResult { PaidCount = 1, PaidAmount = 25.50m, NetAmount = 25.50m } };

        /// <summary>Gets or sets the refunds answered by GetPendingRefundsAsync.</summary>
        public List<StorePaymentRefundPendingResult> Pending { get; set; } = [];

        /// <summary>Gets or sets the outcome answered by SaveSettingsAsync.</summary>
        public StoreOutcomeResult SettingsOutcome { get; set; } = new() { Result = (int)StoreSaveStatus.Done };

        /// <summary>Gets or sets the outcome answered by SaveAccountAsync.</summary>
        public StorePaymentAccountOutcomeResult AccountOutcome { get; set; } = new() { Result = (int)StoreSaveStatus.Done, HasOrgKey = true, HasAppKey = true, CanPay = true };

        /// <summary>Gets or sets the settings answered by GetAccountAsync (null: unknown parish).</summary>
        public StorePaymentAccountResult? Account { get; set; } = new() { ParishId = 12, ProviderOrganizationId = 900, HasOrgKey = true, HasAppKey = false, IsCardEnabled = true, IsAchEnabled = false };

        /// <summary>Gets or sets the outcome answered by StartAttemptAsync.</summary>
        public StorePaymentAttemptResult Attempt { get; set; } = new()
        {
            Result = (int)StoreSaveStatus.Done,
            AttemptId = 41,
            PaymentNumber = "PA-000041",
            OrderId = 7,
            OrderNumber = "O-000007",
            Amount = 25.50m,
            Currency = "USD",
            Status = 1,
            OrgKey = "merchant-key",
            MemberFirstName = "Mary",
            MemberLastName = "Smith",
            MemberEmail = "mary@example.org"
        };

        /// <summary>Gets or sets the outcome answered by RecordStartAsync.</summary>
        public StorePaymentRecordResult StartRecord { get; set; } = new() { Result = (int)StoreSaveStatus.Done, AttemptId = 41, Status = 2 };

        /// <summary>Gets or sets the outcome answered by ApplyEventAsync.</summary>
        public StorePaymentEventResult EventOutcome { get; set; } = new() { Result = 1, Outcome = 1, AttemptId = 41, OrderId = 7, ParishId = 12, OrderNumber = "O-000007", MemberUserId = 31, MarkedPaid = true };

        /// <summary>Gets or sets the answer of ExpireAsync.</summary>
        public StorePaymentJobResult Job { get; set; } = new() { Expired = 2 };

        /// <summary>Gets or sets the outcome answered by RequestRefundAsync.</summary>
        public StorePaymentRefundOutcomeResult RefundOutcome { get; set; } = new() { Result = (int)StoreSaveStatus.Done, RefundId = 5, RefundNumber = "RF-000005", AttemptId = 41, OrderId = 7, ParishId = 12, Amount = 10m, Currency = "USD", GatewayReference = "FAKE-41", Status = 1 };

        /// <summary>Gets or sets the outcome answered by RecordRefundAsync.</summary>
        public StorePaymentRefundRecordResult RefundRecord { get; set; } = new() { Result = (int)StoreSaveStatus.Done, RefundId = 5, Status = 3 };

        /// <summary>Gets or sets the outcome answered by MarkRefundDoneAsync.</summary>
        public StorePaymentRefundRecordResult DoneOutcome { get; set; } = new() { Result = (int)StoreSaveStatus.Done, RefundId = 5, Status = 3 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the arguments received, in order.</summary>
        public List<object?> Arguments { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? ReceivedArgument => Arguments.LastOrDefault();

        /// <summary>Records a call, throws when asked to, and keeps the argument.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="argument">The argument received.</param>
        public void Record(string name, object? argument)
        {
            Calls.Add(name);
            Arguments.Add(argument);
            if (Throws)
            {
                throw new InvalidOperationException("database down");
            }
        }

        /// <summary>Records GetSettingsAsync.</summary>
        /// <returns>The configured settings.</returns>
        public Task<StorePaymentSettingResult> GetSettingsAsync()
        {
            Record(nameof(GetSettingsAsync), null);
            return Task.FromResult(Settings);
        }

        /// <summary>Records GetPaymentStatusAsync.</summary>
        /// <param name="input">The order and attempt.</param>
        /// <returns>The configured status.</returns>
        public Task<StorePaymentStatusResult?> GetPaymentStatusAsync(StorePaymentStatusDTO input)
        {
            Record(nameof(GetPaymentStatusAsync), input);
            return Task.FromResult(Status);
        }

        /// <summary>Records GetPaymentsAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured queue.</returns>
        public Task<StorePaymentQueueResult> GetPaymentsAsync(StorePaymentQueryDTO query)
        {
            Record(nameof(GetPaymentsAsync), query);
            return Task.FromResult(Queue);
        }

        /// <summary>Records GetPaymentAsync.</summary>
        /// <param name="input">The attempt.</param>
        /// <returns>The configured payment.</returns>
        public Task<StorePaymentDetailResult?> GetPaymentAsync(StorePaymentIdDTO input)
        {
            Record(nameof(GetPaymentAsync), input);
            return Task.FromResult(Payment);
        }

        /// <summary>Records GetReportAsync.</summary>
        /// <param name="query">The days.</param>
        /// <returns>The configured report.</returns>
        public Task<StorePaymentReportResult> GetReportAsync(StorePaymentReportQueryDTO query)
        {
            Record(nameof(GetReportAsync), query);
            return Task.FromResult(Report);
        }

        /// <summary>Records GetPendingRefundsAsync.</summary>
        /// <param name="lookup">The lookup.</param>
        /// <returns>The configured refunds.</returns>
        public Task<List<StorePaymentRefundPendingResult>> GetPendingRefundsAsync(StorePaymentRefundLookupDTO lookup)
        {
            Record(nameof(GetPendingRefundsAsync), lookup);
            return Task.FromResult(Pending);
        }

        /// <summary>Records SaveSettingsAsync.</summary>
        /// <param name="input">The settings.</param>
        /// <returns>The configured outcome.</returns>
        public Task<StoreOutcomeResult> SaveSettingsAsync(StorePaymentSettingDTO input)
        {
            Record(nameof(SaveSettingsAsync), input);
            return Task.FromResult(SettingsOutcome);
        }

        /// <summary>Records GetAccountAsync.</summary>
        /// <returns>The configured settings.</returns>
        public Task<StorePaymentAccountResult?> GetAccountAsync()
        {
            Record(nameof(GetAccountAsync), null);
            return Task.FromResult(Account);
        }

        /// <summary>Gets or sets the keys answered by GetProviderKeysAsync.</summary>
        public StorePaymentProviderKeyResult? ProviderKeys { get; set; } = new() { ParishId = 12, ProviderOrganizationId = 900, OrgKey = "org-key", AppKey = "app-key", IsActive = true, IsCardEnabled = true, IsAchEnabled = true };

        /// <summary>Records GetProviderKeysAsync.</summary>
        /// <param name="input">The passphrase.</param>
        /// <returns>The configured keys.</returns>
        public Task<StorePaymentProviderKeyResult?> GetProviderKeysAsync(StorePaymentKeyQueryDTO input)
        {
            Record(nameof(GetProviderKeysAsync), input);
            return Task.FromResult(ProviderKeys);
        }

        /// <summary>Gets or sets the attempts answered by FindByReferenceAsync.</summary>
        public List<StorePaymentReferenceResult> ByReference { get; set; } = [new() { AttemptId = 41, ParishId = 12, Amount = 25.50m, Status = 3 }];

        /// <summary>Records FindByReferenceAsync.</summary>
        /// <param name="input">The reference.</param>
        /// <returns>The configured attempts.</returns>
        public Task<List<StorePaymentReferenceResult>> FindByReferenceAsync(StorePaymentReferenceDTO input)
        {
            Record(nameof(FindByReferenceAsync), input);
            return Task.FromResult(ByReference);
        }

        /// <summary>Records SaveAccountAsync.</summary>
        /// <param name="input">The account.</param>
        /// <returns>The configured outcome.</returns>
        public Task<StorePaymentAccountOutcomeResult> SaveAccountAsync(StorePaymentAccountSaveDTO input)
        {
            Record(nameof(SaveAccountAsync), input);
            return Task.FromResult(AccountOutcome);
        }

        /// <summary>Records StartAttemptAsync.</summary>
        /// <param name="input">The order, key and passphrase.</param>
        /// <returns>The configured outcome.</returns>
        public Task<StorePaymentAttemptResult> StartAttemptAsync(StorePaymentAttemptStartDTO input)
        {
            Record(nameof(StartAttemptAsync), input);
            return Task.FromResult(Attempt);
        }

        /// <summary>Records RecordStartAsync.</summary>
        /// <param name="input">The page expiry or failure.</param>
        /// <returns>The configured outcome.</returns>
        public Task<StorePaymentRecordResult> RecordStartAsync(StorePaymentStartRecordDTO input)
        {
            Record(nameof(RecordStartAsync), input);
            return Task.FromResult(StartRecord);
        }

        /// <summary>Gets the method records received, in order.</summary>
        public List<StorePaymentMethodRecordDTO> MethodRecords { get; } = [];

        /// <summary>Gets or sets the exception RecordMethodAsync throws once the fuzeID is written, or null.</summary>
        public Exception? FuzeRecordThrows { get; set; }

        /// <summary>Records RecordMethodAsync.</summary>
        /// <param name="input">The method or the fuzeID.</param>
        /// <returns>Written.</returns>
        public Task<StoreOutcomeResult> RecordMethodAsync(StorePaymentMethodRecordDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            Record(nameof(RecordMethodAsync), input);
            MethodRecords.Add(input);
            return input.FuzeId is not null && FuzeRecordThrows is not null ? Task.FromException<StoreOutcomeResult>(FuzeRecordThrows) : Task.FromResult(new StoreOutcomeResult { Result = 1 });
        }

        /// <summary>Records ApplyEventAsync.</summary>
        /// <param name="input">The event.</param>
        /// <returns>The configured outcome.</returns>
        public Task<StorePaymentEventResult> ApplyEventAsync(StorePaymentEventDTO input)
        {
            Record(nameof(ApplyEventAsync), input);
            return Task.FromResult(EventOutcome);
        }

        /// <summary>Records ExpireAsync.</summary>
        /// <param name="batch">The batch size.</param>
        /// <returns>The configured answer.</returns>
        public Task<StorePaymentJobResult> ExpireAsync(int batch)
        {
            Record(nameof(ExpireAsync), batch);
            return Task.FromResult(Job);
        }

        /// <summary>Records RequestRefundAsync.</summary>
        /// <param name="input">The refund request.</param>
        /// <returns>The configured outcome.</returns>
        public Task<StorePaymentRefundOutcomeResult> RequestRefundAsync(StorePaymentRefundCreateDTO input)
        {
            Record(nameof(RequestRefundAsync), input);
            return Task.FromResult(RefundOutcome);
        }

        /// <summary>Records RecordRefundAsync.</summary>
        /// <param name="input">The refund result.</param>
        /// <returns>The configured outcome.</returns>
        public Task<StorePaymentRefundRecordResult> RecordRefundAsync(StorePaymentRefundResultDTO input)
        {
            Record(nameof(RecordRefundAsync), input);
            return Task.FromResult(RefundRecord);
        }

        /// <summary>Records MarkRefundDoneAsync.</summary>
        /// <param name="input">The refund and the reference.</param>
        /// <returns>The configured outcome.</returns>
        public Task<StorePaymentRefundRecordResult> MarkRefundDoneAsync(StorePaymentRefundDoneDTO input)
        {
            Record(nameof(MarkRefundDoneAsync), input);
            return Task.FromResult(DoneOutcome);
        }
    }

    /// <summary>
    /// Hand-written fake of IStoreRefundService: records the lookups and the refunds it was asked to send and answers a configured result.
    /// </summary>
    public sealed class FakeStoreRefundService: IStoreRefundService
    {
        /// <summary>Gets or sets the answer of SendRefundAsync.</summary>
        public ResultArgs SendAnswer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = StorePaymentMessages.RefundSent };

        /// <summary>Gets the lookups received by SendRefundsAsync, in order.</summary>
        public List<StorePaymentRefundLookupDTO> Lookups { get; } = [];

        /// <summary>Gets the refunds received by SendRefundAsync, in order.</summary>
        public List<StorePaymentRefundDueResult> Sent { get; } = [];

        /// <summary>Records SendRefundsAsync.</summary>
        /// <param name="lookup">The lookup.</param>
        /// <returns>A success answer.</returns>
        public Task<ResultArgs> SendRefundsAsync(StorePaymentRefundLookupDTO lookup)
        {
            Lookups.Add(lookup);
            return Task.FromResult(new ResultArgs());
        }

        /// <summary>Records SendRefundAsync.</summary>
        /// <param name="refund">The refund.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SendRefundAsync(StorePaymentRefundDueResult refund)
        {
            Sent.Add(refund);
            return Task.FromResult(SendAnswer);
        }
    }

    /// <summary>
    /// Hand-written scripted IPaymentGateway: answers configured results, records the requests and can throw on a refund.
    /// </summary>
    public sealed class ScriptedPaymentGateway: IPaymentGateway
    {
        /// <summary>Gets the name of the provider.</summary>
        public string ProviderName => "Scripted";

        /// <summary>Gets or sets a value indicating whether the gateway refunds.</summary>
        public bool CanRefund { get; set; } = true;

        /// <summary>Gets a value indicating whether the gateway refunds.</summary>
        public bool SupportsRefund => CanRefund;

        /// <summary>Gets a value indicating whether the gateway answers a status.</summary>
        public bool SupportsStatusInquiry => false;

        /// <summary>Gets or sets the answer of StartCheckoutAsync.</summary>
        public PaymentCheckoutResult Checkout { get; set; } = new() { Outcome = PaymentCheckoutOutcome.Opened, ProfileUrl = "https://pay.example/hosted#token", PageExpiresAt = new DateTime(2026, 11, 27, 12, 0, 0, DateTimeKind.Utc) };

        /// <summary>Gets or sets the answer of RefundAsync.</summary>
        public PaymentRefundResult RefundAnswer { get; set; } = new() { Outcome = PaymentRefundOutcome.Done, GatewayRefundReference = "RF-REF-1" };

        /// <summary>Gets or sets an exception RefundAsync throws, or null.</summary>
        public Exception? RefundThrows { get; set; }

        /// <summary>Gets the checkout requests received.</summary>
        public List<PaymentCheckoutRequest> Checkouts { get; } = [];

        /// <summary>Gets the refund requests received.</summary>
        public List<PaymentRefundRequest> Refunds { get; } = [];

        /// <summary>Records the checkout request.</summary>
        /// <param name="request">The request.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>The configured answer.</returns>
        public Task<PaymentCheckoutResult> StartCheckoutAsync(PaymentCheckoutRequest request, CancellationToken cancellationToken = default)
        {
            Checkouts.Add(request);
            return Task.FromResult(Checkout);
        }

        /// <summary>Answers Unknown.</summary>
        /// <param name="request">The request.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>Unknown.</returns>
        public Task<PaymentStatusResult> GetStatusAsync(PaymentStatusRequest request, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new PaymentStatusResult { Outcome = PaymentStatusOutcome.Unknown });
        }

        /// <summary>Records the refund request and answers or throws as configured.</summary>
        /// <param name="request">The request.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>The configured answer.</returns>
        public Task<PaymentRefundResult> RefundAsync(PaymentRefundRequest request, CancellationToken cancellationToken = default)
        {
            Refunds.Add(request);
            return RefundThrows is null ? Task.FromResult(RefundAnswer) : throw RefundThrows;
        }
    }

    /// <summary>
    /// Hand-written fake of IAuthenticationService for the services that check a second feature: answers one configured status for the feature access check and records it.
    /// </summary>
    public sealed class FakeAccessService: IAuthenticationService
    {
        /// <summary>Gets or sets the status code CheckFeatureAccessAsync answers.</summary>
        public long AccessStatus { get; set; } = ErrorCodes.Success;

        /// <summary>Gets the features checked, with whether a write was required.</summary>
        public List<(ParishFeature Feature, bool RequiresWrite)> Checks { get; } = [];

        /// <summary>Records the check and answers the configured status.</summary>
        /// <param name="feature">The feature.</param>
        /// <param name="requiresWrite">Whether a write is required.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> CheckFeatureAccessAsync(ParishFeature feature, bool requiresWrite)
        {
            Checks.Add((feature, requiresWrite));
            return Task.FromResult(new ResultArgs { StatusCode = AccessStatus });
        }

        /// <summary>Not used.</summary>
        /// <returns>A default answer.</returns>
        public Task<ResultArgs> GetSessionAsync()
        {
            return Task.FromResult(new ResultArgs());
        }

        /// <summary>Not used.</summary>
        /// <param name="input">Ignored.</param>
        /// <returns>A default answer.</returns>
        public Task<ResultArgs> SignInAsync(SignInDTO input)
        {
            return Task.FromResult(new ResultArgs());
        }

        /// <summary>Not used.</summary>
        /// <param name="input">Ignored.</param>
        /// <returns>A default answer.</returns>
        public Task<ResultArgs> SwitchRoleAsync(SwitchRoleDTO input)
        {
            return Task.FromResult(new ResultArgs());
        }

        /// <summary>Not used.</summary>
        /// <param name="input">Ignored.</param>
        /// <returns>A default answer.</returns>
        public Task<ResultArgs> SwitchParishAsync(SwitchParishDTO input)
        {
            return Task.FromResult(new ResultArgs());
        }

        /// <summary>Not used.</summary>
        /// <param name="input">Ignored.</param>
        /// <returns>A default answer.</returns>
        public Task<ResultArgs> ChangePasswordAsync(ChangePasswordDTO input)
        {
            return Task.FromResult(new ResultArgs());
        }

        /// <summary>Not used.</summary>
        /// <param name="input">Ignored.</param>
        /// <returns>A default answer.</returns>
        public Task<ResultArgs> ConsumeLoginTransferAsync(ConsumeLoginTransferDTO input)
        {
            return Task.FromResult(new ResultArgs());
        }
    }

    /// <summary>
    /// A clock that stands still, for the age of a payment return.
    /// </summary>
    /// <param name="now">The time the clock shows.</param>
    public sealed class StoppedClock(DateTimeOffset now): TimeProvider
    {
        /// <summary>Gets the time the clock shows.</summary>
        /// <returns>The fixed time.</returns>
        public override DateTimeOffset GetUtcNow()
        {
            return now;
        }
    }
    /// <summary>
    /// Hand-written fake of IStorePaymentGateway: accepts or refuses an Organization Key and records the key it was asked about.
    /// </summary>
    public sealed class FakeStorePaymentGateway: IStorePaymentGateway
    {
        /// <summary>Gets or sets a value indicating whether the provider accepts an Organization Key.</summary>
        public bool KeyAccepted { get; set; } = true;

        /// <summary>Gets the Organization Key of the last call (null: never called).</summary>
        public string? KeyChecked { get; private set; }

        /// <summary>Records the key and returns the configured answer.</summary>
        /// <param name="orgKey">The Organization Key entered.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>The configured answer.</returns>
        public Task<bool> CheckOrganizationKeyAsync(string orgKey, CancellationToken cancellationToken = default)
        {
            KeyChecked = orgKey;
            return Task.FromResult(KeyAccepted);
        }

        /// <summary>Gets or sets the answer of CreateAccountAsync.</summary>
        public StorePaymentAccountGatewayResult Account { get; set; } = new() { IsCreated = true, Token = "tok-1", TokenSf = "sf-1" };

        /// <summary>Gets or sets the answer of ChargeAsync.</summary>
        public StorePaymentChargeGatewayResult Charge { get; set; } = new() { IsApproved = true, ProviderReference = "TR-900" };

        /// <summary>Gets or sets the exception ChargeAsync throws, or null.</summary>
        public Exception? ChargeThrows { get; set; }

        /// <summary>Gets the account requests received.</summary>
        public List<StorePaymentAccountRequestDTO> Accounts { get; } = [];

        /// <summary>Gets the charges received.</summary>
        public List<StorePaymentChargeDTO> Charges { get; } = [];

        /// <summary>Records the request and returns the configured answer.</summary>
        /// <param name="request">The method as typed.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>The configured answer.</returns>
        public Task<StorePaymentAccountGatewayResult> CreateAccountAsync(StorePaymentAccountRequestDTO request, CancellationToken cancellationToken = default)
        {
            Accounts.Add(request);
            return Task.FromResult(Account);
        }

        /// <summary>Records the charge and returns the configured answer, or throws.</summary>
        /// <param name="request">The charge.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>The configured answer.</returns>
        public Task<StorePaymentChargeGatewayResult> ChargeAsync(StorePaymentChargeDTO request, CancellationToken cancellationToken = default)
        {
            Charges.Add(request);
            return ChargeThrows is null ? Task.FromResult(Charge) : Task.FromException<StorePaymentChargeGatewayResult>(ChargeThrows);
        }
    }
}
