namespace CatholicConnect.Event.API.Validators.Event
{
    /// <summary>
    /// FluentValidation validator for EventStatusDTO (the status buttons of the edit page): the status is given. Whether it is a status of the parish is a
    /// business rule of the procedure.
    /// </summary>
    public class EventStatusDTOValidator: AbstractValidator<EventStatusDTO>
    {
        /// <summary>
        /// Declares the rules of the status.
        /// </summary>
        public EventStatusDTOValidator()
        {
            RuleFor(input => input.StatusId).GreaterThan(0).WithMessage(EventMessages.EventStatusRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for EventDTO (add and update): the format rules of the form (lengths, ranges, the date and time texts, the fund-raising amount).
    /// Whether the name is free, the lookups and the coordinator are the parish's and the start is not in the past are business rules of the procedure, on the
    /// server clock.
    /// </summary>
    public class EventDTOValidator: AbstractValidator<EventDTO>
    {
        /// <summary>
        /// Declares the rules of the form.
        /// </summary>
        public EventDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new EventStatusDTOValidator());
            RuleFor(input => input.Name).NotEmpty().WithMessage(EventMessages.EventNameRequired).Must(name => name.Trim().Length <= EventLimits.NameMaxLength).WithMessage(EventMessages.EventNameTooLong).Matches(EventLimits.NamePattern).WithMessage(EventMessages.EventNameInvalid);
            RuleFor(input => input.Description).NotEmpty().WithMessage(EventMessages.EventDescriptionRequired).MaximumLength(EventLimits.DescriptionMaxLength).WithMessage(EventMessages.EventDescriptionTooLong);
            RuleFor(input => input.ModeOfEvent).InclusiveBetween(0, EventLimits.ModeOfEventMax).WithMessage(EventMessages.EventModeInvalid);
            RuleFor(input => input.NumberOfParticipants).InclusiveBetween(EventLimits.ParticipantsMin, EventLimits.ParticipantsMax).WithMessage(EventMessages.EventParticipantsInvalid);
            RuleFor(input => input.Tags).MaximumLength(EventLimits.TagsMaxLength).WithMessage(EventMessages.EventTagsTooLong);
            RuleFor(input => input.StartDate).Must(date => ConversionHelper.ToDateOnlyNull(date, EventLimits.DateFormat) is not null).WithMessage(EventMessages.EventStartDateInvalid);
            RuleFor(input => input.StartTime).Must(time => ConversionHelper.ToTimeOnlyNull(time, EventLimits.TimeFormat) is not null).WithMessage(EventMessages.EventStartTimeInvalid);
            RuleFor(input => input.EndDate).Must(date => ConversionHelper.ToDateOnlyNull(date, EventLimits.DateFormat) is not null).WithMessage(EventMessages.EventEndDateInvalid);
            RuleFor(input => input.EndTime).Must(time => ConversionHelper.ToTimeOnlyNull(time, EventLimits.TimeFormat) is not null).WithMessage(EventMessages.EventEndTimeInvalid);
            RuleFor(input => input).Must(input => ConversionHelper.ToDateTime($"{input.EndDate} {input.EndTime}", EventLimits.DateTimeFormat) > ConversionHelper.ToDateTime($"{input.StartDate} {input.StartTime}", EventLimits.DateTimeFormat)).WithMessage(EventMessages.EventEndNotAfterStart).OverridePropertyName(nameof(EventDTO.EndTime)).When(input => ConversionHelper.ToDateOnlyNull(input.StartDate, EventLimits.DateFormat) is not null && ConversionHelper.ToTimeOnlyNull(input.StartTime, EventLimits.TimeFormat) is not null && ConversionHelper.ToDateOnlyNull(input.EndDate, EventLimits.DateFormat) is not null && ConversionHelper.ToTimeOnlyNull(input.EndTime, EventLimits.TimeFormat) is not null);
            RuleFor(input => input.TimeZoneId).NotEmpty().WithMessage(EventMessages.EventTimeZoneRequired).MaximumLength(EventLimits.TimeZoneMaxLength).WithMessage(EventMessages.EventTimeZoneTooLong);
            RuleFor(input => input.LocationId).NotNull().WithMessage(EventMessages.EventLocationRequired).GreaterThan(0).WithMessage(EventMessages.EventLocationRequired).When(input => input.ModeOfEvent != EventLimits.ModeOnline);
            RuleFor(input => input.LocationId).GreaterThan(0).WithMessage(EventMessages.EventLocationRequired).When(input => input.ModeOfEvent == EventLimits.ModeOnline && input.LocationId is not null);
            RuleFor(input => input.MeetingLink).NotEmpty().WithMessage(EventMessages.EventMeetingLinkRequired).When(input => input.ModeOfEvent == EventLimits.ModeOnline);
            RuleFor(input => input.MeetingLink).Must(link => link!.Trim().Length <= EventLimits.MeetingLinkMaxLength).WithMessage(EventMessages.EventMeetingLinkTooLong).Must(link => Uri.TryCreate(link!.Trim(), UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps) && !string.IsNullOrEmpty(uri.Host)).WithMessage(EventMessages.EventMeetingLinkInvalid).When(input => !string.IsNullOrWhiteSpace(input.MeetingLink));
            RuleFor(input => input.CategoryId).GreaterThan(0).WithMessage(EventMessages.EventCategoryRequired);
            RuleFor(input => input.EventTypeId).GreaterThan(0).WithMessage(EventMessages.EventTypeInvalid).When(input => input.EventTypeId is not null);
            RuleFor(input => input.CoordinatorUserId).GreaterThan(0).WithMessage(EventMessages.EventCoordinatorRequired);
            RuleFor(input => input.CurrencyCode).Matches("^[A-Za-z]{3}$").WithMessage(EventMessages.CurrencyInvalid).When(input => !string.IsNullOrWhiteSpace(input.CurrencyCode));
            RuleFor(input => input.TargetAmount).NotNull().WithMessage(EventMessages.EventTargetAmountRequired).GreaterThan(0).WithMessage(EventMessages.EventTargetAmountRequired).When(input => input.IsFundRaising);
        }
    }

    /// <summary>
    /// FluentValidation validator for EventQueryDTO: the shared paging, search and sort rules (PagedQueryDTOValidator) and the tab.
    /// </summary>
    public class EventQueryDTOValidator: AbstractValidator<EventQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public EventQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.Tab).InclusiveBetween(EventLimits.TabAll, EventLimits.TabArchived).WithMessage(EventMessages.EventTabInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for CoordinatorQueryDTO: the shared paging, search and sort rules (PagedQueryDTOValidator).
    /// </summary>
    public class CoordinatorQueryDTOValidator: AbstractValidator<CoordinatorQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the coordinator query.
        /// </summary>
        public CoordinatorQueryDTOValidator()
        {
            Include(new PagedQueryDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for EventGreetingsDTO: each greeting at most the column size.
    /// </summary>
    public class EventGreetingsDTOValidator: AbstractValidator<EventGreetingsDTO>
    {
        /// <summary>
        /// Declares the rules of the greetings.
        /// </summary>
        public EventGreetingsDTOValidator()
        {
            RuleFor(input => input.Greeting1).MaximumLength(EventLimits.GreetingMaxLength).WithMessage(EventMessages.EventGreetingTooLong);
            RuleFor(input => input.Greeting2).MaximumLength(EventLimits.GreetingMaxLength).WithMessage(EventMessages.EventGreetingTooLong);
        }
    }
}
