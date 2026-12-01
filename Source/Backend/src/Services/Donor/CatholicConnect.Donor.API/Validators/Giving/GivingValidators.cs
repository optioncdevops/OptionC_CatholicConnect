namespace CatholicConnect.Donor.API.Validators.Giving
{
    /// <summary>
    /// FluentValidation validator for DonationTargetDTO (the Make Donation form): exactly one of a positive event id and a positive organisation
    /// id.
    /// </summary>
    public class DonationTargetDTOValidator: AbstractValidator<DonationTargetDTO>
    {
        /// <summary>
        /// Declares the rule of a Make Donation target.
        /// </summary>
        public DonationTargetDTOValidator()
        {
            RuleFor(target => target).Must(target => (target.EventId is > 0) ^ (target.OrganizationId is > 0) && (target.EventId is null || target.OrganizationId is null)).WithMessage(DonorMessages.DonationTargetRequired).OverridePropertyName(nameof(DonationTargetDTO.EventId));
        }
    }

    /// <summary>
    /// FluentValidation validator for DonationValuesDTO (the values of a new donation and of a schedule edit), the server's rule set (the legacy
    /// checked in the browser only, and "above 0" for the amount): the amount 1.00 to 999,999.99 with two decimals; the frequency 1 to 5; Pay As
    /// individual or group with its group; frequency 2 a date not before today; frequencies 3 to 5 Effective From not before today and
    /// Authorized Until at least 6 days (weekly), 1 month (monthly) or 1 year (annual) after it and at most 5 years after it; weekly at least one
    /// day of the Monday-first mask; monthly and annual a day 1 to 28; the prayer intention at most 200 characters. That the group is the
    /// caller's is checked by the procedure.
    /// </summary>
    public class DonationValuesDTOValidator: AbstractValidator<DonationValuesDTO>
    {
        /// <summary>
        /// Declares the rules of the donation values.
        /// </summary>
        public DonationValuesDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Amount).InclusiveBetween(GivingLimits.AmountMin, GivingLimits.AmountMax).WithMessage(DonorMessages.GivingAmountRange).Must(amount => decimal.Round(amount, DonationLimits.MoneyDecimals) == amount).WithMessage(DonorMessages.AmountDecimals);
            RuleFor(input => input.DonationFrequency).InclusiveBetween(GivingLimits.FrequencyOneTime, GivingLimits.FrequencyAnnual).WithMessage(DonorMessages.DonationFrequencyInvalid);
            RuleFor(input => input.DonorTypeId).Must(type => type is DonationLimits.DonorTypeIndividual or DonationLimits.DonorTypeGroup).WithMessage(DonorMessages.DonorTypeInvalid);
            RuleFor(input => input.GroupId).NotNull().WithMessage(DonorMessages.GroupRequired).GreaterThan(0).WithMessage(DonorMessages.GroupRequired).When(input => input.DonorTypeId == DonationLimits.DonorTypeGroup);
            RuleFor(input => input.TransactionOn).NotNull().WithMessage(DonorMessages.ScheduledDateRequired).Must(date => date!.Value.Date >= DateTime.Today).WithMessage(DonorMessages.ScheduledDateInPast).When(input => input.DonationFrequency == GivingLimits.FrequencyScheduled);
            RuleFor(input => input.EffectiveFrom).NotNull().WithMessage(DonorMessages.EffectiveFromRequired).Must(date => date!.Value.Date >= DateTime.Today).WithMessage(DonorMessages.EffectiveFromInPast).When(input => input.DonationFrequency is GivingLimits.FrequencyWeekly or GivingLimits.FrequencyMonthly or GivingLimits.FrequencyAnnual);
            RuleFor(input => input.AuthorizedUntil).NotNull().WithMessage(DonorMessages.AuthorizedUntilRequired).When(input => input.DonationFrequency is GivingLimits.FrequencyWeekly or GivingLimits.FrequencyMonthly or GivingLimits.FrequencyAnnual);
            RuleFor(input => input).Must(input => input.AuthorizedUntil!.Value.Date >= (input.DonationFrequency == GivingLimits.FrequencyWeekly ? input.EffectiveFrom!.Value.Date.AddDays(GivingLimits.WeeklyMinDays) : input.DonationFrequency == GivingLimits.FrequencyMonthly ? input.EffectiveFrom!.Value.Date.AddMonths(GivingLimits.MonthlyMinMonths) : input.EffectiveFrom!.Value.Date.AddYears(GivingLimits.AnnualMinYears))).WithMessage(DonorMessages.RecurringRangeInvalid).Must(input => input.AuthorizedUntil!.Value.Date <= input.EffectiveFrom!.Value.Date.AddYears(GivingLimits.RangeMaxYears)).WithMessage(DonorMessages.DateRangeTooLong).OverridePropertyName(nameof(DonationValuesDTO.AuthorizedUntil)).When(input => input.DonationFrequency is GivingLimits.FrequencyWeekly or GivingLimits.FrequencyMonthly or GivingLimits.FrequencyAnnual && input.EffectiveFrom.HasValue && input.AuthorizedUntil.HasValue);
            RuleFor(input => input.RecurringDays).NotEmpty().WithMessage(DonorMessages.WeekDaysRequired).Matches(GivingLimits.RecurringDaysPattern).WithMessage(DonorMessages.WeekDaysRequired).Must(days => days!.Contains('1', StringComparison.Ordinal)).WithMessage(DonorMessages.WeekDaysRequired).When(input => input.DonationFrequency == GivingLimits.FrequencyWeekly);
            RuleFor(input => input.RecurringDate).NotNull().WithMessage(DonorMessages.DayOfMonthRange).InclusiveBetween(GivingLimits.DayOfMonthMin, GivingLimits.DayOfMonthMax).WithMessage(DonorMessages.DayOfMonthRange).When(input => input.DonationFrequency is GivingLimits.FrequencyMonthly or GivingLimits.FrequencyAnnual);
            RuleFor(input => input.PrayerIntention).MaximumLength(GivingLimits.PrayerIntentionMaxLength).WithMessage(DonorMessages.PrayerIntentionTooLong);
            RuleFor(input => input.Payment!).NotNull().WithMessage(DonorMessages.PaymentMethodChoiceRequired).SetValidator(new PaymentChoiceDTOValidator()).When(input => input.DonationFrequency == GivingLimits.FrequencyOneTime);
        }
    }

    /// <summary>
    /// FluentValidation validator for DonationSaveDTO (Pay on Make Donation): exactly one of an event and an organisation; an organisation
    /// donation one-time with a category; the values of DonationValuesDTOValidator. That the event, the organisation and the category are the
    /// caller's is checked by the procedure.
    /// </summary>
    public class DonationSaveDTOValidator: AbstractValidator<DonationSaveDTO>
    {
        /// <summary>
        /// Declares the rules of a Make Donation save.
        /// </summary>
        public DonationSaveDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input).Must(input => (input.EventId is > 0) ^ (input.OrganizationId is > 0) && (input.EventId is null || input.OrganizationId is null)).WithMessage(DonorMessages.DonationTargetRequired).OverridePropertyName(nameof(DonationSaveDTO.EventId));
            Include(new DonationValuesDTOValidator());
            RuleFor(input => input.DonationFrequency).Equal(GivingLimits.FrequencyOneTime).WithMessage(DonorMessages.OrganizationDonationOneTime).When(input => input.OrganizationId is > 0 && input.EventId is null);
            RuleFor(input => input.CategoryId).NotNull().WithMessage(DonorMessages.CategoryRequired).GreaterThan(0).WithMessage(DonorMessages.CategoryRequired).When(input => input.OrganizationId is > 0 && input.EventId is null);
            RuleFor(input => input.Payment!).NotNull().WithMessage(DonorMessages.PaymentMethodChoiceRequired).SetValidator(new PaymentChoiceDTOValidator()).When(input => input.DonationFrequency != GivingLimits.FrequencyOneTime);
        }
    }

    /// <summary>
    /// FluentValidation validator for ScheduleKeyDTO (the edit of a schedule or money pledge): exactly one of a positive schedule id and a
    /// positive donation id.
    /// </summary>
    public class ScheduleKeyDTOValidator: AbstractValidator<ScheduleKeyDTO>
    {
        /// <summary>
        /// Declares the rule of a schedule key.
        /// </summary>
        public ScheduleKeyDTOValidator()
        {
            RuleFor(key => key).Must(key => (key.ScheduleId is > 0) ^ (key.DonationId is > 0) && (key.ScheduleId is null || key.DonationId is null)).WithMessage(DonorMessages.ScheduleKeyRequired).OverridePropertyName(nameof(ScheduleKeyDTO.ScheduleId));
        }
    }

    /// <summary>
    /// FluentValidation validator for ScheduleStopDTO (Stop Recurring): a schedule, Stop On not before today (legacy "future date" in the browser
    /// only) and the comment at most 200 characters (legacy 200 in the page, 250 in the procedure, 350 in the column, defect 12).
    /// </summary>
    public class ScheduleStopDTOValidator: AbstractValidator<ScheduleStopDTO>
    {
        /// <summary>
        /// Declares the rules of a stop.
        /// </summary>
        public ScheduleStopDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.ScheduleId).GreaterThan(0).WithMessage(DonorMessages.ScheduleRequired);
            RuleFor(input => input.StopOn).NotNull().WithMessage(DonorMessages.StopOnRequired).Must(date => date!.Value.Date >= DateTime.Today).WithMessage(DonorMessages.StopOnInPast);
            RuleFor(input => input.Comments).MaximumLength(GivingLimits.StopCommentsMaxLength).WithMessage(DonorMessages.StopCommentsTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for SingleGivingQueryDTO (My Giving, Single Transaction): the paging rules, the donor type 1 or 2, the donation
    /// type 1 to 5 and the status 1 to 3 when given.
    /// </summary>
    public class SingleGivingQueryDTOValidator: AbstractValidator<SingleGivingQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the single list query.
        /// </summary>
        public SingleGivingQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.DonorTypeId).Must(type => type is DonationLimits.DonorTypeIndividual or DonationLimits.DonorTypeGroup).WithMessage(DonorMessages.DonorTypeInvalid);
            RuleFor(input => input.DonationTypeId).InclusiveBetween(GivingLimits.DonationTypeMin, GivingLimits.DonationTypeMax).WithMessage(DonorMessages.DonationTypeInvalid).When(input => input.DonationTypeId.HasValue);
            RuleFor(input => input.StatusGroupId).InclusiveBetween(GivingLimits.StatusGroupProcessing, GivingLimits.StatusGroupCancelled).WithMessage(DonorMessages.StatusGroupInvalid).When(input => input.StatusGroupId.HasValue);
        }
    }

    /// <summary>
    /// FluentValidation validator for RecurringGivingQueryDTO (My Giving, Recurring Transaction): the paging rules and the donor type 1 or 2.
    /// </summary>
    public class RecurringGivingQueryDTOValidator: AbstractValidator<RecurringGivingQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the recurring list query.
        /// </summary>
        public RecurringGivingQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.DonorTypeId).Must(type => type is DonationLimits.DonorTypeIndividual or DonationLimits.DonorTypeGroup).WithMessage(DonorMessages.DonorTypeInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for FailedDonationQueryDTO (Failed Donations): the paging rules and the tab 1 (online) or 2 (in-hand cheques).
    /// </summary>
    public class FailedDonationQueryDTOValidator: AbstractValidator<FailedDonationQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the failed list query.
        /// </summary>
        public FailedDonationQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.ListKind).Must(kind => kind is GivingLimits.FailedListOnline or GivingLimits.FailedListCheque).WithMessage(DonorMessages.FailedListInvalid);
        }
    }
}
