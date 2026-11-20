namespace CatholicConnect.Event.API.Validators.Booking
{
    /// <summary>
    /// FluentValidation validator for BookingDTO in the Event microservice: 1 to 50 ticket lines, each ticket once, and 1 to 100 attendees, each valid. The sale
    /// rules that need data (on sale, sold out, the tickets per order, one attendee per ticket, the required answers) are the procedure's (decisions P5-7 to P5-10).
    /// </summary>
    public class BookingDTOValidator: AbstractValidator<BookingDTO>
    {
        /// <summary>
        /// Builds the rules of a new booking.
        /// </summary>
        public BookingDTOValidator()
        {
            RuleFor(input => input.Items).Must(items => items.Count is >= 1 and <= BookingLimits.ItemsMax).WithMessage(EventMessages.BookingItemsInvalid).Must(items => items.Select(item => item.TicketId).Distinct().Count() == items.Count).WithMessage(EventMessages.BookingTicketInvalid);
            RuleForEach(input => input.Items).SetValidator(new BookingItemDTOValidator());
            RuleFor(input => input.Attendees).Must(attendees => attendees.Count is >= 1 and <= BookingLimits.AttendeesMax).WithMessage(EventMessages.BookingAttendeesInvalid);
            RuleForEach(input => input.Attendees).SetValidator(new AttendeeDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for BookingItemDTO: a ticket and a quantity of 1 to 100.
    /// </summary>
    public class BookingItemDTOValidator: AbstractValidator<BookingItemDTO>
    {
        /// <summary>
        /// Builds the rules of a ticket line.
        /// </summary>
        public BookingItemDTOValidator()
        {
            RuleFor(input => input.TicketId).GreaterThan(0).WithMessage(EventMessages.BookingTicketInvalid);
            RuleFor(input => input.Quantity).InclusiveBetween(BookingLimits.QuantityMin, BookingLimits.QuantityMax).WithMessage(EventMessages.BookingQuantityInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for AttendeeBaseDTO: the shared rules of a new and an edited attendee (names, e-mail, answers).
    /// </summary>
    public class AttendeeBaseDTOValidator: AbstractValidator<AttendeeBaseDTO>
    {
        /// <summary>
        /// Builds the rules shared by every attendee input.
        /// </summary>
        public AttendeeBaseDTOValidator()
        {
            RuleFor(input => input.FirstName).Must(name => name.Trim().Length is > 0 and <= BookingLimits.NameMaxLength).WithMessage(EventMessages.AttendeeFirstNameInvalid);
            RuleFor(input => input.LastName).Must(name => name.Trim().Length is > 0 and <= BookingLimits.NameMaxLength).WithMessage(EventMessages.AttendeeLastNameInvalid);
            RuleFor(input => input.FirstName).Matches(BookingLimits.NamePattern).WithMessage(EventMessages.AttendeeNameInvalid).When(input => !string.IsNullOrWhiteSpace(input.FirstName));
            RuleFor(input => input.LastName).Matches(BookingLimits.NamePattern).WithMessage(EventMessages.AttendeeNameInvalid).When(input => !string.IsNullOrWhiteSpace(input.LastName));
            RuleFor(input => input.Email).Must(email => email is not null && email.Trim().Length <= BookingLimits.EmailMaxLength).WithMessage(EventMessages.AttendeeEmailInvalid).Matches(InvitationLimits.EmailPattern).WithMessage(EventMessages.AttendeeEmailInvalid).When(input => !string.IsNullOrWhiteSpace(input.Email));
            RuleFor(input => input.Answers).Must(answers => answers.Count <= BookingLimits.AnswersMax && answers.All(answer => answer.QuestionId > 0) && answers.Select(answer => answer.QuestionId).Distinct().Count() == answers.Count).WithMessage(EventMessages.AttendeeAnswersInvalid);
            RuleForEach(input => input.Answers).Must(answer => answer.Answer.Length <= BookingLimits.AnswerMaxLength).WithMessage(EventMessages.AttendeeAnswerTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for AttendeeDTO: the base rules and the ticket.
    /// </summary>
    public class AttendeeDTOValidator: AbstractValidator<AttendeeDTO>
    {
        /// <summary>
        /// Builds the rules of an attendee of a new booking.
        /// </summary>
        public AttendeeDTOValidator()
        {
            Include(new AttendeeBaseDTOValidator());
            RuleFor(input => input.TicketId).GreaterThan(0).WithMessage(EventMessages.AttendeeReferenceInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for AttendeeUpdateDTO: the base rules and the attendee.
    /// </summary>
    public class AttendeeUpdateDTOValidator: AbstractValidator<AttendeeUpdateDTO>
    {
        /// <summary>
        /// Builds the rules of an edited attendee.
        /// </summary>
        public AttendeeUpdateDTOValidator()
        {
            Include(new AttendeeBaseDTOValidator());
            RuleFor(input => input.AttendeeId).GreaterThan(0).WithMessage(EventMessages.AttendeeReferenceInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for BookingAttendeesDTO (edit my details): 1 to 100 attendees, each named once and valid.
    /// </summary>
    public class BookingAttendeesDTOValidator: AbstractValidator<BookingAttendeesDTO>
    {
        /// <summary>
        /// Builds the rules of edit my details.
        /// </summary>
        public BookingAttendeesDTOValidator()
        {
            RuleFor(input => input.Attendees).Must(attendees => attendees.Count is >= 1 and <= BookingLimits.AttendeesMax).WithMessage(EventMessages.BookingAttendeesInvalid).Must(attendees => attendees.Select(attendee => attendee.AttendeeId).Distinct().Count() == attendees.Count).WithMessage(EventMessages.AttendeeReferenceInvalid);
            RuleForEach(input => input.Attendees).SetValidator(new AttendeeUpdateDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for ParticipantPageQueryDTO: the shared paging rules (PagedQueryDTOValidator).
    /// </summary>
    public class ParticipantPageQueryDTOValidator: AbstractValidator<ParticipantPageQueryDTO>
    {
        /// <summary>
        /// Builds the paging rules.
        /// </summary>
        public ParticipantPageQueryDTOValidator()
        {
            Include(new PagedQueryDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for PaymentReturnDTO: the payment, the provider's reference and text within their column sizes, and an amount that is not negative. Whether the
    /// payment is the participant's and still started, and whether the amount is the stored one, are the procedure's rules.
    /// </summary>
    public class PaymentReturnDTOValidator: AbstractValidator<PaymentReturnDTO>
    {
        /// <summary>
        /// Builds the rules of a payment return.
        /// </summary>
        public PaymentReturnDTOValidator()
        {
            RuleFor(input => input.PaymentId).GreaterThan(0).WithMessage(EventMessages.PaymentIdInvalid);
            RuleFor(input => input.ProviderReference).MaximumLength(PaymentLimits.ReferenceMaxLength).WithMessage(EventMessages.PaymentReferenceTooLong);
            RuleFor(input => input.ResultDetails).MaximumLength(PaymentLimits.DetailsMaxLength).WithMessage(EventMessages.PaymentDetailsTooLong);
            RuleFor(input => input.Amount).GreaterThanOrEqualTo(0).WithMessage(EventMessages.PaymentAmountInvalid).When(input => input.Amount.HasValue);
        }
    }
}
