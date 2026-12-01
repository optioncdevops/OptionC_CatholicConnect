namespace CatholicConnect.Donor.Application.Tests.Services.Payment
{
    /// <summary>
    /// Tests of RecurringChargeService (the daily job, contract v3 section 2): the claim window (today back to MaxDaysOverdue, BatchSize), one
    /// charge per claimed instalment to the donor's Primary method, the answers applied, a donor without a Primary method rejected, a failing
    /// charge moved to New (never charged twice), the batch bound, and a failing claim.
    /// </summary>
    public class RecurringChargeServiceTests
    {
        private readonly FakePaymentRepository _payments = new();

        private readonly FakePaymentMethodRepository _methods = new();

        private readonly FakePaymentGateway _gateway = new();

        private readonly RecurringChargeSetting _setting = new() { Enabled = true, BatchSize = 2, MaxBatchesPerRun = 3, PauseMilliseconds = 0, MaxDaysOverdue = 3 };

        /// <summary>Builds the service with a clock at 2026-11-20 02:00 UTC.</summary>
        /// <returns>The service.</returns>
        private RecurringChargeService Service()
        {
            return new RecurringChargeService(_payments, _methods, _gateway, Options.Create(_setting), new FixedClock(new DateTimeOffset(2026, 11, 20, 2, 0, 0, TimeSpan.Zero)), NullLogger<RecurringChargeService>.Instance);
        }

        /// <summary>An instalment of the claim.</summary>
        /// <param name="donationId">The donation.</param>
        /// <returns>The instalment.</returns>
        private static DueInstalmentResult Due(int donationId)
        {
            return new DueInstalmentResult { DonationId = donationId, Amount = 25m, OrganizationId = 1040, DonorId = 9 };
        }

        /// <summary>Every claimed instalment is charged once to the donor's Primary method and its answer applied; claims stop when none is due.</summary>
        [Fact]
        public async Task ChargeDueInstalmentsAsync_ChargesEachClaimedInstalmentOnce()
        {
            _payments.DueBatches.Enqueue([Due(601), Due(602)]);
            _payments.DueBatches.Enqueue([Due(603)]);

            var result = await Service().ChargeDueInstalmentsAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var summary = Assert.IsType<RecurringChargeResult>(result.ResultData);
            Assert.Equal((3, 3, 0), (summary.Claimed, summary.Charged, summary.Failed));
            Assert.Equal(3, _payments.Claims.Count);
            var claim = _payments.Claims[0];
            Assert.Equal((claim.Today.Date, claim.EarliestDate, 2), (claim.Today.Date, claim.Today.Date.AddDays(-3), claim.BatchSize));
            Assert.All(_methods.PrimaryQueries, query => Assert.Equal((9, 1040), (query.DonorId, query.OrganizationId)));
            Assert.Equal([601, 602, 603], _gateway.Charges.Select(charge => charge.DonationId));
            Assert.All(_gateway.Charges, charge => Assert.Equal((25m, 1040, "TOKEN-P"), (charge.Amount, charge.OrganizationId, charge.Method.Token)));
            Assert.Equal([601, 602, 603], _payments.Applies.Select(apply => apply.DonationId));
            Assert.All(_payments.Applies, apply => Assert.Equal((32, 42L), (apply.PaymentMethodId!.Value, apply.ProviderFuzeId!.Value)));
        }

        /// <summary>A donor without a Primary method is Rejected with "Add A Payment Method Before Paying." and nothing is charged.</summary>
        [Fact]
        public async Task ChargeDueInstalmentsAsync_NoPrimaryMethod_RejectsWithoutCharging()
        {
            _payments.DueBatches.Enqueue([Due(601)]);
            _methods.Primary = null;

            var result = await Service().ChargeDueInstalmentsAsync();

            Assert.Empty(_gateway.Charges);
            var apply = Assert.Single(_payments.Applies);
            Assert.Equal(((int)PaymentStatus.Rejected, DonorMessages.PaymentMethodRequired), (apply.PaymentStatusId, apply.FailedReason));
            Assert.Equal(1, Assert.IsType<RecurringChargeResult>(result.ResultData).Charged);
        }

        /// <summary>A refused apply counts as failed and the run goes on.</summary>
        [Fact]
        public async Task ChargeDueInstalmentsAsync_FailuresAreCountedAndTheRunGoesOn()
        {
            _payments.DueBatches.Enqueue([Due(601), Due(602)]);
            _payments.Outcomes.Enqueue((int)GivingOutcome.InvalidState);
            _payments.Outcomes.Enqueue((int)GivingOutcome.Done);

            var result = await Service().ChargeDueInstalmentsAsync();
            var summary = Assert.IsType<RecurringChargeResult>(result.ResultData);

            Assert.Equal((2, 1, 1), (summary.Claimed, summary.Charged, summary.Failed));
        }

        /// <summary>A charge that throws (it may have been charged) moves the instalment to New, counted as failed: the job never charges it again.</summary>
        [Fact]
        public async Task ChargeDueInstalmentsAsync_GatewayThrows_MovesToNew()
        {
            _payments.DueBatches.Enqueue([Due(601), Due(602)]);
            _gateway.Throws = true;

            var result = await Service().ChargeDueInstalmentsAsync();
            var summary = Assert.IsType<RecurringChargeResult>(result.ResultData);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal((2, 0, 2), (summary.Claimed, summary.Charged, summary.Failed));
            Assert.All(_payments.Applies, apply => Assert.Equal((int)PaymentStatus.New, apply.PaymentStatusId));
            Assert.Equal(2, _payments.Applies.Count);
        }

        /// <summary>At most MaxBatchesPerRun claims are made in one run.</summary>
        [Fact]
        public async Task ChargeDueInstalmentsAsync_StopsAtTheBatchBound()
        {
            for (int index = 0; index < 5; index++)
            {
                _payments.DueBatches.Enqueue([Due(700 + index)]);
            }

            var result = await Service().ChargeDueInstalmentsAsync();

            Assert.Equal(3, _payments.Claims.Count);
            Assert.Equal(3, Assert.IsType<RecurringChargeResult>(result.ResultData).Charged);
        }

        /// <summary>A failing claim ends the run with 500.</summary>
        [Fact]
        public async Task ChargeDueInstalmentsAsync_ClaimThrows_ReturnsInternalServerError()
        {
            _payments.Throws = true;

            var result = await Service().ChargeDueInstalmentsAsync();

            Assert.Equal((ErrorCodes.InternalServerError, ErrorMessages.InternalServerError), (result.StatusCode, result.StatusMessage));
        }

        /// <summary>The settings default to off, 02:00, and a three-day window.</summary>
        [Fact]
        public void Settings_Defaults()
        {
            var setting = new RecurringChargeSetting();

            Assert.False(setting.Enabled);
            Assert.False(setting.RunOnStart);
            Assert.Equal(new TimeSpan(2, 0, 0), setting.RunAt);
            Assert.Equal(3, setting.MaxDaysOverdue);
        }
    }

    /// <summary>
    /// A clock fixed at a given instant (the day of the daily job).
    /// </summary>
    /// <param name="now">The instant.</param>
    public sealed class FixedClock(DateTimeOffset now): TimeProvider
    {
        /// <summary>Answers the fixed instant.</summary>
        /// <returns>The instant.</returns>
        public override DateTimeOffset GetUtcNow()
        {
            return now;
        }
    }
}
