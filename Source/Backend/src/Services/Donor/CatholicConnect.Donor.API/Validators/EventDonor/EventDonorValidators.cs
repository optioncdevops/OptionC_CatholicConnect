namespace CatholicConnect.Donor.API.Validators.EventDonor
{
    /// <summary>
    /// FluentValidation validator for EventDonorQueryDTO (the donor event cards): the paging rules and a shown status of 1 to 3 when given
    /// (Suspended is never listed).
    /// </summary>
    public class EventDonorQueryDTOValidator: AbstractValidator<EventDonorQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the donor event list query.
        /// </summary>
        public EventDonorQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.StatusId).InclusiveBetween(EventDonorLimits.StatusFilterMin, EventDonorLimits.StatusFilterMax).WithMessage(DonorMessages.StatusInvalid).When(input => input.StatusId.HasValue);
        }
    }

    /// <summary>
    /// FluentValidation validator for EventDonorKeyDTO: a positive event id. That the caller may see the event is checked by the procedure.
    /// </summary>
    public class EventDonorKeyDTOValidator: AbstractValidator<EventDonorKeyDTO>
    {
        /// <summary>
        /// Declares the rule of an event details read.
        /// </summary>
        public EventDonorKeyDTOValidator()
        {
            RuleFor(input => input.EventId).GreaterThan(0).WithMessage(DonorMessages.EventSelectRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for EventDonorImageDTO: a positive event id and image id. That the image is one of an event the caller may see
    /// is checked by the procedure.
    /// </summary>
    public class EventDonorImageDTOValidator: AbstractValidator<EventDonorImageDTO>
    {
        /// <summary>
        /// Declares the rules of an event image read.
        /// </summary>
        public EventDonorImageDTOValidator()
        {
            RuleFor(input => input.EventId).GreaterThan(0).WithMessage(DonorMessages.EventSelectRequired);
            RuleFor(input => input.ImageId).GreaterThan(0).WithMessage(DonorMessages.EventImageSelectRequired);
        }
    }
}
