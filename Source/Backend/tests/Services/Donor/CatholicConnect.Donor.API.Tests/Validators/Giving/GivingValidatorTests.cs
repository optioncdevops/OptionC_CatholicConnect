namespace CatholicConnect.Donor.API.Tests.Validators.Giving
{
    /// <summary>
    /// Tests of the Make Donation validators (the legacy checked in the browser only, and only "above 0" for the amount): the target, the amount
    /// 1.00 to 999,999.99 with two decimals, the frequency and its date fields (Effective From not before today, Authorized Until at least 6 days,
    /// 1 month or 1 year after it and at most 5 years after it), the weekdays, the day of month, Pay As Group, the category of an organisation
    /// donation and the prayer intention.
    /// </summary>
    public class GivingValidatorTests
    {
        /// <summary>A valid one-time event donation.</summary>
        /// <returns>The input.</returns>
        private static DonationSaveDTO OneTime()
        {
            return new DonationSaveDTO { Payment = new PaymentChoiceDTO { PaymentMethodId = 31 }, EventId = 27, Amount = 100m, DonationFrequency = GivingLimits.FrequencyOneTime };
        }

        /// <summary>A valid recurring event donation of the given frequency.</summary>
        /// <param name="frequency">3, 4 or 5.</param>
        /// <returns>The input.</returns>
        private static DonationSaveDTO Recurring(int frequency)
        {
            return new DonationSaveDTO { Payment = new PaymentChoiceDTO { PaymentMethodId = 31 }, EventId = 27, Amount = 25.50m, DonationFrequency = frequency, EffectiveFrom = DateTime.Today, AuthorizedUntil = DateTime.Today.AddYears(1), RecurringDays = "1010100", RecurringDate = 15 };
        }

        /// <summary>The only error message of an input.</summary>
        /// <param name="input">The input.</param>
        /// <returns>The message.</returns>
        private static string Error(DonationSaveDTO input)
        {
            return Assert.Single(new DonationSaveDTOValidator().Validate(input).Errors).ErrorMessage;
        }

        /// <summary>A one-time event donation, a scheduled one, the three recurring ones and an organisation donation with a category are valid.</summary>
        [Fact]
        public void Save_ValidInputs_AreValid()
        {
            var validator = new DonationSaveDTOValidator();

            Assert.True(validator.Validate(OneTime()).IsValid);
            Assert.True(validator.Validate(new DonationSaveDTO { Payment = new PaymentChoiceDTO { PaymentMethodId = 31 }, EventId = 27, Amount = 1m, DonationFrequency = GivingLimits.FrequencyScheduled, TransactionOn = DateTime.Today }).IsValid);
            Assert.True(validator.Validate(Recurring(GivingLimits.FrequencyWeekly)).IsValid);
            Assert.True(validator.Validate(Recurring(GivingLimits.FrequencyMonthly)).IsValid);
            Assert.True(validator.Validate(Recurring(GivingLimits.FrequencyAnnual)).IsValid);
            Assert.True(validator.Validate(new DonationSaveDTO { Payment = new PaymentChoiceDTO { PaymentMethodId = 31 }, OrganizationId = 1040, CategoryId = 3, Amount = 999_999.99m, DonorTypeId = 2, GroupId = 17, PrayerIntention = new string('p', 200) }).IsValid);
        }

        /// <summary>The target is exactly one of an event and an organisation.</summary>
        /// <param name="eventId">The event.</param>
        /// <param name="organizationId">The organisation.</param>
        [Theory]
        [InlineData(null, null)]
        [InlineData(27, 1040)]
        [InlineData(0, null)]
        [InlineData(null, -1)]
        public void Target_NotExactlyOne_FailsWithDonationTargetRequired(int? eventId, int? organizationId)
        {
            Assert.Equal(DonorMessages.DonationTargetRequired, Assert.Single(new DonationTargetDTOValidator().Validate(new DonationTargetDTO { EventId = eventId, OrganizationId = organizationId }).Errors).ErrorMessage);
            Assert.True(new DonationTargetDTOValidator().Validate(new DonationTargetDTO { OrganizationId = 1040 }).IsValid);
        }

        /// <summary>An amount outside 1.00 to 999,999.99 answers the range message (the legacy accepted $0.01).</summary>
        /// <param name="amount">The amount.</param>
        [Theory]
        [InlineData(0)]
        [InlineData(0.99)]
        [InlineData(1_000_000)]
        public void Amount_OutOfRange_FailsWithGivingAmountRange(double amount)
        {
            var input = OneTime();
            input.Amount = (decimal)amount;

            Assert.Equal(DonorMessages.GivingAmountRange, Error(input));
        }

        /// <summary>An amount with three decimals answers the decimals message.</summary>
        [Fact]
        public void Amount_ThreeDecimals_FailsWithAmountDecimals()
        {
            var input = OneTime();
            input.Amount = 10.505m;

            Assert.Equal(DonorMessages.AmountDecimals, Error(input));
        }

        /// <summary>A frequency outside 1 to 5 answers 400 (the legacy procedure accepted 6).</summary>
        /// <param name="frequency">The frequency.</param>
        [Theory]
        [InlineData(0)]
        [InlineData(6)]
        public void Frequency_OutOfRange_FailsWithDonationFrequencyInvalid(int frequency)
        {
            var input = OneTime();
            input.DonationFrequency = frequency;

            Assert.Equal(DonorMessages.DonationFrequencyInvalid, Error(input));
        }

        /// <summary>An organisation donation is one-time only and needs a category.</summary>
        [Fact]
        public void OrganizationDonation_RecurringOrNoCategory_Fails()
        {
            var recurring = new DonationSaveDTO { Payment = new PaymentChoiceDTO { PaymentMethodId = 31 }, OrganizationId = 1040, CategoryId = 3, Amount = 10m, DonationFrequency = GivingLimits.FrequencyScheduled, TransactionOn = DateTime.Today };
            var noCategory = new DonationSaveDTO { Payment = new PaymentChoiceDTO { PaymentMethodId = 31 }, OrganizationId = 1040, Amount = 10m };

            Assert.Equal(DonorMessages.OrganizationDonationOneTime, Error(recurring));
            Assert.Equal(DonorMessages.CategoryRequired, Error(noCategory));
        }

        /// <summary>Pay As must be 1 or 2, and a group donation names its group.</summary>
        [Fact]
        public void PayAs_InvalidTypeOrMissingGroup_Fails()
        {
            var badType = OneTime();
            badType.DonorTypeId = 3;
            var noGroup = OneTime();
            noGroup.DonorTypeId = DonationLimits.DonorTypeGroup;

            Assert.Equal(DonorMessages.DonorTypeInvalid, Error(badType));
            Assert.Equal(DonorMessages.GroupRequired, Error(noGroup));
        }

        /// <summary>A scheduled donation needs its date, not before today.</summary>
        [Fact]
        public void Scheduled_MissingOrPastDate_Fails()
        {
            var missing = new DonationSaveDTO { Payment = new PaymentChoiceDTO { PaymentMethodId = 31 }, EventId = 27, Amount = 10m, DonationFrequency = GivingLimits.FrequencyScheduled };
            var past = new DonationSaveDTO { Payment = new PaymentChoiceDTO { PaymentMethodId = 31 }, EventId = 27, Amount = 10m, DonationFrequency = GivingLimits.FrequencyScheduled, TransactionOn = DateTime.Today.AddDays(-1) };

            Assert.Equal(DonorMessages.ScheduledDateRequired, Error(missing));
            Assert.Equal(DonorMessages.ScheduledDateInPast, Error(past));
        }

        /// <summary>Effective From is required and not before today; Authorized Until is required.</summary>
        [Fact]
        public void Recurring_MissingOrPastDates_Fail()
        {
            var missingFrom = Recurring(GivingLimits.FrequencyMonthly);
            missingFrom.EffectiveFrom = null;
            var pastFrom = Recurring(GivingLimits.FrequencyMonthly);
            pastFrom.EffectiveFrom = DateTime.Today.AddDays(-1);
            var missingUntil = Recurring(GivingLimits.FrequencyMonthly);
            missingUntil.AuthorizedUntil = null;

            Assert.Equal(DonorMessages.EffectiveFromRequired, Error(missingFrom));
            Assert.Equal(DonorMessages.EffectiveFromInPast, Error(pastFrom));
            Assert.Equal(DonorMessages.AuthorizedUntilRequired, Error(missingUntil));
        }

        /// <summary>Authorized Until must be at least 6 days (weekly), 1 month (monthly) or 1 year (annual) after Effective From; exactly the minimum is valid.</summary>
        /// <param name="frequency">The frequency.</param>
        [Theory]
        [InlineData(3)]
        [InlineData(4)]
        [InlineData(5)]
        public void Recurring_RangeTooShort_FailsWithRecurringRangeInvalid(int frequency)
        {
            var input = Recurring(frequency);
            var minimum = frequency switch
            {
                3 => DateTime.Today.AddDays(GivingLimits.WeeklyMinDays),
                4 => DateTime.Today.AddMonths(GivingLimits.MonthlyMinMonths),
                _ => DateTime.Today.AddYears(GivingLimits.AnnualMinYears)
            };
            input.AuthorizedUntil = minimum;
            Assert.True(new DonationSaveDTOValidator().Validate(input).IsValid);

            input.AuthorizedUntil = minimum.AddDays(-1);
            Assert.Equal(DonorMessages.RecurringRangeInvalid, Error(input));
        }

        /// <summary>Authorized Until more than 5 years after Effective From answers 400 (the legacy had no limit).</summary>
        [Fact]
        public void Recurring_RangeAboveFiveYears_FailsWithDateRangeTooLong()
        {
            var input = Recurring(GivingLimits.FrequencyWeekly);
            input.AuthorizedUntil = DateTime.Today.AddYears(GivingLimits.RangeMaxYears);
            Assert.True(new DonationSaveDTOValidator().Validate(input).IsValid);

            input.AuthorizedUntil = DateTime.Today.AddYears(GivingLimits.RangeMaxYears).AddDays(1);
            Assert.Equal(DonorMessages.DateRangeTooLong, Error(input));
        }

        /// <summary>A weekly donation needs seven '0' / '1' characters with at least one day.</summary>
        /// <param name="days">The mask.</param>
        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("0000000")]
        [InlineData("101")]
        [InlineData("1x10000")]
        public void Weekly_NoValidDays_FailsWithWeekDaysRequired(string? days)
        {
            var input = Recurring(GivingLimits.FrequencyWeekly);
            input.RecurringDays = days;

            Assert.Equal(DonorMessages.WeekDaysRequired, Error(input));
        }

        /// <summary>A monthly or annual donation needs a day 1 to 28.</summary>
        /// <param name="day">The day.</param>
        [Theory]
        [InlineData(null)]
        [InlineData(0)]
        [InlineData(29)]
        public void Monthly_DayOutOfRange_FailsWithDayOfMonthRange(int? day)
        {
            var input = Recurring(GivingLimits.FrequencyMonthly);
            input.RecurringDate = day;

            Assert.Equal(DonorMessages.DayOfMonthRange, Error(input));
        }

        /// <summary>A prayer intention above 200 characters answers 400.</summary>
        [Fact]
        public void PrayerIntention_TooLong_FailsWithPrayerIntentionTooLong()
        {
            var input = OneTime();
            input.PrayerIntention = new string('p', GivingLimits.PrayerIntentionMaxLength + 1);

            Assert.Equal(DonorMessages.PrayerIntentionTooLong, Error(input));
        }
    }
}
