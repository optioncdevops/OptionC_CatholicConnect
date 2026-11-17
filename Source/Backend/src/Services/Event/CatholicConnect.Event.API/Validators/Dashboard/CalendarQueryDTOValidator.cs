namespace CatholicConnect.Event.API.Validators.Dashboard
{
    /// <summary>
    /// FluentValidation validator for CalendarQueryDTO: both dates present, the end not before the start, a window of at most 62 days, a positive event type when given.
    /// </summary>
    public class CalendarQueryDTOValidator: AbstractValidator<CalendarQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the calendar request.
        /// </summary>
        public CalendarQueryDTOValidator()
        {
            RuleFor(input => input.StartDate).NotEqual(default(DateTime)).WithMessage(EventMessages.CalendarStartDateRequired);
            RuleFor(input => input.EndDate).NotEqual(default(DateTime)).WithMessage(EventMessages.CalendarEndDateRequired);
            RuleFor(input => input.EndDate).GreaterThanOrEqualTo(input => input.StartDate).When(input => input.StartDate != default && input.EndDate != default).WithMessage(EventMessages.CalendarEndBeforeStart);
            RuleFor(input => input.EndDate).LessThanOrEqualTo(input => input.StartDate.AddDays(DashboardLimits.CalendarMaxDays - 1)).When(input => input.StartDate != default && input.EndDate >= input.StartDate).WithMessage(EventMessages.CalendarWindowTooLong);
            RuleFor(input => input.EventTypeId).GreaterThan(0).When(input => input.EventTypeId.HasValue).WithMessage(EventMessages.CalendarEventTypeInvalid);
        }
    }
}
