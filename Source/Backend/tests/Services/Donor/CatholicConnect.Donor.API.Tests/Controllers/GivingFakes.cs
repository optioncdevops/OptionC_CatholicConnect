namespace CatholicConnect.Donor.API.Tests.Controllers
{
    /// <summary>
    /// Records the calls of GivingController and answers the configured ResultArgs.
    /// </summary>
    public sealed class FakeGivingService: RecordingFake, IGivingService
    {
        /// <summary>Records GetDonationFormAsync.</summary>
        /// <param name="target">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetDonationFormAsync(DonationTargetDTO target)
        {
            return Record(nameof(GetDonationFormAsync), target);
        }

        /// <summary>Records SaveDonationAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveDonationAsync(DonationSaveDTO input)
        {
            return Record(nameof(SaveDonationAsync), input);
        }

        /// <summary>Records GetScheduleAsync.</summary>
        /// <param name="key">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetScheduleAsync(ScheduleKeyDTO key)
        {
            return Record(nameof(GetScheduleAsync), key);
        }

        /// <summary>Records GetSingleGivingAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetSingleGivingAsync(SingleGivingQueryDTO query)
        {
            return Record(nameof(GetSingleGivingAsync), query);
        }

        /// <summary>Records GetRecurringGivingAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetRecurringGivingAsync(RecurringGivingQueryDTO query)
        {
            return Record(nameof(GetRecurringGivingAsync), query);
        }

        /// <summary>Records GetFailedDonationsAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetFailedDonationsAsync(FailedDonationQueryDTO query)
        {
            return Record(nameof(GetFailedDonationsAsync), query);
        }

        /// <summary>Records StopScheduleAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> StopScheduleAsync(ScheduleStopDTO input)
        {
            return Record(nameof(StopScheduleAsync), input);
        }

        /// <summary>Records UpdateScheduleAsync.</summary>
        /// <param name="key">The first argument.</param>
        /// <param name="input">The second argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateScheduleAsync(ScheduleKeyDTO key, DonationValuesDTO input)
        {
            return Record(nameof(UpdateScheduleAsync), key, input);
        }
    }

    /// <summary>
    /// Records the calls of PaymentController and answers the configured ResultArgs.
    /// </summary>
    public sealed class FakePaymentService: RecordingFake, IPaymentService
    {
        /// <summary>Records GetReversalAsync.</summary>
        /// <param name="key">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetReversalAsync(PaymentReversalKeyDTO key)
        {
            return Record(nameof(GetReversalAsync), key);
        }

        /// <summary>Records ReverseAsync.</summary>
        /// <param name="key">The first argument.</param>
        /// <param name="kind">The second argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ReverseAsync(PaymentReversalKeyDTO key, int kind)
        {
            return Record(nameof(ReverseAsync), key, kind);
        }

        /// <summary>Records ApplyWebhookAsync.</summary>
        /// <param name="pathKey">The first argument.</param>
        /// <param name="body">The second argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ApplyWebhookAsync(string? pathKey, JsonElement body)
        {
            return Record(nameof(ApplyWebhookAsync), pathKey, body);
        }
    }

    /// <summary>
    /// Records the calls of PaymentSettingsController and answers the configured ResultArgs.
    /// </summary>
    public sealed class FakePaymentSettingsService: RecordingFake, IPaymentSettingsService
    {
        /// <summary>Records GetSettingsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetSettingsAsync()
        {
            return Record(nameof(GetSettingsAsync));
        }

        /// <summary>Records SaveSettingsAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveSettingsAsync(PaymentSettingsDTO input)
        {
            return Record(nameof(SaveSettingsAsync), input);
        }
    }

    /// <summary>
    /// Records the calls of PaymentMethodController and answers the configured ResultArgs.
    /// </summary>
    public sealed class FakePaymentMethodService: RecordingFake, IPaymentMethodService
    {
        /// <summary>Records GetListAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetListAsync(PaymentMethodQueryDTO query)
        {
            return Record(nameof(GetListAsync), query);
        }

        /// <summary>Records AddAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddAsync(PaymentMethodAddDTO input)
        {
            return Record(nameof(AddAsync), input);
        }

        /// <summary>Records SetPrimaryAsync.</summary>
        /// <param name="key">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SetPrimaryAsync(PaymentMethodKeyDTO key)
        {
            return Record(nameof(SetPrimaryAsync), key);
        }

        /// <summary>Records ResolveAsync.</summary>
        /// <param name="choice">The first argument.</param>
        /// <param name="organizationId">The second argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ResolveAsync(PaymentChoiceDTO choice, int organizationId)
        {
            return Record(nameof(ResolveAsync), choice, organizationId);
        }

        /// <summary>Records DeleteAsync.</summary>
        /// <param name="key">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteAsync(PaymentMethodKeyDTO key)
        {
            return Record(nameof(DeleteAsync), key);
        }
    }
}
