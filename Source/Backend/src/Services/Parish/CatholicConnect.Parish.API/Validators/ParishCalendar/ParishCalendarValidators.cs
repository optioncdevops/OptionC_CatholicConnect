namespace CatholicConnect.Parish.API.Validators.ParishCalendar
{
    /// <summary>
    /// FluentValidation validator for CalendarItemBaseDTO: the rules an add and an update share (the category and title required, the texts within their
    /// columns, the start and end required with the end after the start and at most 31 days later, a recurring item on one day with a valid recurrence and
    /// last day, a known reminder and status). Whether the category is active and the location is free are rules of the procedure.
    /// </summary>
    public class CalendarItemBaseDTOValidator: AbstractValidator<CalendarItemBaseDTO>
    {
        /// <summary>
        /// Declares the shared rules.
        /// </summary>
        public CalendarItemBaseDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.CategoryId).NotNull().WithMessage(ParishMessages.CalendarItemCategoryRequired)
                .InclusiveBetween((byte)1, ParishCalendarLimits.CategoryMax).WithMessage(ParishMessages.CalendarItemCategoryInvalid);
            RuleFor(input => input.Title).NotEmpty().WithMessage(ParishMessages.CalendarItemTitleRequired).MaximumLength(ParishCalendarLimits.TitleMaxLength).WithMessage(ParishMessages.CalendarItemTitleTooLong);
            RuleFor(input => input.Description).MaximumLength(ParishCalendarLimits.DescriptionMaxLength).WithMessage(ParishMessages.CalendarItemDescriptionTooLong);
            RuleFor(input => input.Location).MaximumLength(ParishCalendarLimits.LocationMaxLength).WithMessage(ParishMessages.CalendarItemLocationTooLong);
            RuleFor(input => input.Coordinator).MaximumLength(ParishCalendarLimits.CoordinatorMaxLength).WithMessage(ParishMessages.CalendarItemCoordinatorTooLong);
            RuleFor(input => input.TargetAudience).MaximumLength(ParishCalendarLimits.AudienceMaxLength).WithMessage(ParishMessages.CalendarItemAudienceTooLong);
            RuleFor(input => input.StartsAt).NotNull().WithMessage(ParishMessages.CalendarItemStartRequired);
            RuleFor(input => input.EndsAt).NotNull().WithMessage(ParishMessages.CalendarItemEndRequired)
                .Must((input, end) => input.StartsAt is null || (input.IsAllDay ? end!.Value.Date >= input.StartsAt.Value.Date : end > input.StartsAt)).WithMessage(ParishMessages.CalendarItemEndBeforeStart)
                .Must((input, end) => input.StartsAt is null || (end!.Value.Date - input.StartsAt.Value.Date).TotalDays <= ParishCalendarLimits.ItemMaxSpanDays).WithMessage(ParishMessages.CalendarItemSpanTooLong)
                .Must((input, end) => input.StartsAt is null || input.Recurrence == CalendarRecurrence.None || end!.Value.Date == input.StartsAt.Value.Date).WithMessage(ParishMessages.CalendarItemRecurringSameDay);
            RuleFor(input => input.Recurrence).IsInEnum().WithMessage(ParishMessages.CalendarItemRecurrenceInvalid);
            RuleFor(input => input.RecursUntil).Must((input, until) => input.StartsAt is null || until!.Value.Date >= input.StartsAt.Value.Date).WithMessage(ParishMessages.CalendarItemRecursUntilInvalid)
                .When(input => input.RecursUntil is not null && input.Recurrence != CalendarRecurrence.None);
            RuleFor(input => input.ReminderMinutes).Must(minutes => ParishCalendarLimits.ReminderMinutes.Contains(minutes!.Value)).WithMessage(ParishMessages.CalendarItemReminderInvalid)
                .When(input => input.ReminderMinutes is not null);
            RuleFor(input => input.Status).InclusiveBetween(CalendarItemStatus.Planned, CalendarItemStatus.Canceled).WithMessage(ParishMessages.CalendarItemStatusInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for CalendarItemDTO (add): the shared rules.
    /// </summary>
    public class CalendarItemDTOValidator: AbstractValidator<CalendarItemDTO>
    {
        /// <summary>
        /// Declares the rules of the add form.
        /// </summary>
        public CalendarItemDTOValidator()
        {
            Include(new CalendarItemBaseDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for CalendarItemUpdateDTO (update): the shared rules and the identifier.
    /// </summary>
    public class CalendarItemUpdateDTOValidator: AbstractValidator<CalendarItemUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the edit form.
        /// </summary>
        public CalendarItemUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new CalendarItemBaseDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishMessages.CalendarItemInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for ParishCalendarQueryDTO: both days required, the last not before the first, at most ParishCalendarLimits.CalendarMaxDays
    /// days.
    /// </summary>
    public class ParishCalendarQueryDTOValidator: AbstractValidator<ParishCalendarQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the calendar query.
        /// </summary>
        public ParishCalendarQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.FromDate).NotNull().WithMessage(ParishMessages.ParishCalendarRangeInvalid);
            RuleFor(input => input.ToDate).NotNull().WithMessage(ParishMessages.ParishCalendarRangeInvalid)
                .Must((input, to) => input.FromDate is null || (to >= input.FromDate && (to.Value - input.FromDate.Value).TotalDays < ParishCalendarLimits.CalendarMaxDays))
                .WithMessage(ParishMessages.ParishCalendarRangeInvalid);
        }
    }
}
