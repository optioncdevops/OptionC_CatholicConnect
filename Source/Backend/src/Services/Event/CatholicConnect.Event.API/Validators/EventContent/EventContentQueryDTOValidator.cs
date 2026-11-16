namespace CatholicConnect.Event.API.Validators.EventContent
{
    /// <summary>
    /// FluentValidation validator for EventContentQueryDTO (the speaker, sponsor and photo lists and the existing-users picker): the shared paging, search and sort rules
    /// (PagedQueryDTOValidator) and the event, a positive identifier. Whether the event is of the parish is a business rule of the procedure.
    /// </summary>
    public class EventContentQueryDTOValidator: AbstractValidator<EventContentQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public EventContentQueryDTOValidator()
        {
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.EventId).GreaterThan(0).WithMessage(EventMessages.EventIdRequired);
        }
    }
}
