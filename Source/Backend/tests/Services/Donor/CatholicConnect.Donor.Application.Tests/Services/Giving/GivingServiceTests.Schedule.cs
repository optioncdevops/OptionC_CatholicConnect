namespace CatholicConnect.Donor.Application.Tests.Services.Giving
{
    /// <summary>
    /// Tests of GivingService, slice B (phase 3): the schedule for edit (404, CanPay, 500), the update (404, not editable, payment not
    /// available, every outcome of the procedure, a schedule updated without a charge, a money pledge paid now: Funded, Rejected, Processing, a
    /// refused apply, a failing gateway), Stop Recurring (every outcome, the corrected toast) and the three lists.
    /// </summary>
    public partial class GivingServiceTests
    {
        /// <summary>A money pledge changed to One Time (Immediate) of 40.00.</summary>
        /// <returns>The values.</returns>
        private static DonationValuesDTO PayNow()
        {
            return new DonationValuesDTO { Amount = 40m, DonationFrequency = GivingLimits.FrequencyOneTime };
        }

        /// <summary>A weekly schedule.</summary>
        /// <returns>The values.</returns>
        private static DonationValuesDTO Weekly()
        {
            return new DonationValuesDTO { Amount = 10m, DonationFrequency = GivingLimits.FrequencyWeekly, EffectiveFrom = DateTime.Today, AuthorizedUntil = DateTime.Today.AddDays(13), RecurringDays = "1000001" };
        }

        /// <summary>The caller's record answers 200 with CanPay from the gateway.</summary>
        [Fact]
        public async Task GetScheduleAsync_Known_ReturnsTheFormWithCanPay()
        {
            _gateway.Ready = false;

            var result = await Service().GetScheduleAsync(new ScheduleKeyDTO { ScheduleId = 77 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            var form = Assert.IsType<ScheduleFormResult>(result.ResultData);
            Assert.False(form.CanPay);
            Assert.Equal(77, form.Schedule.ScheduleId);
        }

        /// <summary>A record that is not the caller's answers 404; a failed read 500.</summary>
        [Fact]
        public async Task GetScheduleAsync_UnknownOrThrows_ReturnsNotFoundOrError()
        {
            _repository.Schedule = null;
            var missing = await Service().GetScheduleAsync(new ScheduleKeyDTO { DonationId = 9 });
            _repository.Throws = true;
            var failed = await Service().GetScheduleAsync(new ScheduleKeyDTO { DonationId = 9 });

            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, missing.StatusMessage);
            Assert.Equal(ErrorCodes.InternalServerError, failed.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, failed.StatusMessage);
        }

        /// <summary>An update of a record that is not the caller's answers 404 and changes nothing.</summary>
        [Fact]
        public async Task UpdateScheduleAsync_NotTheCallers_ReturnsNotFound()
        {
            _repository.Schedule = null;

            var result = await Service().UpdateScheduleAsync(new ScheduleKeyDTO { ScheduleId = 77 }, Weekly());

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.DoesNotContain(nameof(IGivingRepository.UpdateAsync), _repository.Calls);
        }

        /// <summary>A stopped schedule or a pledge no longer open answers 422 and changes nothing.</summary>
        [Fact]
        public async Task UpdateScheduleAsync_NotEditable_ReturnsUnprocessable()
        {
            _repository.Schedule!.IsEditable = false;

            var result = await Service().UpdateScheduleAsync(new ScheduleKeyDTO { ScheduleId = 77 }, Weekly());

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(DonorMessages.ScheduleNotEditable, result.StatusMessage);
            Assert.DoesNotContain(nameof(IGivingRepository.UpdateAsync), _repository.Calls);
        }

        /// <summary>An organisation that cannot take the payment answers 422 and changes nothing.</summary>
        [Fact]
        public async Task UpdateScheduleAsync_PaymentNotAvailable_ReturnsUnprocessable()
        {
            _gateway.Ready = false;

            var result = await Service().UpdateScheduleAsync(new ScheduleKeyDTO { DonationId = 501 }, PayNow());

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(DonorMessages.PaymentNotAvailable, result.StatusMessage);
            Assert.DoesNotContain(nameof(IGivingRepository.UpdateAsync), _repository.Calls);
        }

        /// <summary>Each refused outcome of the procedure has its status and message, and nothing is charged.</summary>
        /// <param name="outcome">The outcome code.</param>
        /// <param name="status">The expected status.</param>
        /// <param name="message">The expected message.</param>
        [Theory]
        [InlineData(GivingOutcome.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(GivingOutcome.InvalidState, ErrorCodes.UnprocessableEntity, DonorMessages.ScheduleNotEditable)]
        [InlineData(GivingOutcome.InvalidReference, ErrorCodes.UnprocessableEntity, DonorMessages.DonationDetailsInvalid)]
        [InlineData(GivingOutcome.Duplicate, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task UpdateScheduleAsync_Refused_MapsTheOutcome(GivingOutcome outcome, int status, string message)
        {
            _repository.Outcome = (int)outcome;

            var result = await Service().UpdateScheduleAsync(new ScheduleKeyDTO { DonationId = 501 }, PayNow());

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Empty(_gateway.Charges);
        }

        /// <summary>A schedule update answers 200 "Updated Successfully." and charges nothing.</summary>
        [Fact]
        public async Task UpdateScheduleAsync_Schedule_ReturnsUpdatedWithoutACharge()
        {
            var result = await Service().UpdateScheduleAsync(new ScheduleKeyDTO { ScheduleId = 77 }, Weekly());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Equal(77, Assert.IsType<GivingSaveResult>(result.ResultData).ScheduleId);
            Assert.Empty(_gateway.Charges);
            Assert.Null(_payments.LastApply);
        }

        /// <summary>A money pledge paid now is charged with the set-up of its organisation and the answer applied.</summary>
        /// <param name="paymentStatus">The gateway's status.</param>
        /// <param name="status">The expected status.</param>
        /// <param name="message">The expected message.</param>
        [Theory]
        [InlineData(PaymentStatus.Funded, ErrorCodes.Success, DonorMessages.PaymentSucceeded)]
        [InlineData(PaymentStatus.Rejected, ErrorCodes.UnprocessableEntity, DonorMessages.PaymentRejected)]
        [InlineData(PaymentStatus.Processing, ErrorCodes.Success, DonorMessages.PaymentProcessing)]
        public async Task UpdateScheduleAsync_PledgePaidNow_ChargesAndApplies(PaymentStatus paymentStatus, int status, string message)
        {
            _gateway.Answer = new PaymentGatewayResult { PaymentStatusId = (int)paymentStatus, ProviderReference = "STUB-9", FailedReason = paymentStatus == PaymentStatus.Rejected ? "Declined" : null };

            var result = await Service().UpdateScheduleAsync(new ScheduleKeyDTO { DonationId = 501 }, PayNow());

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            var request = Assert.Single(_gateway.Charges);
            Assert.Equal(501, request.DonationId);
            Assert.Equal(40m, request.Amount);
            Assert.Equal(31, request.Method.PaymentMethodId);
            Assert.Equal(501, _payments.LastApply!.DonationId);
            Assert.Equal((int)paymentStatus, Assert.IsType<GivingSaveResult>(result.ResultData).PaymentStatusId);
        }

        /// <summary>A result the payment procedure refuses, or a failing gateway, is a 500 and never shown as paid.</summary>
        [Fact]
        public async Task UpdateScheduleAsync_ApplyRefusedOrGatewayFails_ReturnsError()
        {
            _payments.Outcome = (int)GivingOutcome.InvalidState;
            var refused = await Service().UpdateScheduleAsync(new ScheduleKeyDTO { DonationId = 501 }, PayNow());
            _gateway.Throws = true;
            var failed = await Service().UpdateScheduleAsync(new ScheduleKeyDTO { DonationId = 501 }, PayNow());

            Assert.Equal(ErrorCodes.InternalServerError, refused.StatusCode);
            Assert.Equal(ErrorMessages.SaveFailed, refused.StatusMessage);
            Assert.Equal(DonorErrorCodes.ServiceUnavailable, failed.StatusCode);
            Assert.Equal(DonorMessages.PaymentProviderUnavailable, failed.StatusMessage);
        }

        /// <summary>Stop Recurring maps every outcome; the toast is "Recurring Stopped Successfully." (legacy typo fixed).</summary>
        /// <param name="outcome">The outcome code.</param>
        /// <param name="status">The expected status.</param>
        /// <param name="message">The expected message.</param>
        [Theory]
        [InlineData(GivingOutcome.Done, ErrorCodes.Success, DonorMessages.RecurringStopped)]
        [InlineData(GivingOutcome.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(GivingOutcome.InvalidState, ErrorCodes.UnprocessableEntity, DonorMessages.RecurringAlreadyStopped)]
        [InlineData(GivingOutcome.InvalidReference, ErrorCodes.UnprocessableEntity, DonorMessages.DonationDetailsInvalid)]
        [InlineData(GivingOutcome.Duplicate, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task StopScheduleAsync_Outcome_IsMapped(GivingOutcome outcome, int status, string message)
        {
            _repository.Outcome = (int)outcome;

            var result = await Service().StopScheduleAsync(new ScheduleStopDTO { ScheduleId = 77, StopOn = DateTime.Today });

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal(outcome == GivingOutcome.Done, result.ResultData is GivingSaveResult);
        }

        /// <summary>A failing stop is a 500.</summary>
        [Fact]
        public async Task StopScheduleAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().StopScheduleAsync(new ScheduleStopDTO { ScheduleId = 77, StopOn = DateTime.Today });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        /// <summary>The three lists answer 200 with their page.</summary>
        [Fact]
        public async Task Lists_ReturnTheirPage()
        {
            var single = await Service().GetSingleGivingAsync(new SingleGivingQueryDTO());
            var recurring = await Service().GetRecurringGivingAsync(new RecurringGivingQueryDTO());
            var failed = await Service().GetFailedDonationsAsync(new FailedDonationQueryDTO());

            Assert.Equal(100m, Assert.IsType<DonationPagedResult<SingleGivingResult>>(single.ResultData).TotalAmount);
            Assert.Equal(77, Assert.Single(Assert.IsType<PagedResult<RecurringGivingResult>>(recurring.ResultData).Items).ScheduleId);
            Assert.Equal(15m, Assert.IsType<DonationPagedResult<FailedDonationResult>>(failed.ResultData).TotalAmount);
            Assert.All([single, recurring, failed], result => Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage));
        }

        /// <summary>A failing list is a 500.</summary>
        [Fact]
        public async Task Lists_RepositoryThrows_ReturnInternalServerError()
        {
            _repository.Throws = true;

            var single = await Service().GetSingleGivingAsync(new SingleGivingQueryDTO());
            var recurring = await Service().GetRecurringGivingAsync(new RecurringGivingQueryDTO());
            var failed = await Service().GetFailedDonationsAsync(new FailedDonationQueryDTO());

            Assert.All([single, recurring, failed], result => Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode));
        }
    }
}
