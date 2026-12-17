namespace CatholicConnect.DPCommon.Application.Validators.ChurchEvent
{
    /// <summary>
    /// FluentValidation validator for ChurchEventCalendarQueryDTO (the event calendar): two valid days (yyyy-MM-dd), the last on or after the first and at most 62 days after
    /// it, and a category above 0 when one is given.
    /// </summary>
    public class ChurchEventCalendarQueryDTOValidator: AbstractValidator<ChurchEventCalendarQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the calendar query.
        /// </summary>
        public ChurchEventCalendarQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.FromDate).Must(date => ConversionHelper.ToDateOnlyNull(date, ChurchEventLimits.DateFormat) is not null).WithMessage(DPCommonMessages.ChurchEventFromDateInvalid);
            RuleFor(input => input.ToDate).Must(date => ConversionHelper.ToDateOnlyNull(date, ChurchEventLimits.DateFormat) is not null).WithMessage(DPCommonMessages.ChurchEventToDateInvalid);
            RuleFor(input => input.ToDate).Must((input, date) => ConversionHelper.ToDateOnlyNull(date, ChurchEventLimits.DateFormat)!.Value >= ConversionHelper.ToDateOnlyNull(input.FromDate, ChurchEventLimits.DateFormat)!.Value).WithMessage(DPCommonMessages.ChurchEventToDateBeforeFromDate)
                .Must((input, date) => ConversionHelper.ToDateOnlyNull(date, ChurchEventLimits.DateFormat)!.Value.DayNumber - ConversionHelper.ToDateOnlyNull(input.FromDate, ChurchEventLimits.DateFormat)!.Value.DayNumber <= ChurchEventLimits.MaxCalendarDays).WithMessage(DPCommonMessages.ChurchEventCalendarRangeTooLong)
                .When(input => ConversionHelper.ToDateOnlyNull(input.FromDate, ChurchEventLimits.DateFormat) is not null && ConversionHelper.ToDateOnlyNull(input.ToDate, ChurchEventLimits.DateFormat) is not null);
            RuleFor(input => input.CategoryId).GreaterThan(0).WithMessage(DPCommonMessages.NewsFilterInvalid).When(input => input.CategoryId is not null);
        }
    }
}
