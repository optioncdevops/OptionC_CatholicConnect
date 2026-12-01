namespace CatholicConnect.Event.API.Validators.Ticket
{
    /// <summary>
    /// FluentValidation validator for TicketDTO (add and update): the ticket type, the price of a paid ticket (above 0, at most 999,999.99), the quantity (0 to 99,999,
    /// 0 = unlimited), the description (500), the sales period texts (yyyy-MM-dd and HH:mm, the end after the start) and the tickets per order (1 to 100, the
    /// minimum not above the maximum, the maximum not above a limited quantity). Whether the ticket type is the parish's, the sales period is in the future and not
    /// after the event, the event has room for the quantity and the type is not used yet are business rules of the procedure, on the server clock.
    /// </summary>
    public class TicketDTOValidator: AbstractValidator<TicketDTO>
    {
        /// <summary>
        /// Declares the rules of the form.
        /// </summary>
        public TicketDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.TicketName).NotEmpty().WithMessage(EventMessages.TicketNameRequired).Must(name => name.Trim().Length <= TicketLimits.NameMaxLength).WithMessage(EventMessages.TicketNameTooLong);
            RuleFor(input => input.Price).NotNull().WithMessage(EventMessages.TicketPriceInvalid).GreaterThan(0).WithMessage(EventMessages.TicketPriceInvalid).LessThanOrEqualTo(TicketLimits.PriceMax).WithMessage(EventMessages.TicketPriceInvalid).When(input => input.IsPaid);
            RuleFor(input => input.Quantity).InclusiveBetween(0, TicketLimits.QuantityMax).WithMessage(EventMessages.TicketQuantityInvalid);
            RuleFor(input => input.Description).MaximumLength(TicketLimits.DescriptionMaxLength).WithMessage(EventMessages.TicketDescriptionTooLong);
            RuleFor(input => input.SalesStartDate).Must(date => ConversionHelper.ToDateOnlyNull(date, EventLimits.DateFormat) is not null).WithMessage(EventMessages.TicketSalesStartDateInvalid);
            RuleFor(input => input.SalesStartTime).Must(time => ConversionHelper.ToTimeOnlyNull(time, EventLimits.TimeFormat) is not null).WithMessage(EventMessages.TicketSalesStartTimeInvalid);
            RuleFor(input => input.SalesEndDate).Must(date => ConversionHelper.ToDateOnlyNull(date, EventLimits.DateFormat) is not null).WithMessage(EventMessages.TicketSalesEndDateInvalid);
            RuleFor(input => input.SalesEndTime).Must(time => ConversionHelper.ToTimeOnlyNull(time, EventLimits.TimeFormat) is not null).WithMessage(EventMessages.TicketSalesEndTimeInvalid);
            RuleFor(input => input).Must(input => ConversionHelper.ToDateTime($"{input.SalesEndDate} {input.SalesEndTime}", EventLimits.DateTimeFormat) > ConversionHelper.ToDateTime($"{input.SalesStartDate} {input.SalesStartTime}", EventLimits.DateTimeFormat)).WithMessage(EventMessages.TicketSalesEndNotAfterStart).OverridePropertyName(nameof(TicketDTO.SalesEndTime)).When(input => ConversionHelper.ToDateOnlyNull(input.SalesStartDate, EventLimits.DateFormat) is not null && ConversionHelper.ToTimeOnlyNull(input.SalesStartTime, EventLimits.TimeFormat) is not null && ConversionHelper.ToDateOnlyNull(input.SalesEndDate, EventLimits.DateFormat) is not null && ConversionHelper.ToTimeOnlyNull(input.SalesEndTime, EventLimits.TimeFormat) is not null);
            RuleFor(input => input.MinPerOrder).InclusiveBetween(TicketLimits.PerOrderMin, TicketLimits.PerOrderMax).WithMessage(EventMessages.TicketPerOrderInvalid);
            RuleFor(input => input.MaxPerOrder).InclusiveBetween(TicketLimits.PerOrderMin, TicketLimits.PerOrderMax).WithMessage(EventMessages.TicketPerOrderInvalid).GreaterThanOrEqualTo(input => input.MinPerOrder).WithMessage(EventMessages.TicketPerOrderMinAboveMax);
            RuleFor(input => input.MaxPerOrder).LessThanOrEqualTo(input => input.Quantity).WithMessage(EventMessages.TicketPerOrderAboveQuantity).When(input => input.Quantity > 0 && input.MaxPerOrder >= TicketLimits.PerOrderMin && input.MaxPerOrder <= TicketLimits.PerOrderMax && input.MaxPerOrder >= input.MinPerOrder);
        }
    }
}
