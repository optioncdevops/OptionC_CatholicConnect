namespace CatholicConnect.Donor.API.Validators.EventTree
{
    /// <summary>
    /// FluentValidation validator for EventTreeKeyDTO: a positive event id. That the caller may see the event is checked by the procedure.
    /// </summary>
    public class EventTreeKeyDTOValidator: AbstractValidator<EventTreeKeyDTO>
    {
        /// <summary>
        /// Declares the rule of a tree read.
        /// </summary>
        public EventTreeKeyDTOValidator()
        {
            RuleFor(input => input.EventId).GreaterThan(0).WithMessage(DonorMessages.EventSelectRequired);
        }
    }
}
