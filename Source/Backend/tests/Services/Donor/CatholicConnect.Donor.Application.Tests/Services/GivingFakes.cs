namespace CatholicConnect.Donor.Application.Tests.Services
{
    /// <summary>
    /// In-memory IGivingRepository: answers the configured form and save outcome, records the inputs and can throw.
    /// </summary>
    public sealed class FakeGivingRepository: IGivingRepository
    {
        /// <summary>Gets or sets the form; null = an event or organisation that is not the caller's.</summary>
        public DonationFormResult? Form { get; set; } = new() { Header = new DonationFormHeaderResult { EventId = 27, EventName = "Annual Retreat", OrganizationId = 1040 }, Setup = new PaymentSetupResult { OrganizationId = 1040, ProviderOrganizationId = 55, ProviderUserId = 66 } };

        /// <summary>Gets the forms per event id; an event listed here answers its form (null = not the caller's) instead of Form.</summary>
        public Dictionary<int, DonationFormResult?> Forms { get; } = [];

        /// <summary>Gets or sets the outcome code of a save.</summary>
        public int Outcome { get; set; } = (int)GivingOutcome.Done;

        /// <summary>Gets the outcome codes of the next creates, in order; when empty a create answers Outcome.</summary>
        public Queue<int> Outcomes { get; } = new();

        /// <summary>Gets the inputs of every create, in order.</summary>
        public List<DonationSaveDTO> Creates { get; } = [];

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last input received.</summary>
        public object? LastInput { get; private set; }

        /// <summary>Returns the configured form.</summary>
        /// <param name="target">The target.</param>
        /// <returns>The form.</returns>
        public Task<DonationFormResult?> GetFormAsync(DonationTargetDTO target)
        {
            ArgumentNullException.ThrowIfNull(target);
            Seen(nameof(GetFormAsync), target);
            return Task.FromResult(target.EventId is int eventId && Forms.TryGetValue(eventId, out var form) ? form : Form);
        }

        /// <summary>Returns the next queued outcome, else the configured one: donation 501 for the first create (502 for the second, and so on), schedule 0 for one-time or 77 with 12 instalments.</summary>
        /// <param name="input">The donation.</param>
        /// <returns>The outcome.</returns>
        public Task<GivingSaveResult> CreateAsync(DonationSaveDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            Seen(nameof(CreateAsync), input);
            Creates.Add(input);
            bool oneTime = input.DonationFrequency == GivingLimits.FrequencyOneTime;
            int outcome = Outcomes.Count > 0 ? Outcomes.Dequeue() : Outcome;
            return Task.FromResult(new GivingSaveResult { Outcome = outcome, DonationId = 500 + Creates.Count, ScheduleId = oneTime ? 0 : 77, InstalmentCount = oneTime ? 1 : 12, OrganizationId = 1040 });
        }

        /// <summary>Gets or sets the schedule form; null = a record that is not the caller's.</summary>
        public ScheduleFormResult? Schedule { get; set; } = new() { Header = new DonationFormHeaderResult { EventId = 27, EventName = "Annual Retreat", OrganizationId = 1040 }, Setup = new PaymentSetupResult { OrganizationId = 1040, ProviderOrganizationId = 55, ProviderUserId = 66 }, IsEditable = true, Schedule = new ScheduleValuesResult { ScheduleId = 77, DonationFrequency = GivingLimits.FrequencyWeekly } };

        /// <summary>Returns the configured schedule form.</summary>
        /// <param name="key">The record.</param>
        /// <returns>The form.</returns>
        public Task<ScheduleFormResult?> GetScheduleAsync(ScheduleKeyDTO key)
        {
            Seen(nameof(GetScheduleAsync), key);
            return Task.FromResult(Schedule);
        }

        /// <summary>Returns one row of the single list.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The page.</returns>
        public Task<DonationPagedResult<SingleGivingResult>> GetSingleGivingAsync(SingleGivingQueryDTO query)
        {
            Seen(nameof(GetSingleGivingAsync), query);
            return Task.FromResult(new DonationPagedResult<SingleGivingResult> { Items = [new SingleGivingResult { RecordId = 501, Amount = 100m }], TotalCount = 1, TotalAmount = 100m });
        }

        /// <summary>Returns one schedule of the recurring list.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The page.</returns>
        public Task<PagedResult<RecurringGivingResult>> GetRecurringGivingAsync(RecurringGivingQueryDTO query)
        {
            Seen(nameof(GetRecurringGivingAsync), query);
            return Task.FromResult(new PagedResult<RecurringGivingResult> { Items = [new RecurringGivingResult { ScheduleId = 77 }], TotalCount = 1 });
        }

        /// <summary>Returns one failed donation.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The page.</returns>
        public Task<DonationPagedResult<FailedDonationResult>> GetFailedDonationsAsync(FailedDonationQueryDTO query)
        {
            Seen(nameof(GetFailedDonationsAsync), query);
            return Task.FromResult(new DonationPagedResult<FailedDonationResult> { Items = [new FailedDonationResult { RecordId = 9 }], TotalCount = 1, TotalAmount = 15m });
        }

        /// <summary>Returns the configured outcome: the pledge 501 paid now (frequency 1), else schedule 77 with 4 instalments.</summary>
        /// <param name="key">The record.</param>
        /// <param name="input">The values.</param>
        /// <returns>The outcome.</returns>
        public Task<GivingSaveResult> UpdateAsync(ScheduleKeyDTO key, DonationValuesDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            Seen(nameof(UpdateAsync), input);
            bool oneTime = input.DonationFrequency == GivingLimits.FrequencyOneTime;
            return Task.FromResult(new GivingSaveResult { Outcome = Outcome, DonationId = 501, ScheduleId = oneTime ? 0 : 77, InstalmentCount = oneTime ? 1 : 4, OrganizationId = 1040 });
        }

        /// <summary>Returns the configured outcome with 3 instalments cancelled.</summary>
        /// <param name="input">The stop.</param>
        /// <returns>The outcome.</returns>
        public Task<GivingSaveResult> StopAsync(ScheduleStopDTO input)
        {
            Seen(nameof(StopAsync), input);
            return Task.FromResult(new GivingSaveResult { Outcome = Outcome, ScheduleId = 77, InstalmentCount = 3, OrganizationId = 1040 });
        }

        /// <summary>Records a call and throws when configured.</summary>
        /// <param name="name">The method.</param>
        /// <param name="input">The input.</param>
        private void Seen(string name, object? input)
        {
            Calls.Add(name);
            LastInput = input;
            if (Throws)
            {
                throw new InvalidOperationException(name);
            }
        }
    }

    /// <summary>
    /// In-memory IPaymentRepository: answers the configured outcome and status, records the inputs and can throw.
    /// </summary>
    public sealed class FakePaymentRepository: IPaymentRepository
    {
        /// <summary>Gets or sets the outcome code.</summary>
        public int Outcome { get; set; } = (int)GivingOutcome.Done;

        /// <summary>Gets the outcome codes of the next applies, in order; when empty an apply answers Outcome.</summary>
        public Queue<int> Outcomes { get; } = new();

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the inputs of every apply, in order.</summary>
        public List<PaymentApplyDTO> Applies { get; } = [];

        /// <summary>Gets the last apply input.</summary>
        public PaymentApplyDTO? LastApply { get; private set; }

        /// <summary>Gets the webhook updates applied, in order.</summary>
        public List<PaymentStatusDTO> Webhooks { get; } = [];

        /// <summary>Gets or sets the payment a reference is routed to, or null.</summary>
        public PaymentReferenceResult? Found { get; set; } = new() { DonationId = 501, OrganizationId = 1040, Kind = PaymentLimits.ReferenceSale };

        /// <summary>Gets or sets the donation a void or refund reads, or null.</summary>
        public PaymentReversalSourceResult? Source { get; set; } = new() { DonationId = 501, Amount = 25m, PaymentStatusId = (int)PaymentStatus.Funded, ProviderReference = "313991068494501", ProviderFuzeId = 42, OrganizationId = 1040, MethodType = PaymentLimits.MethodCard, Token = "TOKEN-1", CardType = PaymentLimits.CardVisa };

        /// <summary>Gets the void and refund attempts recorded, in order.</summary>
        public List<PaymentReversalSaveDTO> Reversals { get; } = [];

        /// <summary>Gets the batches the next claims answer, in order; when empty a claim answers no row.</summary>
        public Queue<List<DueInstalmentResult>> DueBatches { get; } = new();

        /// <summary>Gets the claim queries, in order.</summary>
        public List<RecurringChargeQueryDTO> Claims { get; } = [];

        /// <summary>Records the apply and answers the next queued outcome, else the configured one, with the sent status and reference.</summary>
        /// <param name="input">The donation and the gateway result.</param>
        /// <returns>The outcome.</returns>
        public Task<PaymentApplyResult> ApplyResultAsync(PaymentApplyDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            LastApply = input;
            Applies.Add(input);
            if (Throws)
            {
                throw new InvalidOperationException(nameof(ApplyResultAsync));
            }

            int outcome = Outcomes.Count > 0 ? Outcomes.Dequeue() : Outcome;
            return Task.FromResult(new PaymentApplyResult { Outcome = outcome, DonationId = input.DonationId, PaymentStatusId = outcome == (int)GivingOutcome.Done ? input.PaymentStatusId : (int)PaymentStatus.Pending, ProviderReference = input.ProviderReference });
        }

        /// <summary>Records the webhook update and answers the configured outcome with the sent status.</summary>
        /// <param name="input">The update.</param>
        /// <returns>The outcome.</returns>
        public Task<PaymentApplyResult> ApplyWebhookAsync(PaymentStatusDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            Webhooks.Add(input);
            return Throws ? throw new InvalidOperationException(nameof(ApplyWebhookAsync)) : Task.FromResult(new PaymentApplyResult { Outcome = Outcome, DonationId = 501, PaymentStatusId = input.PaymentStatusId, ProviderReference = input.ProviderReference });
        }

        /// <summary>Records the claim and answers the next queued batch, else no row; throws when Throws.</summary>
        /// <param name="query">The claim.</param>
        /// <returns>The batch.</returns>
        public Task<List<DueInstalmentResult>> ClaimDueInstalmentsAsync(RecurringChargeQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            Claims.Add(query);
            if (Throws)
            {
                throw new InvalidOperationException(nameof(ClaimDueInstalmentsAsync));
            }

            return Task.FromResult(DueBatches.Count > 0 ? DueBatches.Dequeue() : []);
        }

        /// <summary>Answers Found, or throws.</summary>
        /// <param name="reference">The reference.</param>
        /// <returns>The payment, or null.</returns>
        public Task<PaymentReferenceResult?> FindByReferenceAsync(string reference)
        {
            return Throws ? throw new InvalidOperationException(nameof(FindByReferenceAsync)) : Task.FromResult(Found);
        }

        /// <summary>Answers Source, or throws.</summary>
        /// <param name="key">The donation.</param>
        /// <returns>The donation, or null.</returns>
        public Task<PaymentReversalSourceResult?> GetReversalSourceAsync(PaymentReversalKeyDTO key)
        {
            ArgumentNullException.ThrowIfNull(key);
            return Throws ? throw new InvalidOperationException(nameof(GetReversalSourceAsync)) : Task.FromResult(Source);
        }

        /// <summary>Gets or sets the outcome code of the next void / refund claims (Done unless a test sets it).</summary>
        public int ClaimOutcome { get; set; } = (int)GivingOutcome.Done;

        /// <summary>Gets the void / refund claims, in order.</summary>
        public List<PaymentReversalClaimDTO> ReversalClaims { get; } = [];

        /// <summary>Records the claim and answers ClaimOutcome with the claimed attempt 7; throws when Throws.</summary>
        /// <param name="input">The donation and the kind.</param>
        /// <returns>The outcome.</returns>
        public Task<PaymentReversalResult> ClaimReversalAsync(PaymentReversalClaimDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            ReversalClaims.Add(input);
            return Throws ? throw new InvalidOperationException(nameof(ClaimReversalAsync)) : Task.FromResult(new PaymentReversalResult { Outcome = ClaimOutcome, RefundId = ClaimOutcome == (int)GivingOutcome.Done ? 7 : 0, PaymentStatusId = Source?.PaymentStatusId ?? 0 });
        }

        /// <summary>Records the attempt and answers Outcome with Cancelled or Reversal (by the last claim's kind) when it succeeded.</summary>
        /// <param name="input">The attempt.</param>
        /// <returns>The outcome.</returns>
        public Task<PaymentReversalResult> RecordReversalAsync(PaymentReversalSaveDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            Reversals.Add(input);
            int kind = ReversalClaims.Count > 0 ? ReversalClaims[^1].Kind : PaymentLimits.ReversalVoid;
            int status = input.StatusCode != 0 ? Source?.PaymentStatusId ?? 0 : kind == PaymentLimits.ReversalVoid ? (int)PaymentStatus.Cancelled : (int)PaymentStatus.Reversal;
            return Throws ? throw new InvalidOperationException(nameof(RecordReversalAsync)) : Task.FromResult(new PaymentReversalResult { Outcome = Outcome, RefundId = 7, PaymentStatusId = status });
        }
    }

    /// <summary>
    /// In-memory IPaymentProviderRepository: answers the configured key and settings, records the inputs and can throw.
    /// </summary>
    public sealed class FakePaymentProviderRepository: IPaymentProviderRepository
    {
        /// <summary>Gets or sets the key answered, or null.</summary>
        public PaymentOrganizationKeyResult? Key { get; set; } = new() { OrganizationId = 1040, ProviderOrganizationId = 900, OrgKey = "ORG-KEY", AppKey = "APP-KEY", IsActive = true, IsCardEnabled = true, IsAchEnabled = true };

        /// <summary>Gets or sets the settings answered, or null.</summary>
        public PaymentSettingsResult? Settings { get; set; } = new() { OrganizationId = 1040, ProviderOrganizationId = 900, HasOrgKey = true, IsCardEnabled = true };

        /// <summary>Gets or sets the outcome of a save.</summary>
        public int Outcome { get; set; } = (int)GivingOutcome.Done;

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the key queries, in order.</summary>
        public List<PaymentOrganizationKeyQueryDTO> KeyQueries { get; } = [];

        /// <summary>Gets the saved settings, in order.</summary>
        public List<PaymentSettingsSaveDTO> Saves { get; } = [];

        /// <summary>Records the query and answers Key.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The key.</returns>
        public Task<PaymentOrganizationKeyResult?> GetOrganizationKeyAsync(PaymentOrganizationKeyQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            KeyQueries.Add(query);
            return Throws ? throw new InvalidOperationException(nameof(GetOrganizationKeyAsync)) : Task.FromResult(Key);
        }

        /// <summary>Answers Settings.</summary>
        /// <returns>The settings.</returns>
        public Task<PaymentSettingsResult?> GetSettingsAsync()
        {
            return Throws ? throw new InvalidOperationException(nameof(GetSettingsAsync)) : Task.FromResult(Settings);
        }

        /// <summary>Records the save and answers Outcome.</summary>
        /// <param name="input">The settings.</param>
        /// <returns>The outcome.</returns>
        public Task<PaymentOrganizationSettingsResult> SaveSettingsAsync(PaymentSettingsSaveDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            Saves.Add(input);
            return Throws ? throw new InvalidOperationException(nameof(SaveSettingsAsync)) : Task.FromResult(new PaymentOrganizationSettingsResult { Outcome = Outcome, OrganizationId = input.OrganizationId, CanPay = input.IsCardEnabled || input.IsAchEnabled });
        }
    }

    /// <summary>
    /// In-memory IPaymentMethodRepository: answers the configured methods and outcome, records the inputs and can throw.
    /// </summary>
    public sealed class FakePaymentMethodRepository: IPaymentMethodRepository
    {
        /// <summary>Gets or sets the method a charge reads, or null.</summary>
        public PaymentMethodChargeResult? Method { get; set; } = new() { PaymentMethodId = 31, OrganizationId = 1040, MethodType = PaymentLimits.MethodCard, Token = "TOKEN-1", Last4 = "1111", CardType = PaymentLimits.CardVisa };

        /// <summary>Gets or sets the Primary method answered, or null.</summary>
        public PaymentMethodChargeResult? Primary { get; set; } = new() { PaymentMethodId = 32, OrganizationId = 1040, MethodType = PaymentLimits.MethodCard, Token = "TOKEN-P", Last4 = "4242", CardType = PaymentLimits.CardVisa };

        /// <summary>Gets or sets the outcome of an add, Primary change or delete.</summary>
        public int Outcome { get; set; } = (int)GivingOutcome.Done;

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the stored methods, in order.</summary>
        public List<PaymentMethodSaveDTO> Adds { get; } = [];

        /// <summary>Gets the Primary queries, in order.</summary>
        public List<PaymentMethodPrimaryQueryDTO> PrimaryQueries { get; } = [];

        /// <summary>Gets the lookups of a charge, in order.</summary>
        public List<PaymentMethodLookupDTO> Lookups { get; } = [];

        /// <summary>Answers one listed method, or throws.</summary>
        /// <param name="query">The organisation.</param>
        /// <returns>The methods.</returns>
        public Task<List<PaymentMethodResult>> GetListAsync(PaymentMethodQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            return Throws ? throw new InvalidOperationException(nameof(GetListAsync)) : Task.FromResult(new List<PaymentMethodResult> { new() { PaymentMethodId = 31, MethodType = PaymentLimits.MethodCard, Last4 = "1111", IsPrimary = true } });
        }

        /// <summary>Records the lookup and answers Method.</summary>
        /// <param name="query">The method and the organisation.</param>
        /// <returns>The method, or null.</returns>
        public Task<PaymentMethodChargeResult?> GetForChargeAsync(PaymentMethodLookupDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            Lookups.Add(query);
            return Throws ? throw new InvalidOperationException(nameof(GetForChargeAsync)) : Task.FromResult(Method);
        }

        /// <summary>Records the query and answers Primary.</summary>
        /// <param name="query">The donor and the organisation.</param>
        /// <returns>The method, or null.</returns>
        public Task<PaymentMethodChargeResult?> GetPrimaryAsync(PaymentMethodPrimaryQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            PrimaryQueries.Add(query);
            return Throws ? throw new InvalidOperationException(nameof(GetPrimaryAsync)) : Task.FromResult(Primary);
        }

        /// <summary>Gets or sets the answer of IsMemberAsync.</summary>
        public bool IsMember { get; set; } = true;

        /// <summary>Answers IsMember, or throws.</summary>
        /// <param name="query">The organisation.</param>
        /// <returns>The configured answer.</returns>
        public Task<bool> IsMemberAsync(PaymentMethodQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            return Throws ? throw new InvalidOperationException(nameof(IsMemberAsync)) : Task.FromResult(IsMember);
        }

        /// <summary>Records the method and answers Outcome with id 31, Primary.</summary>
        /// <param name="input">The method.</param>
        /// <returns>The outcome.</returns>
        public Task<PaymentMethodSavedResult> AddAsync(PaymentMethodSaveDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            Adds.Add(input);
            return Throws ? throw new InvalidOperationException(nameof(AddAsync)) : Task.FromResult(new PaymentMethodSavedResult { Outcome = Outcome, PaymentMethodId = Outcome == (int)GivingOutcome.Done ? 31 : 0, IsPrimary = true });
        }

        /// <summary>Answers Outcome.</summary>
        /// <param name="key">The method.</param>
        /// <returns>The outcome.</returns>
        public Task<PaymentMethodSavedResult> SetPrimaryAsync(PaymentMethodKeyDTO key)
        {
            ArgumentNullException.ThrowIfNull(key);
            return Throws ? throw new InvalidOperationException(nameof(SetPrimaryAsync)) : Task.FromResult(new PaymentMethodSavedResult { Outcome = Outcome, PaymentMethodId = key.PaymentMethodId, IsPrimary = true });
        }

        /// <summary>Answers Outcome.</summary>
        /// <param name="key">The method.</param>
        /// <returns>The outcome.</returns>
        public Task<PaymentMethodSavedResult> DeleteAsync(PaymentMethodKeyDTO key)
        {
            ArgumentNullException.ThrowIfNull(key);
            return Throws ? throw new InvalidOperationException(nameof(DeleteAsync)) : Task.FromResult(new PaymentMethodSavedResult { Outcome = Outcome, PaymentMethodId = key.PaymentMethodId });
        }
    }

    /// <summary>
    /// In-memory IPaymentMethodService for the giving tests: ResolveAsync answers the configured ResultArgs (Success with a method by default)
    /// and records the choices.
    /// </summary>
    public sealed class FakePaymentMethodService: IPaymentMethodService
    {
        /// <summary>Gets or sets the answer of ResolveAsync.</summary>
        public ResultArgs Resolution { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success, ResultData = new PaymentMethodChargeResult { PaymentMethodId = 31, OrganizationId = 1040, MethodType = PaymentLimits.MethodCard, Token = "TOKEN-1", Last4 = "1111", CardType = PaymentLimits.CardVisa } };

        /// <summary>Gets the choices resolved, in order.</summary>
        public List<PaymentChoiceDTO> Choices { get; } = [];

        /// <summary>Not used by these tests.</summary>
        /// <param name="query">Ignored.</param>
        /// <returns>Success.</returns>
        public Task<ResultArgs> GetListAsync(PaymentMethodQueryDTO query)
        {
            return Task.FromResult(new ResultArgs { StatusCode = ErrorCodes.Success });
        }

        /// <summary>Not used by these tests.</summary>
        /// <param name="input">Ignored.</param>
        /// <returns>Created.</returns>
        public Task<ResultArgs> AddAsync(PaymentMethodAddDTO input)
        {
            return Task.FromResult(new ResultArgs { StatusCode = ErrorCodes.Created });
        }

        /// <summary>Not used by these tests.</summary>
        /// <param name="key">Ignored.</param>
        /// <returns>Success.</returns>
        public Task<ResultArgs> SetPrimaryAsync(PaymentMethodKeyDTO key)
        {
            return Task.FromResult(new ResultArgs { StatusCode = ErrorCodes.Success });
        }

        /// <summary>Records the choice and answers Resolution.</summary>
        /// <param name="choice">The choice.</param>
        /// <param name="organizationId">Ignored.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ResolveAsync(PaymentChoiceDTO choice, int organizationId)
        {
            ArgumentNullException.ThrowIfNull(choice);
            Choices.Add(choice);
            return Task.FromResult(Resolution);
        }

        /// <summary>Not used by these tests.</summary>
        /// <param name="key">Ignored.</param>
        /// <returns>Success.</returns>
        public Task<ResultArgs> DeleteAsync(PaymentMethodKeyDTO key)
        {
            return Task.FromResult(new ResultArgs { StatusCode = ErrorCodes.Success });
        }
    }

    /// <summary>
    /// In-memory IPaymentGateway: answers the configured readiness, account, charge and reversal results, records the requests and can throw.
    /// </summary>
    public sealed class FakePaymentGateway: IPaymentGateway
    {
        /// <summary>Gets or sets the answer of CanPay.</summary>
        public bool Ready { get; set; } = true;

        /// <summary>Gets or sets the answer of a charge.</summary>
        public PaymentGatewayResult Answer { get; set; } = new() { PaymentStatusId = (int)PaymentStatus.Funded, ProviderReference = "STUB-1", ProviderFuzeId = 42 };

        /// <summary>Gets the answers of the next charges, in order; when empty a charge answers Answer.</summary>
        public Queue<PaymentGatewayResult> Answers { get; } = new();

        /// <summary>Gets the organisations CanPay answers false for, whatever Ready says.</summary>
        public List<int> UnreadyOrganizations { get; } = [];

        /// <summary>Gets every set-up given to CanPay, in order.</summary>
        public List<PaymentSetupResult> Setups { get; } = [];

        /// <summary>Gets the names of the gateway methods called, in order.</summary>
        public List<string> Methods { get; } = [];

        /// <summary>Gets or sets a value indicating whether a call to MattMoney throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the set-up last given to CanPay.</summary>
        public PaymentSetupResult? LastSetup { get; private set; }

        /// <summary>Gets the charges received.</summary>
        public List<PaymentChargeDTO> Charges { get; } = [];

        /// <summary>Gets the accounts sent to CreateAccountAsync.</summary>
        public List<PaymentAccountRequestDTO> Accounts { get; } = [];

        /// <summary>Gets or sets the answer of CreateAccountAsync.</summary>
        public PaymentAccountGatewayResult Account { get; set; } = new() { IsCreated = true, Token = "TOKEN-NEW" };

        /// <summary>Gets or sets the answer of CheckOrganizationKeyAsync.</summary>
        public bool KeyAccepted { get; set; } = true;

        /// <summary>Gets the reversals received.</summary>
        public List<PaymentReversalRequestDTO> Reversals { get; } = [];

        /// <summary>Gets or sets the answer of ReverseAsync.</summary>
        public PaymentReversalGatewayResult Reversal { get; set; } = new() { StatusCode = 0, StatusMessage = "Refund is done successfully.", ProviderReference = "313991068494888", ProviderFuzeId = 44 };

        /// <summary>Records the set-up and answers Ready, false for an organisation listed in UnreadyOrganizations.</summary>
        /// <param name="setup">The set-up.</param>
        /// <returns>Whether the organisation can take the payment.</returns>
        public bool CanPay(PaymentSetupResult setup)
        {
            ArgumentNullException.ThrowIfNull(setup);
            LastSetup = setup;
            Setups.Add(setup);
            return Ready && !UnreadyOrganizations.Contains(setup.OrganizationId);
        }

        /// <summary>Answers KeyAccepted.</summary>
        /// <param name="orgKey">Ignored.</param>
        /// <param name="cancellationToken">Ignored.</param>
        /// <returns>The configured answer.</returns>
        public Task<bool> CheckOrganizationKeyAsync(string orgKey, CancellationToken cancellationToken = default)
        {
            Methods.Add(nameof(CheckOrganizationKeyAsync));
            return Task.FromResult(KeyAccepted);
        }

        /// <summary>Records the account and answers Account, or throws.</summary>
        /// <param name="request">The account.</param>
        /// <param name="cancellationToken">Ignored.</param>
        /// <returns>The configured answer.</returns>
        public Task<PaymentAccountGatewayResult> CreateAccountAsync(PaymentAccountRequestDTO request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            Methods.Add(nameof(CreateAccountAsync));
            Accounts.Add(request);
            return Throws ? throw new HttpRequestException(nameof(CreateAccountAsync)) : Task.FromResult(Account);
        }

        /// <summary>Records the charge and answers the next queued result, else the configured one, or throws.</summary>
        /// <param name="request">The charge.</param>
        /// <param name="cancellationToken">Ignored.</param>
        /// <returns>The result.</returns>
        public Task<PaymentGatewayResult> ChargeAsync(PaymentChargeDTO request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            Methods.Add(nameof(ChargeAsync));
            Charges.Add(request);
            return Throws ? throw new HttpRequestException(nameof(ChargeAsync)) : Task.FromResult(Answers.Count > 0 ? Answers.Dequeue() : Answer);
        }

        /// <summary>Records the reversal and answers Reversal, or throws.</summary>
        /// <param name="request">The reversal.</param>
        /// <param name="cancellationToken">Ignored.</param>
        /// <returns>The configured answer.</returns>
        public Task<PaymentReversalGatewayResult> ReverseAsync(PaymentReversalRequestDTO request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            Methods.Add(nameof(ReverseAsync));
            Reversals.Add(request);
            return Throws ? throw new HttpRequestException(nameof(ReverseAsync)) : Task.FromResult(Reversal);
        }
    }
}
