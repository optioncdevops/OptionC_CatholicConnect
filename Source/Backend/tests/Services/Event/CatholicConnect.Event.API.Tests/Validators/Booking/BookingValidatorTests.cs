namespace CatholicConnect.Event.API.Tests.Validators.Booking
{
    /// <summary>
    /// Tests for the booking validators (decisions P5-7 to P5-12): <see cref="BookingDTOValidator"/>, <see cref="BookingItemDTOValidator"/>,
    /// <see cref="AttendeeBaseDTOValidator"/>, <see cref="AttendeeDTOValidator"/>, <see cref="AttendeeUpdateDTOValidator"/>, <see cref="BookingAttendeesDTOValidator"/>
    /// and <see cref="ParticipantPageQueryDTOValidator"/>: a valid input passes and each failing rule gives its catalog message.
    /// </summary>
    public class BookingValidatorTests
    {
        private static AttendeeDTO Attendee(int ticketId = 1)
        {
            return new AttendeeDTO { FirstName = "Grace", LastName = "Okafor", TicketId = ticketId };
        }

        private static AttendeeUpdateDTO UpdateAttendee(int attendeeId = 1)
        {
            return new AttendeeUpdateDTO { FirstName = "Grace", LastName = "Okafor", AttendeeId = attendeeId };
        }

        private static BookingDTO Valid()
        {
            return new BookingDTO { Items = [new BookingItemDTO { TicketId = 1, Quantity = 2 }], Attendees = [Attendee(), Attendee()] };
        }

        private static string[] Messages<T>(AbstractValidator<T> validator, T input)
        {
            return [.. validator.Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void Booking_Valid_HasNoError()
        {
            Assert.Empty(Messages(new BookingDTOValidator(), Valid()));
        }

        [Fact]
        public void Booking_TwoTicketsWithTheirAttendees_HasNoError()
        {
            var input = new BookingDTO
            {
                Items = [new BookingItemDTO { TicketId = 1, Quantity = 1 }, new BookingItemDTO { TicketId = 2, Quantity = 1 }],
                Attendees = [Attendee(1), Attendee(2)]
            };

            Assert.Empty(Messages(new BookingDTOValidator(), input));
        }

        [Fact]
        public void Booking_NoTicketLine_FailsWithItemsInvalid()
        {
            var input = Valid();
            input.Items = [];

            Assert.Equal([EventMessages.BookingItemsInvalid], Messages(new BookingDTOValidator(), input));
        }

        [Fact]
        public void Booking_MoreThan50TicketLines_FailsWithItemsInvalid()
        {
            var input = Valid();
            input.Items = [.. Enumerable.Range(1, BookingLimits.ItemsMax + 1).Select(ticket => new BookingItemDTO { TicketId = ticket, Quantity = 1 })];

            Assert.Contains(EventMessages.BookingItemsInvalid, Messages(new BookingDTOValidator(), input));
        }

        [Fact]
        public void Booking_Exactly50TicketLines_HasNoItemsError()
        {
            var input = Valid();
            input.Items = [.. Enumerable.Range(1, BookingLimits.ItemsMax).Select(ticket => new BookingItemDTO { TicketId = ticket, Quantity = 1 })];

            Assert.DoesNotContain(EventMessages.BookingItemsInvalid, Messages(new BookingDTOValidator(), input));
        }

        [Fact]
        public void Booking_SameTicketTwice_FailsWithTicketInvalid()
        {
            var input = Valid();
            input.Items = [new BookingItemDTO { TicketId = 1, Quantity = 1 }, new BookingItemDTO { TicketId = 1, Quantity = 1 }];

            Assert.Equal([EventMessages.BookingTicketInvalid], Messages(new BookingDTOValidator(), input));
        }

        [Fact]
        public void Booking_NoAttendee_FailsWithAttendeesInvalid()
        {
            var input = Valid();
            input.Attendees = [];

            Assert.Equal([EventMessages.BookingAttendeesInvalid], Messages(new BookingDTOValidator(), input));
        }

        [Fact]
        public void Booking_MoreThan100Attendees_FailsWithAttendeesInvalid()
        {
            var input = Valid();
            input.Attendees = [.. Enumerable.Range(0, BookingLimits.AttendeesMax + 1).Select(_ => Attendee())];

            Assert.Equal([EventMessages.BookingAttendeesInvalid], Messages(new BookingDTOValidator(), input));
        }

        [Fact]
        public void Booking_ItemWithoutATicket_FailsWithTicketInvalid()
        {
            var input = Valid();
            input.Items = [new BookingItemDTO { TicketId = 0, Quantity = 1 }];

            Assert.Equal([EventMessages.BookingTicketInvalid], Messages(new BookingDTOValidator(), input));
        }

        [Fact]
        public void Booking_AttendeeWithoutAName_FailsWithFirstNameInvalid()
        {
            var input = Valid();
            input.Attendees[0].FirstName = " ";

            Assert.Equal([EventMessages.AttendeeFirstNameInvalid], Messages(new BookingDTOValidator(), input));
        }

        [Theory]
        [InlineData(1, true)]
        [InlineData(100, true)]
        [InlineData(0, false)]
        [InlineData(-1, false)]
        [InlineData(101, false)]
        public void Item_Quantity_MustBeBetween1And100(int quantity, bool valid)
        {
            string[] messages = Messages(new BookingItemDTOValidator(), new BookingItemDTO { TicketId = 1, Quantity = quantity });

            Assert.Equal(valid, messages.Length == 0);
            Assert.All(messages, message => Assert.Equal(EventMessages.BookingQuantityInvalid, message));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-5)]
        public void Item_TicketNotPositive_FailsWithTicketInvalid(int ticketId)
        {
            Assert.Equal([EventMessages.BookingTicketInvalid], Messages(new BookingItemDTOValidator(), new BookingItemDTO { TicketId = ticketId, Quantity = 1 }));
        }

        [Fact]
        public void AttendeeBase_Valid_HasNoError()
        {
            Assert.Empty(Messages(new AttendeeBaseDTOValidator(), new AttendeeBaseDTO { FirstName = "Grace", LastName = "Okafor" }));
        }

        [Fact]
        public void AttendeeBase_EmailAndAnswers_HasNoError()
        {
            var input = new AttendeeBaseDTO
            {
                FirstName = "Grace",
                LastName = "Okafor",
                Email = "grace@example.org",
                Answers = [new AttendeeAnswerDTO { QuestionId = 1, Answer = "Vegetarian" }, new AttendeeAnswerDTO { QuestionId = 2, Answer = "1990-05-17" }]
            };

            Assert.Empty(Messages(new AttendeeBaseDTOValidator(), input));
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void AttendeeBase_FirstNameMissing_FailsWithFirstNameInvalid(string name)
        {
            Assert.Equal([EventMessages.AttendeeFirstNameInvalid], Messages(new AttendeeBaseDTOValidator(), new AttendeeBaseDTO { FirstName = name, LastName = "Okafor" }));
        }

        [Theory]
        [InlineData("R2D2")]
        [InlineData("<b>x</b>")]
        [InlineData("Bob;DROP TABLE")]
        public void AttendeeBase_NameWithAnOtherCharacter_FailsWithNameInvalid(string name)
        {
            Assert.Equal([EventMessages.AttendeeNameInvalid], Messages(new AttendeeBaseDTOValidator(), new AttendeeBaseDTO { FirstName = name, LastName = "Okafor" }));
            Assert.Equal([EventMessages.AttendeeNameInvalid], Messages(new AttendeeBaseDTOValidator(), new AttendeeBaseDTO { FirstName = "Ada", LastName = name }));
        }

        [Theory]
        [InlineData("Mary-Jane")]
        [InlineData("O'Brien")]
        [InlineData("St. John")]
        [InlineData("José")]
        public void AttendeeBase_NameWithLettersSpacesApostropheHyphenPeriod_HasNoError(string name)
        {
            Assert.Empty(Messages(new AttendeeBaseDTOValidator(), new AttendeeBaseDTO { FirstName = name, LastName = name }));
        }

        [Fact]
        public void AttendeeBase_FirstNameOf51_FailsWithFirstNameInvalid()
        {
            string name = new('f', BookingLimits.NameMaxLength + 1);

            Assert.Equal([EventMessages.AttendeeFirstNameInvalid], Messages(new AttendeeBaseDTOValidator(), new AttendeeBaseDTO { FirstName = name, LastName = "Okafor" }));
        }

        [Fact]
        public void AttendeeBase_FirstNameOf50_HasNoError()
        {
            string name = new('f', BookingLimits.NameMaxLength);

            Assert.Empty(Messages(new AttendeeBaseDTOValidator(), new AttendeeBaseDTO { FirstName = name, LastName = "Okafor" }));
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void AttendeeBase_LastNameMissing_FailsWithLastNameInvalid(string name)
        {
            Assert.Equal([EventMessages.AttendeeLastNameInvalid], Messages(new AttendeeBaseDTOValidator(), new AttendeeBaseDTO { FirstName = "Grace", LastName = name }));
        }

        [Fact]
        public void AttendeeBase_LastNameOf51_FailsWithLastNameInvalid()
        {
            string name = new('l', BookingLimits.NameMaxLength + 1);

            Assert.Equal([EventMessages.AttendeeLastNameInvalid], Messages(new AttendeeBaseDTOValidator(), new AttendeeBaseDTO { FirstName = "Grace", LastName = name }));
        }

        [Theory]
        [InlineData("not-an-email")]
        [InlineData("grace@")]
        [InlineData("grace@example")]
        public void AttendeeBase_EmailMalformed_FailsWithEmailInvalid(string email)
        {
            Assert.Equal([EventMessages.AttendeeEmailInvalid], Messages(new AttendeeBaseDTOValidator(), new AttendeeBaseDTO { FirstName = "Grace", LastName = "Okafor", Email = email }));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void AttendeeBase_EmailBlank_HasNoError(string? email)
        {
            Assert.Empty(Messages(new AttendeeBaseDTOValidator(), new AttendeeBaseDTO { FirstName = "Grace", LastName = "Okafor", Email = email }));
        }

        [Fact]
        public void AttendeeBase_EmailOver255_FailsWithEmailInvalid()
        {
            string email = $"{new string('a', BookingLimits.EmailMaxLength)}@example.org";

            Assert.Contains(EventMessages.AttendeeEmailInvalid, Messages(new AttendeeBaseDTOValidator(), new AttendeeBaseDTO { FirstName = "Grace", LastName = "Okafor", Email = email }));
        }

        [Fact]
        public void AttendeeBase_MoreThan30Answers_FailsWithAnswersInvalid()
        {
            var answers = Enumerable.Range(1, BookingLimits.AnswersMax + 1).Select(question => new AttendeeAnswerDTO { QuestionId = question, Answer = "x" }).ToList();

            Assert.Equal([EventMessages.AttendeeAnswersInvalid], Messages(new AttendeeBaseDTOValidator(), new AttendeeBaseDTO { FirstName = "Grace", LastName = "Okafor", Answers = answers }));
        }

        [Fact]
        public void AttendeeBase_AnswerWithoutAQuestion_FailsWithAnswersInvalid()
        {
            var answers = new List<AttendeeAnswerDTO> { new() { QuestionId = 0, Answer = "x" } };

            Assert.Equal([EventMessages.AttendeeAnswersInvalid], Messages(new AttendeeBaseDTOValidator(), new AttendeeBaseDTO { FirstName = "Grace", LastName = "Okafor", Answers = answers }));
        }

        [Fact]
        public void AttendeeBase_SameQuestionAnsweredTwice_FailsWithAnswersInvalid()
        {
            var answers = new List<AttendeeAnswerDTO> { new() { QuestionId = 4, Answer = "x" }, new() { QuestionId = 4, Answer = "y" } };

            Assert.Equal([EventMessages.AttendeeAnswersInvalid], Messages(new AttendeeBaseDTOValidator(), new AttendeeBaseDTO { FirstName = "Grace", LastName = "Okafor", Answers = answers }));
        }

        [Fact]
        public void AttendeeBase_AnswerOf1001_FailsWithAnswerTooLong()
        {
            var answers = new List<AttendeeAnswerDTO> { new() { QuestionId = 4, Answer = new string('a', BookingLimits.AnswerMaxLength + 1) } };

            Assert.Equal([EventMessages.AttendeeAnswerTooLong], Messages(new AttendeeBaseDTOValidator(), new AttendeeBaseDTO { FirstName = "Grace", LastName = "Okafor", Answers = answers }));
        }

        [Fact]
        public void AttendeeBase_AnswerOf1000_HasNoError()
        {
            var answers = new List<AttendeeAnswerDTO> { new() { QuestionId = 4, Answer = new string('a', BookingLimits.AnswerMaxLength) } };

            Assert.Empty(Messages(new AttendeeBaseDTOValidator(), new AttendeeBaseDTO { FirstName = "Grace", LastName = "Okafor", Answers = answers }));
        }

        [Fact]
        public void Attendee_Valid_HasNoError()
        {
            Assert.Empty(Messages(new AttendeeDTOValidator(), Attendee()));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-2)]
        public void Attendee_TicketNotPositive_FailsWithReferenceInvalid(int ticketId)
        {
            Assert.Equal([EventMessages.AttendeeReferenceInvalid], Messages(new AttendeeDTOValidator(), Attendee(ticketId)));
        }

        [Fact]
        public void Attendee_BaseRulesApply_FailsWithFirstNameInvalid()
        {
            var input = Attendee();
            input.FirstName = string.Empty;

            Assert.Equal([EventMessages.AttendeeFirstNameInvalid], Messages(new AttendeeDTOValidator(), input));
        }

        [Fact]
        public void AttendeeUpdate_Valid_HasNoError()
        {
            Assert.Empty(Messages(new AttendeeUpdateDTOValidator(), UpdateAttendee()));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-2)]
        public void AttendeeUpdate_AttendeeNotPositive_FailsWithReferenceInvalid(int attendeeId)
        {
            Assert.Equal([EventMessages.AttendeeReferenceInvalid], Messages(new AttendeeUpdateDTOValidator(), UpdateAttendee(attendeeId)));
        }

        [Fact]
        public void AttendeeUpdate_BaseRulesApply_FailsWithLastNameInvalid()
        {
            var input = UpdateAttendee();
            input.LastName = string.Empty;

            Assert.Equal([EventMessages.AttendeeLastNameInvalid], Messages(new AttendeeUpdateDTOValidator(), input));
        }

        [Fact]
        public void BookingAttendees_Valid_HasNoError()
        {
            Assert.Empty(Messages(new BookingAttendeesDTOValidator(), new BookingAttendeesDTO { Attendees = [UpdateAttendee(1), UpdateAttendee(2)] }));
        }

        [Fact]
        public void BookingAttendees_None_FailsWithAttendeesInvalid()
        {
            Assert.Equal([EventMessages.BookingAttendeesInvalid], Messages(new BookingAttendeesDTOValidator(), new BookingAttendeesDTO()));
        }

        [Fact]
        public void BookingAttendees_MoreThan100_FailsWithAttendeesInvalid()
        {
            var input = new BookingAttendeesDTO { Attendees = [.. Enumerable.Range(1, BookingLimits.AttendeesMax + 1).Select(id => UpdateAttendee(id))] };

            Assert.Equal([EventMessages.BookingAttendeesInvalid], Messages(new BookingAttendeesDTOValidator(), input));
        }

        [Fact]
        public void BookingAttendees_SameAttendeeTwice_FailsWithReferenceInvalid()
        {
            Assert.Equal([EventMessages.AttendeeReferenceInvalid], Messages(new BookingAttendeesDTOValidator(), new BookingAttendeesDTO { Attendees = [UpdateAttendee(3), UpdateAttendee(3)] }));
        }

        [Fact]
        public void BookingAttendees_AttendeeRulesApply_FailsWithFirstNameInvalid()
        {
            var attendee = UpdateAttendee();
            attendee.FirstName = string.Empty;

            Assert.Equal([EventMessages.AttendeeFirstNameInvalid], Messages(new BookingAttendeesDTOValidator(), new BookingAttendeesDTO { Attendees = [attendee] }));
        }

        [Fact]
        public void PageQuery_Default_IsValid()
        {
            Assert.Empty(Messages(new ParticipantPageQueryDTOValidator(), new ParticipantPageQueryDTO()));
        }

        [Fact]
        public void PageQuery_PageNumberZero_Fails()
        {
            Assert.NotEmpty(Messages(new ParticipantPageQueryDTOValidator(), new ParticipantPageQueryDTO { PageNumber = 0 }));
        }

        [Fact]
        public void PageQuery_PageSizeZero_Fails()
        {
            Assert.NotEmpty(Messages(new ParticipantPageQueryDTOValidator(), new ParticipantPageQueryDTO { PageSize = 0 }));
        }

        [Fact]
        public void PageQuery_PageSizeOver100_Fails()
        {
            Assert.NotEmpty(Messages(new ParticipantPageQueryDTOValidator(), new ParticipantPageQueryDTO { PageSize = 101 }));
        }

        [Fact]
        public void PageQuery_SortWithSymbols_Fails()
        {
            Assert.NotEmpty(Messages(new ParticipantPageQueryDTOValidator(), new ParticipantPageQueryDTO { SortBy = "name;drop" }));
        }

        private static CardPaymentDTO Card(string number = "4111111111111111", int type = 4)
        {
            return new CardPaymentDTO { CardType = type, CardNumber = number, ExpirationMonth = 12, ExpirationYear = 2099, Cvv = "123", HolderFirstName = "Ann", HolderLastName = "O'Neil-Lee" };
        }

        [Theory]
        [InlineData("4111111111111111", 4)]
        [InlineData("378282246310005", 1)]
        [InlineData("5555555555554444", 3)]
        [InlineData("2223003122003222", 3)]
        [InlineData("6011111111111117", 2)]
        public void CardPayment_ValidCards_HaveNoError(string number, int type)
        {
            Assert.Empty(Messages(new CardPaymentDTOValidator(), Card(number, type)));
        }

        [Theory]
        [InlineData("", EventMessages.CardNumberInvalid)]
        [InlineData("4111 1111 1111 1111", EventMessages.CardNumberInvalid)]
        [InlineData("411111111111111", EventMessages.CardNumberInvalid)]
        [InlineData("4111111111111112", EventMessages.CardNumberInvalid)]
        [InlineData("5555555555554444", EventMessages.CardNumberTypeMismatch)]
        public void CardPayment_BadNumber_FailsWithOneMessage(string number, string message)
        {
            Assert.Equal([message], Messages(new CardPaymentDTOValidator(), Card(number)));
        }

        [Fact]
        public void CardPayment_AmexNeedsFifteenDigits()
        {
            Assert.Equal([EventMessages.CardNumberInvalid], Messages(new CardPaymentDTOValidator(), Card("4111111111111111", 1)));
        }

        [Fact]
        public void CardPayment_UnknownCardType_Fails()
        {
            Assert.Contains(EventMessages.CardTypeInvalid, Messages(new CardPaymentDTOValidator(), Card(type: 9)));
        }

        [Theory]
        [InlineData(0, 2099)]
        [InlineData(13, 2099)]
        [InlineData(12, 2100)]
        public void CardPayment_BadExpiry_FailsWithTheExpiryMessage(int month, int year)
        {
            var input = Card();
            input.ExpirationMonth = month;
            input.ExpirationYear = year;

            Assert.Contains(EventMessages.CardExpiryInvalid, Messages(new CardPaymentDTOValidator(), input));
        }

        [Fact]
        public void CardPayment_PastMonth_IsExpired()
        {
            var input = Card();
            input.ExpirationMonth = DateTime.UtcNow.Month;
            input.ExpirationYear = DateTime.UtcNow.Year - 1;

            Assert.Equal([EventMessages.CardExpired], Messages(new CardPaymentDTOValidator(), input));
        }

        [Fact]
        public void CardPayment_CurrentMonth_IsStillValid()
        {
            var input = Card();
            input.ExpirationMonth = DateTime.UtcNow.Month;
            input.ExpirationYear = DateTime.UtcNow.Year;

            Assert.Empty(Messages(new CardPaymentDTOValidator(), input));
        }

        [Theory]
        [InlineData("")]
        [InlineData("12")]
        [InlineData("12345")]
        [InlineData("12a")]
        public void CardPayment_BadCvv_Fails(string cvv)
        {
            var input = Card();
            input.Cvv = cvv;

            Assert.Contains(EventMessages.CardCvvInvalid, Messages(new CardPaymentDTOValidator(), input));
        }

        [Fact]
        public void CardPayment_FourDigitCvv_IsValid()
        {
            var input = Card();
            input.Cvv = "1234";

            Assert.Empty(Messages(new CardPaymentDTOValidator(), input));
        }

        [Fact]
        public void CardPayment_HolderNames_AreRequiredLettersAndAtMost32()
        {
            var input = Card();
            input.HolderFirstName = string.Empty;
            input.HolderLastName = new string('a', PaymentLimits.HolderNameMaxLength + 1);
            string[] missing = Messages(new CardPaymentDTOValidator(), input);
            input.HolderFirstName = "Ann1";
            input.HolderLastName = "Lee";
            string[] digits = Messages(new CardPaymentDTOValidator(), input);

            Assert.Contains(EventMessages.CardHolderFirstNameRequired, missing);
            Assert.Contains(EventMessages.CardHolderNameInvalid, missing);
            Assert.Equal([EventMessages.CardHolderNameInvalid], digits);
        }
    }
}
