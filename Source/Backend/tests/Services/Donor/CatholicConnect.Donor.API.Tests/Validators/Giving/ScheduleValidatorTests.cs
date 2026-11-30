namespace CatholicConnect.Donor.API.Tests.Validators.Giving
{
    /// <summary>
    /// Tests of the slice B validators of GivingController: the values of a schedule edit (the rules shared with a new donation), the schedule
    /// key (exactly one of a schedule and a money pledge, legacy defect 11), Stop Recurring (schedule, Stop On not before today, comment at most
    /// 200, defect 12) and the My Giving and Failed Donations queries.
    /// </summary>
    public class ScheduleValidatorTests
    {
        /// <summary>The values of a schedule edit are valid for a pledge paid now, a new date and a weekly range, and refused like a new donation.</summary>
        [Fact]
        public void Values_SharedRules_ApplyToAnEdit()
        {
            var validator = new DonationValuesDTOValidator();

            Assert.True(validator.Validate(new DonationValuesDTO { Payment = new PaymentChoiceDTO { PaymentMethodId = 31 }, Amount = 40m, DonationFrequency = GivingLimits.FrequencyOneTime }).IsValid);
            Assert.True(validator.Validate(new DonationValuesDTO { Payment = new PaymentChoiceDTO { PaymentMethodId = 31 }, Amount = 40m, DonationFrequency = GivingLimits.FrequencyScheduled, TransactionOn = DateTime.Today.AddDays(3) }).IsValid);
            Assert.True(validator.Validate(new DonationValuesDTO { Payment = new PaymentChoiceDTO { PaymentMethodId = 31 }, Amount = 10m, DonationFrequency = GivingLimits.FrequencyWeekly, EffectiveFrom = DateTime.Today, AuthorizedUntil = DateTime.Today.AddDays(13), RecurringDays = "1000001" }).IsValid);
            Assert.Equal(DonorMessages.GivingAmountRange, Assert.Single(validator.Validate(new DonationValuesDTO { Payment = new PaymentChoiceDTO { PaymentMethodId = 31 }, Amount = 0.5m }).Errors).ErrorMessage);
            Assert.Equal(DonorMessages.ScheduledDateInPast, Assert.Single(validator.Validate(new DonationValuesDTO { Payment = new PaymentChoiceDTO { PaymentMethodId = 31 }, Amount = 5m, DonationFrequency = GivingLimits.FrequencyScheduled, TransactionOn = DateTime.Today.AddDays(-1) }).Errors).ErrorMessage);
            Assert.Equal(DonorMessages.GroupRequired, Assert.Single(validator.Validate(new DonationValuesDTO { Payment = new PaymentChoiceDTO { PaymentMethodId = 31 }, Amount = 5m, DonorTypeId = DonationLimits.DonorTypeGroup }).Errors).ErrorMessage);
        }

        /// <summary>A new donation still needs exactly one target.</summary>
        [Fact]
        public void Save_BothTargets_FailsWithDonationTargetRequired()
        {
            var errors = new DonationSaveDTOValidator().Validate(new DonationSaveDTO { Payment = new PaymentChoiceDTO { PaymentMethodId = 31 }, EventId = 27, OrganizationId = 1040, Amount = 5m }).Errors;

            Assert.Equal(DonorMessages.DonationTargetRequired, Assert.Single(errors).ErrorMessage);
        }

        /// <summary>The key is exactly one positive id of a schedule or a money pledge.</summary>
        /// <param name="scheduleId">The schedule.</param>
        /// <param name="donationId">The money pledge.</param>
        /// <param name="valid">Whether it is valid.</param>
        [Theory]
        [InlineData(77, null, true)]
        [InlineData(null, 501, true)]
        [InlineData(null, null, false)]
        [InlineData(77, 501, false)]
        [InlineData(0, null, false)]
        [InlineData(null, -1, false)]
        public void Key_ExactlyOne_IsRequired(int? scheduleId, int? donationId, bool valid)
        {
            var result = new ScheduleKeyDTOValidator().Validate(new ScheduleKeyDTO { ScheduleId = scheduleId, DonationId = donationId });

            Assert.Equal(valid, result.IsValid);
            if (!valid)
            {
                Assert.Equal(DonorMessages.ScheduleKeyRequired, Assert.Single(result.Errors).ErrorMessage);
            }
        }

        /// <summary>Stop Recurring: a valid stop today; no schedule; no Stop On; Stop On in the past; a comment above 200.</summary>
        [Fact]
        public void Stop_Rules_AreChecked()
        {
            var validator = new ScheduleStopDTOValidator();

            Assert.True(validator.Validate(new ScheduleStopDTO { ScheduleId = 77, StopOn = DateTime.Today, Comments = new string('c', 200) }).IsValid);
            Assert.Equal(DonorMessages.ScheduleRequired, Assert.Single(validator.Validate(new ScheduleStopDTO { StopOn = DateTime.Today }).Errors).ErrorMessage);
            Assert.Equal(DonorMessages.StopOnRequired, Assert.Single(validator.Validate(new ScheduleStopDTO { ScheduleId = 77 }).Errors).ErrorMessage);
            Assert.Equal(DonorMessages.StopOnInPast, Assert.Single(validator.Validate(new ScheduleStopDTO { ScheduleId = 77, StopOn = DateTime.Today.AddDays(-1) }).Errors).ErrorMessage);
            Assert.Equal(DonorMessages.StopCommentsTooLong, Assert.Single(validator.Validate(new ScheduleStopDTO { ScheduleId = 77, StopOn = DateTime.Today, Comments = new string('c', 201) }).Errors).ErrorMessage);
        }

        /// <summary>The single list query: donor type, donation type 1 to 5 and status 1 to 3.</summary>
        [Fact]
        public void SingleQuery_Filters_AreChecked()
        {
            var validator = new SingleGivingQueryDTOValidator();

            Assert.True(validator.Validate(new SingleGivingQueryDTO { DonorTypeId = 2, IsOnline = true, DonationTypeId = 5, StatusGroupId = 3 }).IsValid);
            Assert.Equal(DonorMessages.DonorTypeInvalid, Assert.Single(validator.Validate(new SingleGivingQueryDTO { DonorTypeId = 3 }).Errors).ErrorMessage);
            Assert.Equal(DonorMessages.DonationTypeInvalid, Assert.Single(validator.Validate(new SingleGivingQueryDTO { DonationTypeId = 6 }).Errors).ErrorMessage);
            Assert.Equal(DonorMessages.StatusGroupInvalid, Assert.Single(validator.Validate(new SingleGivingQueryDTO { StatusGroupId = 0 }).Errors).ErrorMessage);
            Assert.False(validator.Validate(new SingleGivingQueryDTO { PageSize = 0 }).IsValid);
        }

        /// <summary>The recurring list query: donor type and paging.</summary>
        [Fact]
        public void RecurringQuery_DonorType_IsChecked()
        {
            var validator = new RecurringGivingQueryDTOValidator();

            Assert.True(validator.Validate(new RecurringGivingQueryDTO { IsActive = false }).IsValid);
            Assert.Equal(DonorMessages.DonorTypeInvalid, Assert.Single(validator.Validate(new RecurringGivingQueryDTO { DonorTypeId = 0 }).Errors).ErrorMessage);
            Assert.False(validator.Validate(new RecurringGivingQueryDTO { PageNumber = 0 }).IsValid);
        }

        /// <summary>The failed list query: the tab 1 or 2.</summary>
        /// <param name="kind">The tab.</param>
        /// <param name="valid">Whether it is valid.</param>
        [Theory]
        [InlineData(1, true)]
        [InlineData(2, true)]
        [InlineData(0, false)]
        [InlineData(3, false)]
        public void FailedQuery_ListKind_IsChecked(int kind, bool valid)
        {
            var result = new FailedDonationQueryDTOValidator().Validate(new FailedDonationQueryDTO { ListKind = kind });

            Assert.Equal(valid, result.IsValid);
            if (!valid)
            {
                Assert.Equal(DonorMessages.FailedListInvalid, Assert.Single(result.Errors).ErrorMessage);
            }
        }

        /// <summary>The payment method (contract v3): required by every Make Donation save and by a pay-now edit, not by a schedule edit.</summary>
        [Fact]
        public void Payment_IsRequiredForASaveAndAPayNowEdit()
        {
            Assert.Equal(DonorMessages.PaymentMethodChoiceRequired, Assert.Single(new DonationSaveDTOValidator().Validate(new DonationSaveDTO { EventId = 27, Amount = 5m }).Errors).ErrorMessage);
            Assert.Equal(DonorMessages.PaymentMethodChoiceRequired, Assert.Single(new DonationSaveDTOValidator().Validate(new DonationSaveDTO { EventId = 27, Amount = 5m, DonationFrequency = GivingLimits.FrequencyScheduled, TransactionOn = DateTime.Today }).Errors).ErrorMessage);
            Assert.Equal(DonorMessages.PaymentMethodChoiceRequired, Assert.Single(new DonationValuesDTOValidator().Validate(new DonationValuesDTO { Amount = 5m }).Errors).ErrorMessage);
            Assert.True(new DonationValuesDTOValidator().Validate(new DonationValuesDTO { Amount = 5m, DonationFrequency = GivingLimits.FrequencyScheduled, TransactionOn = DateTime.Today }).IsValid);
        }
    }
}
