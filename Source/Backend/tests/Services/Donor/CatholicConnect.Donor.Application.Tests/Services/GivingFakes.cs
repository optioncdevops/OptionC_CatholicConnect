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

        /// <summary>Gets the last callback input.</summary>
        public PaymentCallbackDTO? LastCallback { get; private set; }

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

        /// <summary>Records the callback and answers the configured outcome.</summary>
        /// <param name="input">The callback.</param>
        /// <returns>The outcome.</returns>
        public Task<PaymentApplyResult> RecordCallbackAsync(PaymentCallbackDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            LastCallback = input;
            if (Throws)
            {
                throw new InvalidOperationException(nameof(RecordCallbackAsync));
            }

            return Task.FromResult(new PaymentApplyResult { Outcome = Outcome, DonationId = 501, PaymentStatusId = input.PaymentStatusId, ProviderReference = input.ProviderReference });
        }

        /// <summary>Gets the inputs of every return, in order.</summary>
        public List<PaymentReturnApplyDTO> Returns { get; } = [];

        /// <summary>Gets or sets the status answered for a return.</summary>
        public int ReturnStatus { get; set; } = (int)PaymentStatus.Pending;

        /// <summary>Gets the batches the next claims answer, in order; when empty a claim answers no row.</summary>
        public Queue<List<DueInstalmentResult>> DueBatches { get; } = new();

        /// <summary>Gets the claim queries, in order.</summary>
        public List<RecurringChargeQueryDTO> Claims { get; } = [];

        /// <summary>Records the return and answers the configured outcome and status.</summary>
        /// <param name="input">The return.</param>
        /// <returns>The outcome.</returns>
        public Task<PaymentApplyResult> RecordReturnAsync(PaymentReturnApplyDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            Returns.Add(input);
            if (Throws)
            {
                throw new InvalidOperationException(nameof(RecordReturnAsync));
            }

            return Task.FromResult(new PaymentApplyResult { Outcome = Outcome, DonationId = input.DonationId, PaymentStatusId = ReturnStatus, ProviderReference = input.ProviderReference });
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
    }

    /// <summary>
    /// In-memory IPaymentProviderRepository: answers the configured key, lookup and outcomes, records the inputs and can throw.
    /// </summary>
    public sealed class FakePaymentProviderRepository: IPaymentProviderRepository
    {
        /// <summary>Gets or sets the key answered, or null.</summary>
        public PaymentOrganizationKeyResult? Key { get; set; } = new() { OrganizationId = 1040, ProviderOrganizationId = 900, OrgKey = "ORG-KEY", IsActive = true, IsCardEnabled = true };

        /// <summary>Gets or sets the registration lookup answered.</summary>
        public PaymentRegistrationLookupResult Lookup { get; set; } = new() { Found = 1, Organization = new PaymentRegistrationResult { OrganizationId = 1040, OrganizationName = "Org" } };

        /// <summary>Gets or sets the outcome of a save or a settings push.</summary>
        public int Outcome { get; set; } = (int)GivingOutcome.Done;

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the key queries, in order.</summary>
        public List<PaymentOrganizationKeyQueryDTO> KeyQueries { get; } = [];

        /// <summary>Gets the saved registrations, in order.</summary>
        public List<PaymentRegistrationSaveDTO> Saves { get; } = [];

        /// <summary>Gets the settings pushes, in order.</summary>
        public List<PaymentOrganizationSettingsDTO> Settings { get; } = [];

        /// <summary>Records the query and answers Key.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The key.</returns>
        public Task<PaymentOrganizationKeyResult?> GetOrganizationKeyAsync(PaymentOrganizationKeyQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            KeyQueries.Add(query);
            return Throws ? throw new InvalidOperationException(nameof(GetOrganizationKeyAsync)) : Task.FromResult(Key);
        }

        /// <summary>Answers Lookup.</summary>
        /// <param name="organizationId">The organisation.</param>
        /// <returns>The lookup.</returns>
        public Task<PaymentRegistrationLookupResult> GetRegistrationAsync(int organizationId)
        {
            return Throws ? throw new InvalidOperationException(nameof(GetRegistrationAsync)) : Task.FromResult(Lookup);
        }

        /// <summary>Records the save and answers Outcome.</summary>
        /// <param name="input">The registration.</param>
        /// <returns>The outcome.</returns>
        public Task<PaymentOrganizationSettingsResult> SaveRegistrationAsync(PaymentRegistrationSaveDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            Saves.Add(input);
            return Throws ? throw new InvalidOperationException(nameof(SaveRegistrationAsync)) : Task.FromResult(new PaymentOrganizationSettingsResult { Outcome = Outcome, OrganizationId = input.OrganizationId });
        }

        /// <summary>Records the push and answers Outcome with CanPay equal to IsActive.</summary>
        /// <param name="input">The settings.</param>
        /// <returns>The outcome.</returns>
        public Task<PaymentOrganizationSettingsResult> ApplyOrganizationSettingsAsync(PaymentOrganizationSettingsDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            Settings.Add(input);
            return Throws ? throw new InvalidOperationException(nameof(ApplyOrganizationSettingsAsync)) : Task.FromResult(new PaymentOrganizationSettingsResult { Outcome = Outcome, OrganizationId = input.PartnerOrganizationId, CanPay = input.IsActive });
        }
    }

    /// <summary>
    /// In-memory IPaymentGateway: answers the configured readiness and payment result, records the requests and can throw.
    /// </summary>
    public sealed class FakePaymentGateway: IPaymentGateway
    {
        /// <summary>Gets or sets the answer of CanPay.</summary>
        public bool Ready { get; set; } = true;

        /// <summary>Gets or sets the answer of a payment.</summary>
        public PaymentGatewayResult Answer { get; set; } = new() { PaymentStatusId = (int)PaymentStatus.Funded, ProviderReference = "STUB-1" };

        /// <summary>Gets the answers of the next payments, in order; when empty a payment answers Answer.</summary>
        public Queue<PaymentGatewayResult> Answers { get; } = new();

        /// <summary>Gets the organisations CanPay answers false for, whatever Ready says.</summary>
        public List<int> UnreadyOrganizations { get; } = [];

        /// <summary>Gets every set-up given to CanPay, in order.</summary>
        public List<PaymentSetupResult> Setups { get; } = [];

        /// <summary>Gets the names of the payment methods called, in order.</summary>
        public List<string> Methods { get; } = [];

        /// <summary>Gets or sets a value indicating whether a payment throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the set-up last given to CanPay.</summary>
        public PaymentSetupResult? LastSetup { get; private set; }

        /// <summary>Gets the payment requests received.</summary>
        public List<PaymentRequestDTO> Requests { get; } = [];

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

        /// <summary>Records the request and answers the next queued result, else the configured one.</summary>
        /// <param name="request">The request.</param>
        /// <param name="cancellationToken">Ignored.</param>
        /// <returns>The configured result.</returns>
        public Task<PaymentGatewayResult> StartPaymentAsync(PaymentRequestDTO request, CancellationToken cancellationToken = default)
        {
            return Pay(nameof(StartPaymentAsync), request);
        }

        /// <summary>Records the request and answers the next queued result, else the configured one.</summary>
        /// <param name="request">The request.</param>
        /// <param name="cancellationToken">Ignored.</param>
        /// <returns>The configured result.</returns>
        public Task<PaymentGatewayResult> ChargeStoredMethodAsync(PaymentRequestDTO request, CancellationToken cancellationToken = default)
        {
            return Pay(nameof(ChargeStoredMethodAsync), request);
        }

        /// <summary>Not used by these tests.</summary>
        /// <param name="signature">Ignored.</param>
        /// <param name="body">Ignored.</param>
        /// <returns>False.</returns>
        public bool VerifyCallback(string? signature, string body)
        {
            return false;
        }

        /// <summary>Gets or sets a value indicating whether the donor has a saved account (CanChargeStoredMethod also needs CanPay).</summary>
        public bool HasStoredMethod { get; set; } = true;

        /// <summary>Gets or sets the answer of StartAccountSetupAsync.</summary>
        public PaymentGatewayResult SetupAnswer { get; set; } = new() { PaymentStatusId = (int)PaymentStatus.Pending };

        /// <summary>Gets or sets the answer of VerifyReturn.</summary>
        public bool ReturnValid { get; set; } = true;

        /// <summary>Gets or sets the answer of RegisterOrganizationAsync.</summary>
        public PaymentRegistrationGatewayResult Registration { get; set; } = new() { IsRegistered = true, ProviderOrganizationId = 900, OrgKey = "ORG-KEY" };

        /// <summary>Gets the organisations sent to RegisterOrganizationAsync.</summary>
        public List<PaymentRegistrationResult> Registered { get; } = [];

        /// <summary>Answers CanPay and HasStoredMethod.</summary>
        /// <param name="setup">The set-up.</param>
        /// <returns>Whether the saved method can be charged.</returns>
        public bool CanChargeStoredMethod(PaymentSetupResult setup)
        {
            ArgumentNullException.ThrowIfNull(setup);
            return Ready && !UnreadyOrganizations.Contains(setup.OrganizationId) && HasStoredMethod;
        }

        /// <summary>Records the request and answers SetupAnswer, or throws.</summary>
        /// <param name="request">The request.</param>
        /// <param name="cancellationToken">Ignored.</param>
        /// <returns>The configured answer.</returns>
        public Task<PaymentGatewayResult> StartAccountSetupAsync(PaymentRequestDTO request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            Methods.Add(nameof(StartAccountSetupAsync));
            Requests.Add(request);
            return Throws ? throw new HttpRequestException(nameof(StartAccountSetupAsync)) : Task.FromResult(SetupAnswer);
        }

        /// <summary>Answers ReturnValid.</summary>
        /// <param name="input">The return.</param>
        /// <returns>The configured answer.</returns>
        public bool VerifyReturn(PaymentReturnDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            return ReturnValid;
        }

        /// <summary>Records the organisation and answers Registration, or throws.</summary>
        /// <param name="organization">The organisation.</param>
        /// <param name="cancellationToken">Ignored.</param>
        /// <returns>The configured answer.</returns>
        public Task<PaymentRegistrationGatewayResult> RegisterOrganizationAsync(PaymentRegistrationResult organization, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(organization);
            Registered.Add(organization);
            return Throws ? throw new HttpRequestException(nameof(RegisterOrganizationAsync)) : Task.FromResult(Registration);
        }

        /// <summary>Records a payment call and its request, then throws or answers the next queued result, else the configured one.</summary>
        /// <param name="method">The gateway method called.</param>
        /// <param name="request">The request.</param>
        /// <returns>The result.</returns>
        private Task<PaymentGatewayResult> Pay(string method, PaymentRequestDTO request)
        {
            ArgumentNullException.ThrowIfNull(request);
            Methods.Add(method);
            Requests.Add(request);
            return Throws ? throw new HttpRequestException(method) : Task.FromResult(Answers.Count > 0 ? Answers.Dequeue() : Answer);
        }
    }
}
