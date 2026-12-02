namespace CatholicConnect.Event.API.Tests.Validators.Event
{
    /// <summary>
    /// Tests for the event validators: a valid request passes and each failing rule gives its catalog message.
    /// </summary>
    public class EventValidatorTests
    {
        private static EventDTO Valid()
        {
            return new EventDTO
            {
                Name = "Parish Fair",
                Description = "A fair.",
                ModeOfEvent = 0,
                NumberOfParticipants = 100,
                StartDate = "2099-05-01",
                StartTime = "10:00",
                EndDate = "2099-05-01",
                EndTime = "14:30",
                TimeZoneId = "Eastern Standard Time",
                LocationId = 1,
                CategoryId = 2,
                StatusId = 4,
                CoordinatorUserId = 9
            };
        }

        private static string[] Messages(EventDTO input)
        {
            return [.. new EventDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void Dto_ValidEvent_IsValid()
        {
            Assert.True(new EventDTOValidator().Validate(Valid()).IsValid);
        }

        [Fact]
        public void Dto_FullEventWithOptionalValues_IsValid()
        {
            var input = Valid();
            input.EventTypeId = 3;
            input.Tags = "fair, parish";
            input.IsFundRaising = true;
            input.TargetAmount = 1234.5m;
            input.ModeOfEvent = 1;
            input.MeetingLink = "https://meet.example.org/room";
            input.NumberOfParticipants = 99999;

            Assert.True(new EventDTOValidator().Validate(input).IsValid);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void Dto_BlankName_FailsWithNameRequired(string name)
        {
            var input = Valid();
            input.Name = name;

            Assert.Equal([EventMessages.EventNameRequired], Messages(input));
        }

        [Fact]
        public void Dto_NameOf51Characters_FailsWithNameTooLong()
        {
            var input = Valid();
            input.Name = new string('a', 51);

            Assert.Equal([EventMessages.EventNameTooLong], Messages(input));
        }

        [Fact]
        public void Dto_NameOf50Characters_IsValid()
        {
            var input = Valid();
            input.Name = new string('a', 50);

            Assert.True(new EventDTOValidator().Validate(input).IsValid);
        }

        [Theory]
        [InlineData("<script>")]
        [InlineData("a > b")]
        public void Dto_NameWithMarkupCharacters_FailsWithNameInvalid(string name)
        {
            var input = Valid();
            input.Name = name;

            Assert.Equal([EventMessages.EventNameInvalid], Messages(input));
        }

        [Fact]
        public void Dto_BlankDescription_FailsWithDescriptionRequired()
        {
            var input = Valid();
            input.Description = " ";

            Assert.Equal([EventMessages.EventDescriptionRequired], Messages(input));
        }

        [Fact]
        public void Dto_DescriptionOf501Characters_FailsWithDescriptionTooLong()
        {
            var input = Valid();
            input.Description = new string('d', 501);

            Assert.Equal([EventMessages.EventDescriptionTooLong], Messages(input));
        }

        [Theory]
        [InlineData(-1)]
        [InlineData(2)]
        public void Dto_ModeOutOfRange_FailsWithModeInvalid(int mode)
        {
            var input = Valid();
            input.ModeOfEvent = mode;

            Assert.Equal([EventMessages.EventModeInvalid], Messages(input));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(100000)]
        public void Dto_ParticipantsOutOfRange_FailsWithParticipantsInvalid(int number)
        {
            var input = Valid();
            input.NumberOfParticipants = number;

            Assert.Equal([EventMessages.EventParticipantsInvalid], Messages(input));
        }

        [Fact]
        public void Dto_TagsOf201Characters_FailsWithTagsTooLong()
        {
            var input = Valid();
            input.Tags = new string('t', 201);

            Assert.Equal([EventMessages.EventTagsTooLong], Messages(input));
        }

        [Theory]
        [InlineData("")]
        [InlineData("01/05/2099")]
        [InlineData("2099-13-01")]
        [InlineData("2099-02-30")]
        public void Dto_BadStartDate_FailsWithStartDateInvalid(string date)
        {
            var input = Valid();
            input.StartDate = date;

            Assert.Equal([EventMessages.EventStartDateInvalid], Messages(input));
        }

        [Theory]
        [InlineData("")]
        [InlineData("25:00")]
        [InlineData("10:60")]
        [InlineData("10 AM")]
        public void Dto_BadStartTime_FailsWithStartTimeInvalid(string time)
        {
            var input = Valid();
            input.StartTime = time;

            Assert.Equal([EventMessages.EventStartTimeInvalid], Messages(input));
        }

        [Fact]
        public void Dto_BadEndDate_FailsWithEndDateInvalid()
        {
            var input = Valid();
            input.EndDate = "tomorrow";

            Assert.Equal([EventMessages.EventEndDateInvalid], Messages(input));
        }

        [Fact]
        public void Dto_BadEndTime_FailsWithEndTimeInvalid()
        {
            var input = Valid();
            input.EndTime = "noon";

            Assert.Equal([EventMessages.EventEndTimeInvalid], Messages(input));
        }

        [Theory]
        [InlineData("2099-05-01", "10:00")]
        [InlineData("2099-05-01", "09:00")]
        [InlineData("2099-04-30", "23:00")]
        public void Dto_EndNotAfterStart_FailsWithEndNotAfterStart(string endDate, string endTime)
        {
            var input = Valid();
            input.EndDate = endDate;
            input.EndTime = endTime;

            Assert.Equal([EventMessages.EventEndNotAfterStart], Messages(input));
        }

        [Fact]
        public void Dto_EndOnALaterDayWithAnEarlierTime_IsValid()
        {
            var input = Valid();
            input.EndDate = "2099-05-02";
            input.EndTime = "08:00";

            Assert.True(new EventDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Dto_BlankTimeZone_FailsWithTimeZoneRequired()
        {
            var input = Valid();
            input.TimeZoneId = "";

            Assert.Equal([EventMessages.EventTimeZoneRequired], Messages(input));
        }

        [Fact]
        public void Dto_TimeZoneOf51Characters_FailsWithTimeZoneTooLong()
        {
            var input = Valid();
            input.TimeZoneId = new string('z', 51);

            Assert.Equal([EventMessages.EventTimeZoneTooLong], Messages(input));
        }

        [Fact]
        public void Dto_NoLocation_FailsWithLocationRequired()
        {
            var input = Valid();
            input.LocationId = 0;

            Assert.Equal([EventMessages.EventLocationRequired], Messages(input));
        }

        [Fact]
        public void Dto_OfflineWithoutLocationId_FailsWithLocationRequired()
        {
            var input = Valid();
            input.LocationId = null;

            Assert.Equal([EventMessages.EventLocationRequired], Messages(input));
        }

        [Fact]
        public void Dto_OnlineWithLinkAndNoLocation_IsValid()
        {
            var input = Valid();
            input.ModeOfEvent = 1;
            input.LocationId = null;
            input.MeetingLink = "https://meet.example.org/room";

            Assert.True(new EventDTOValidator().Validate(input).IsValid);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void Dto_OnlineWithoutLink_FailsWithMeetingLinkRequired(string? link)
        {
            var input = Valid();
            input.ModeOfEvent = 1;
            input.LocationId = null;
            input.MeetingLink = link;

            Assert.Equal([EventMessages.EventMeetingLinkRequired], Messages(input));
        }

        [Theory]
        [InlineData("meet.example.org/room")]
        [InlineData("ftp://meet.example.org/room")]
        [InlineData("javascript:alert(1)")]
        public void Dto_MeetingLinkNotHttpOrHttps_FailsWithMeetingLinkInvalid(string link)
        {
            var input = Valid();
            input.ModeOfEvent = 1;
            input.MeetingLink = link;

            Assert.Equal([EventMessages.EventMeetingLinkInvalid], Messages(input));
        }

        [Fact]
        public void Dto_MeetingLinkOver500Characters_FailsWithMeetingLinkTooLong()
        {
            var input = Valid();
            input.MeetingLink = "https://meet.example.org/" + new string('a', 500);

            Assert.Equal([EventMessages.EventMeetingLinkTooLong], Messages(input));
        }

        [Fact]
        public void Dto_OfflineWithOptionalLink_IsValid()
        {
            var input = Valid();
            input.MeetingLink = "http://meet.example.org/room";

            Assert.True(new EventDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Dto_NoCategory_FailsWithCategoryRequired()
        {
            var input = Valid();
            input.CategoryId = 0;

            Assert.Equal([EventMessages.EventCategoryRequired], Messages(input));
        }

        [Fact]
        public void Dto_EventTypeZero_FailsWithEventTypeInvalid()
        {
            var input = Valid();
            input.EventTypeId = 0;

            Assert.Equal([EventMessages.EventTypeInvalid], Messages(input));
        }

        [Fact]
        public void Dto_NoStatus_FailsWithStatusRequired()
        {
            var input = Valid();
            input.StatusId = 0;

            Assert.Equal([EventMessages.EventStatusRequired], Messages(input));
        }

        [Fact]
        public void Dto_NoCoordinator_FailsWithCoordinatorRequired()
        {
            var input = Valid();
            input.CoordinatorUserId = 0;

            Assert.Equal([EventMessages.EventCoordinatorRequired], Messages(input));
        }

        [Theory]
        [InlineData(null)]
        [InlineData(0)]
        [InlineData(-5)]
        public void Dto_FundRaisingWithoutAnAmountAboveZero_FailsWithTargetAmountRequired(int? amount)
        {
            var input = Valid();
            input.IsFundRaising = true;
            input.TargetAmount = amount;

            Assert.Equal([EventMessages.EventTargetAmountRequired], Messages(input));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("USD")]
        [InlineData("inr")]
        public void Dto_CurrencyEmptyOrThreeLetters_IsValid(string? currency)
        {
            var input = Valid();
            input.CurrencyCode = currency;

            Assert.True(new EventDTOValidator().Validate(input).IsValid);
        }

        [Theory]
        [InlineData("US")]
        [InlineData("USDX")]
        [InlineData("U5D")]
        [InlineData("U D")]
        public void Dto_CurrencyNotThreeLetters_FailsWithCurrencyInvalid(string currency)
        {
            var input = Valid();
            input.CurrencyCode = currency;

            Assert.Equal([EventMessages.CurrencyInvalid], Messages(input));
        }

        [Fact]
        public void Dto_NotFundRaisingWithoutAnAmount_IsValid()
        {
            var input = Valid();
            input.IsFundRaising = false;
            input.TargetAmount = null;

            Assert.True(new EventDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void StatusDto_ValidAndInvalid_AreChecked()
        {
            Assert.True(new EventStatusDTOValidator().Validate(new EventStatusDTO { StatusId = 3 }).IsValid);
            Assert.Equal([EventMessages.EventStatusRequired], new EventStatusDTOValidator().Validate(new EventStatusDTO { StatusId = 0 }).Errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void GreetingsDto_At200Characters_IsValid()
        {
            Assert.True(new EventGreetingsDTOValidator().Validate(new EventGreetingsDTO { Greeting1 = new string('a', 200), Greeting2 = null }).IsValid);
        }

        [Fact]
        public void GreetingsDto_At201Characters_FailsWithGreetingTooLong()
        {
            var result = new EventGreetingsDTOValidator().Validate(new EventGreetingsDTO { Greeting1 = "ok", Greeting2 = new string('b', 201) });

            Assert.Equal([EventMessages.EventGreetingTooLong], result.Errors.Select(error => error.ErrorMessage));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(3)]
        [InlineData(4)]
        public void QueryDto_TabInRange_IsValid(int tab)
        {
            Assert.True(new EventQueryDTOValidator().Validate(new EventQueryDTO { Tab = tab }).IsValid);
        }

        [Theory]
        [InlineData(-1)]
        [InlineData(5)]
        public void QueryDto_TabOutOfRange_FailsWithTabInvalid(int tab)
        {
            var result = new EventQueryDTOValidator().Validate(new EventQueryDTO { Tab = tab });

            Assert.Equal([EventMessages.EventTabInvalid], result.Errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void QueryDto_PageSizeZero_FailsThePagedRules()
        {
            Assert.False(new EventQueryDTOValidator().Validate(new EventQueryDTO { PageSize = 0 }).IsValid);
            Assert.False(new CoordinatorQueryDTOValidator().Validate(new CoordinatorQueryDTO { PageNumber = 0 }).IsValid);
            Assert.True(new CoordinatorQueryDTOValidator().Validate(new CoordinatorQueryDTO { Search = "an" }).IsValid);
        }
    }
}
