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
        /// <summary>Records CheckSignature.</summary>
        /// <param name="signature">The argument.</param>
        /// <param name="body">The argument.</param>
        /// <returns>The configured answer.</returns>
        public ResultArgs CheckSignature(string? signature, string body)
        {
            Calls.Add(nameof(CheckSignature));
            return Answer;
        }

        /// <summary>Records RecordCallbackAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> RecordCallbackAsync(PaymentCallbackDTO input)
        {
            return Record(nameof(RecordCallbackAsync), input);
        }

        /// <summary>Records ApplyOrganizationSettingsAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ApplyOrganizationSettingsAsync(PaymentOrganizationSettingsDTO input)
        {
            return Record(nameof(ApplyOrganizationSettingsAsync), input);
        }
    }

    /// <summary>
    /// Records the calls of PaymentAccountController and answers the configured ResultArgs.
    /// </summary>
    public sealed class FakePaymentAccountService: RecordingFake, IPaymentAccountService
    {
        /// <summary>Records StartSetupAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> StartSetupAsync(PaymentAccountSetupDTO input)
        {
            return Record(nameof(StartSetupAsync), input);
        }

        /// <summary>Records ReturnAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ReturnAsync(PaymentReturnDTO input)
        {
            return Record(nameof(ReturnAsync), input);
        }

        /// <summary>Records RegisterOrganizationAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> RegisterOrganizationAsync(PaymentOrganizationRegisterDTO input)
        {
            return Record(nameof(RegisterOrganizationAsync), input);
        }
    }
}
