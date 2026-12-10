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
    /// FluentValidation validator for CardPaymentDTO, the same card rules as the Donor service: the name on the card (letters, spaces, apostrophes and hyphens, at most 32), a
    /// card type from 1 to 4, a card number of digits only with the length (15 for American Express, otherwise 16) and the prefix of its type and a valid Luhn check digit, an
    /// expiry month from 1 to 12 and a year up to 2099 that is not before the current month, and a security code of 3 or 4 digits. Whether the booking is the participant's and
    /// waits for payment is the procedure's rule; the card itself is checked again by the provider.
    /// </summary>
    public class CardPaymentDTOValidator: AbstractValidator<CardPaymentDTO>
    {
        /// <summary>The characters a name on the card may have: letters, spaces, apostrophes and hyphens.</summary>
        public const string HolderNamePattern = @"^[\p{L}' \-]+$";

        /// <summary>
        /// Builds the rules of a card payment.
        /// </summary>
        public CardPaymentDTOValidator()
        {
            RuleFor(input => input.HolderFirstName).NotEmpty().WithMessage(EventMessages.CardHolderFirstNameRequired).MaximumLength(PaymentLimits.HolderNameMaxLength).WithMessage(EventMessages.CardHolderNameInvalid).Matches(HolderNamePattern).WithMessage(EventMessages.CardHolderNameInvalid);
            RuleFor(input => input.HolderLastName).NotEmpty().WithMessage(EventMessages.CardHolderLastNameRequired).MaximumLength(PaymentLimits.HolderNameMaxLength).WithMessage(EventMessages.CardHolderNameInvalid).Matches(HolderNamePattern).WithMessage(EventMessages.CardHolderNameInvalid);
            RuleFor(input => input.CardType).InclusiveBetween(PaymentLimits.CardTypeAmex, PaymentLimits.CardTypeVisa).WithMessage(EventMessages.CardTypeInvalid);
            RuleFor(input => input.CardNumber).Cascade(CascadeMode.Stop).NotEmpty().WithMessage(EventMessages.CardNumberInvalid).Must(number => number.All(char.IsAsciiDigit)).WithMessage(EventMessages.CardNumberInvalid).Must((input, number) => number.Length == (input.CardType == PaymentLimits.CardTypeAmex ? PaymentLimits.CardNumberAmexLength : PaymentLimits.CardNumberLength)).WithMessage(EventMessages.CardNumberInvalid).Must((input, number) => input.CardType switch
            {
                PaymentLimits.CardTypeAmex => number.StartsWith("34", StringComparison.Ordinal) || number.StartsWith("37", StringComparison.Ordinal),
                PaymentLimits.CardTypeVisa => number.StartsWith('4'),
                PaymentLimits.CardTypeMasterCard => int.Parse(number[..2], CultureInfo.InvariantCulture) is >= 51 and <= 55 || int.Parse(number[..4], CultureInfo.InvariantCulture) is >= 2221 and <= 2720,
                PaymentLimits.CardTypeDiscover => number.StartsWith("6011", StringComparison.Ordinal) || number.StartsWith("65", StringComparison.Ordinal) || int.Parse(number[..3], CultureInfo.InvariantCulture) is >= 644 and <= 649,
                _ => false
            }).WithMessage(EventMessages.CardNumberTypeMismatch).Must(number => number.Reverse().Select((digit, index) => index % 2 == 1 ? ((digit - '0') * 2 > 9 ? ((digit - '0') * 2) - 9 : (digit - '0') * 2) : digit - '0').Sum() % 10 == 0).WithMessage(EventMessages.CardNumberInvalid);
            RuleFor(input => input.ExpirationMonth).InclusiveBetween(PaymentLimits.MonthMin, PaymentLimits.MonthMax).WithMessage(EventMessages.CardExpiryInvalid);
            RuleFor(input => input.ExpirationYear).LessThanOrEqualTo(PaymentLimits.ExpirationYearMax).WithMessage(EventMessages.CardExpiryInvalid);
            RuleFor(input => input).Must(input => (input.ExpirationYear * PaymentLimits.MonthMax) + input.ExpirationMonth >= (DateTime.UtcNow.Year * PaymentLimits.MonthMax) + DateTime.UtcNow.Month).WithMessage(EventMessages.CardExpired).OverridePropertyName(nameof(CardPaymentDTO.ExpirationYear)).When(input => input.ExpirationYear <= PaymentLimits.ExpirationYearMax && input.ExpirationMonth is >= PaymentLimits.MonthMin and <= PaymentLimits.MonthMax);
            RuleFor(input => input.Cvv).NotEmpty().WithMessage(EventMessages.CardCvvInvalid).Length(PaymentLimits.CvvMinLength, PaymentLimits.CvvMaxLength).WithMessage(EventMessages.CardCvvInvalid).Must(cvv => cvv.All(char.IsAsciiDigit)).WithMessage(EventMessages.CardCvvInvalid);
        }
    }
}
