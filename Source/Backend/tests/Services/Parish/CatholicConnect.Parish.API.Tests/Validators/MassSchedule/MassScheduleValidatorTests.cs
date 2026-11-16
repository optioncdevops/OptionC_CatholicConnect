namespace CatholicConnect.Parish.API.Tests.Validators.MassSchedule
{
    /// <summary>
    /// Tests for the mass schedule validators: a valid schedule of every type, update, time, place and calendar query pass; every rule gives its catalog message
    /// (the rules stop at the first failure of a field); the type-dependent rules (days for a weekly or monthly schedule, date and description for a feast or a
    /// special service) apply to their types only and not to the update; the times list needs one to twenty valid times; every limit passes at the edge and fails
    /// one above it; the place dialog needs a name and a non-negative id; the calendar range needs both days, in order, under 62 days apart.
    /// </summary>
    public class MassScheduleValidatorTests
    {
        /// <summary>Gets every schedule type.</summary>
        public static TheoryData<int> Types { get; } = [1, 2, 3, 4, 5];

        /// <summary>A valid time.</summary>
        /// <returns>The time.</returns>
        private static MassScheduleTimeDTO Time()
        {
            return new MassScheduleTimeDTO { StartsAt = new TimeSpan(7, 30, 0), PlaceId = 2, LanguageId = 1, Note = "Choir" };
        }

        /// <summary>A number of valid times.</summary>
        /// <param name="count">The number of times.</param>
        /// <returns>The times.</returns>
        private static List<MassScheduleTimeDTO> Times(int count)
        {
            return [.. Enumerable.Range(0, count).Select(_ => Time())];
        }

        /// <summary>A valid add form of one type: the days of a weekly or monthly schedule, the date and description of a feast or a special service.</summary>
        /// <param name="type">The type, 1 to 5.</param>
        /// <returns>The form.</returns>
        private static MassScheduleDTO Schedule(int type)
        {
            bool dated = type is MassScheduleLimits.FeastType or MassScheduleLimits.SpecialType;
            return new MassScheduleDTO
            {
                ChurchId = 12,
                TypeId = (byte)type,
                DayIds = type is MassScheduleLimits.WeeklyType or MassScheduleLimits.MonthlyType ? [1, 7] : [],
                ScheduleDate = dated ? new DateTime(2026, 12, 25) : null,
                Description = dated ? "Christmas" : null,
                Times = Times(1)
            };
        }

        /// <summary>A valid edit form.</summary>
        /// <returns>The form.</returns>
        private static MassScheduleUpdateDTO Update()
        {
            return new MassScheduleUpdateDTO { Id = 3, Times = Times(1) };
        }

        /// <summary>A calendar query.</summary>
        /// <param name="from">The first day.</param>
        /// <param name="to">The last day.</param>
        /// <returns>The query.</returns>
        private static LiturgyCalendarQueryDTO Range(DateTime? from, DateTime? to)
        {
            return new LiturgyCalendarQueryDTO { FromDate = from, ToDate = to };
        }

        /// <summary>The messages of an add form.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The messages, in rule order.</returns>
        private static string[] Messages(MassScheduleDTO input)
        {
            return [.. new MassScheduleDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>The messages of an edit form.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The messages, in rule order.</returns>
        private static string[] Messages(MassScheduleUpdateDTO input)
        {
            return [.. new MassScheduleUpdateDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>The messages of the shared columns.</summary>
        /// <param name="input">The shared columns.</param>
        /// <returns>The messages, in rule order.</returns>
        private static string[] BaseMessages(MassScheduleBaseDTO input)
        {
            return [.. new MassScheduleBaseDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>The messages of one time.</summary>
        /// <param name="input">The time.</param>
        /// <returns>The messages, in rule order.</returns>
        private static string[] Messages(MassScheduleTimeDTO input)
        {
            return [.. new MassScheduleTimeDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>The messages of a place.</summary>
        /// <param name="input">The place.</param>
        /// <returns>The messages, in rule order.</returns>
        private static string[] Messages(MassPlaceDTO input)
        {
            return [.. new MassPlaceDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>The messages of a calendar query.</summary>
        /// <param name="input">The query.</param>
        /// <returns>The messages, in rule order.</returns>
        private static string[] Messages(LiturgyCalendarQueryDTO input)
        {
            return [.. new LiturgyCalendarQueryDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>The validator messages are the catalog texts, in Title Case.</summary>
        [Fact]
        public void Messages_AreTheCatalogTexts()
        {
            Assert.Equal("The Selected Parish Is Not Valid.", ParishMessages.MassScheduleChurchInvalid);
            Assert.Equal("Type Is Required.", ParishMessages.MassScheduleTypeInvalid);
            Assert.Equal("The Selected Schedule Is Not Valid.", ParishMessages.MassScheduleInvalid);
            Assert.Equal("Days Are Required.", ParishMessages.MassScheduleDaysRequired);
            Assert.Equal("Date Is Required.", ParishMessages.MassScheduleDateRequired);
            Assert.Equal("Description Is Required.", ParishMessages.MassScheduleDescriptionRequired);
            Assert.Equal("Description Must Be 150 Characters Or Fewer.", ParishMessages.MassScheduleDescriptionTooLong);
            Assert.Equal("Add At Least One Mass Schedule Time.", ParishMessages.MassScheduleNoTime);
            Assert.Equal("At Most 20 Times Can Be Added.", ParishMessages.MassScheduleTimesTooMany);
            Assert.Equal("Time Is Required.", ParishMessages.MassScheduleTimeRequired);
            Assert.Equal("Place Is Required.", ParishMessages.MassSchedulePlaceRequired);
            Assert.Equal("Language Is Required.", ParishMessages.MassScheduleLanguageRequired);
            Assert.Equal("Note Must Be 150 Characters Or Fewer.", ParishMessages.MassScheduleNoteTooLong);
            Assert.Equal("Place Name Is Required.", ParishMessages.MassPlaceNameRequired);
            Assert.Equal("Place Name Must Be 50 Characters Or Fewer.", ParishMessages.MassPlaceNameTooLong);
            Assert.Equal("Choose A Date Range Of At Most 62 Days.", ParishMessages.LiturgyCalendarRangeInvalid);
        }

        /// <summary>The limits are the column sizes, the types and the request bounds.</summary>
        [Fact]
        public void Limits_AreTheColumnSizesAndTypes()
        {
            Assert.Equal(150, MassScheduleLimits.TextMaxLength);
            Assert.Equal(50, MassScheduleLimits.PlaceNameMaxLength);
            Assert.Equal(20, MassScheduleLimits.TimesMax);
            Assert.Equal(1, MassScheduleLimits.FirstType);
            Assert.Equal(5, MassScheduleLimits.LastType);
            Assert.Equal(2, MassScheduleLimits.WeeklyType);
            Assert.Equal(3, MassScheduleLimits.MonthlyType);
            Assert.Equal(4, MassScheduleLimits.FeastType);
            Assert.Equal(5, MassScheduleLimits.SpecialType);
            Assert.Equal(62, MassScheduleLimits.CalendarMaxDays);
        }

        /// <summary>A complete schedule of every type is valid.</summary>
        /// <param name="type">The type.</param>
        [Theory]
        [MemberData(nameof(Types))]
        public void Schedule_EveryType_IsValid(int type)
        {
            Assert.Empty(Messages(Schedule(type)));
        }

        /// <summary>An empty add form gives the time, church and type messages, in rule order.</summary>
        [Fact]
        public void Schedule_Empty_GivesTheTimeChurchAndTypeMessages()
        {
            Assert.Equal([ParishMessages.MassScheduleNoTime, ParishMessages.MassScheduleChurchInvalid, ParishMessages.MassScheduleTypeInvalid], Messages(new MassScheduleDTO()));
        }

        /// <summary>A church that is not positive gives the church message only.</summary>
        /// <param name="churchId">The church.</param>
        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void Schedule_NonPositiveChurch_GivesTheChurchMessage(int churchId)
        {
            var input = Schedule(1);
            input.ChurchId = churchId;

            Assert.Equal([ParishMessages.MassScheduleChurchInvalid], Messages(input));
        }

        /// <summary>A type outside 1 to 5 gives the type message only.</summary>
        /// <param name="type">The type.</param>
        [Theory]
        [InlineData(0)]
        [InlineData(6)]
        [InlineData(255)]
        public void Schedule_TypeOutOfRange_GivesTheTypeMessage(int type)
        {
            var input = Schedule(1);
            input.TypeId = (byte)type;

            Assert.Equal([ParishMessages.MassScheduleTypeInvalid], Messages(input));
        }

        /// <summary>A weekly or monthly schedule without days gives the days message.</summary>
        /// <param name="type">The type.</param>
        [Theory]
        [InlineData(2)]
        [InlineData(3)]
        public void Schedule_WeeklyOrMonthlyWithoutDays_GivesTheDaysMessage(int type)
        {
            var input = Schedule(type);
            input.DayIds = [];

            Assert.Equal([ParishMessages.MassScheduleDaysRequired], Messages(input));
        }

        /// <summary>The other types need no days.</summary>
        /// <param name="type">The type.</param>
        [Theory]
        [InlineData(1)]
        [InlineData(4)]
        [InlineData(5)]
        public void Schedule_OtherTypesWithoutDays_AreValid(int type)
        {
            var input = Schedule(type);
            input.DayIds = [];

            Assert.Empty(Messages(input));
        }

        /// <summary>A feast celebration or a special service without a date and a description gives both messages, in rule order.</summary>
        /// <param name="type">The type.</param>
        [Theory]
        [InlineData(4)]
        [InlineData(5)]
        public void Schedule_FeastOrSpecialWithoutDateAndDescription_GivesBothMessages(int type)
        {
            var input = Schedule(type);
            input.ScheduleDate = null;
            input.Description = null;

            Assert.Equal([ParishMessages.MassScheduleDateRequired, ParishMessages.MassScheduleDescriptionRequired], Messages(input));
        }

        /// <summary>A description of white space only counts as missing for a feast celebration or a special service.</summary>
        /// <param name="type">The type.</param>
        [Theory]
        [InlineData(4)]
        [InlineData(5)]
        public void Schedule_FeastOrSpecialWhiteSpaceDescription_GivesTheDescriptionMessage(int type)
        {
            var input = Schedule(type);
            input.Description = "   ";

            Assert.Equal([ParishMessages.MassScheduleDescriptionRequired], Messages(input));
        }

        /// <summary>A daily, weekly or monthly schedule needs no date or description.</summary>
        /// <param name="type">The type.</param>
        [Theory]
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(3)]
        public void Schedule_UndatedTypesWithoutDateOrDescription_AreValid(int type)
        {
            var input = Schedule(type);
            input.ScheduleDate = null;
            input.Description = null;

            Assert.Empty(Messages(input));
        }

        /// <summary>A description is valid at its limit and refused one character above it, with the length message only (also for a feast).</summary>
        /// <param name="type">The type.</param>
        [Theory]
        [InlineData(1)]
        [InlineData(4)]
        public void Schedule_DescriptionLimit_IsTheEdge(int type)
        {
            var input = Schedule(type);
            input.Description = new string('a', MassScheduleLimits.TextMaxLength);
            Assert.Empty(Messages(input));

            input.Description = new string('a', MassScheduleLimits.TextMaxLength + 1);
            Assert.Equal([ParishMessages.MassScheduleDescriptionTooLong], Messages(input));
        }

        /// <summary>A schedule without times, or with a null list, gives the time message only.</summary>
        [Fact]
        public void Schedule_NoTimes_GivesTheNoTimeMessage()
        {
            var input = Schedule(1);
            input.Times = [];
            Assert.Equal([ParishMessages.MassScheduleNoTime], Messages(input));

            input.Times = null!;
            Assert.Equal([ParishMessages.MassScheduleNoTime], Messages(input));
        }

        /// <summary>Twenty times are valid and twenty-one give the too-many message only.</summary>
        [Fact]
        public void Schedule_TimesLimit_IsTheEdge()
        {
            var input = Schedule(1);
            input.Times = Times(MassScheduleLimits.TimesMax);
            Assert.Equal(20, input.Times.Count);
            Assert.Empty(Messages(input));

            input.Times = Times(MassScheduleLimits.TimesMax + 1);
            Assert.Equal(21, input.Times.Count);
            Assert.Equal([ParishMessages.MassScheduleTimesTooMany], Messages(input));
        }

        /// <summary>The first invalid time of the list gives all its messages and stops the list (the rule cascade is Stop): later invalid times add none.</summary>
        [Fact]
        public void Schedule_InvalidTimes_StopAtTheFirstInvalidTime()
        {
            var input = Schedule(1);
            input.Times = [Time(), new MassScheduleTimeDTO { StartsAt = new TimeSpan(9, 0, 0), PlaceId = 0, LanguageId = 1 }, new MassScheduleTimeDTO()];
            Assert.Equal([ParishMessages.MassSchedulePlaceRequired], Messages(input));

            input.Times = [Time(), new MassScheduleTimeDTO(), new MassScheduleTimeDTO { StartsAt = new TimeSpan(9, 0, 0), PlaceId = 0, LanguageId = 1 }];
            Assert.Equal(
                [ParishMessages.MassScheduleTimeRequired, ParishMessages.MassSchedulePlaceRequired, ParishMessages.MassScheduleLanguageRequired],
                Messages(input));
        }

        /// <summary>A complete time is valid, and so is one without a note.</summary>
        [Fact]
        public void Time_Valid_IsValid()
        {
            var input = Time();

            Assert.Empty(Messages(input));
            input.Note = null;
            Assert.Empty(Messages(input));
        }

        /// <summary>An empty time gives the time, place and language messages, in rule order.</summary>
        [Fact]
        public void Time_Empty_GivesEveryRequiredMessage()
        {
            Assert.Equal(
                [ParishMessages.MassScheduleTimeRequired, ParishMessages.MassSchedulePlaceRequired, ParishMessages.MassScheduleLanguageRequired],
                Messages(new MassScheduleTimeDTO()));
        }

        /// <summary>A place or a language that is not positive gives its own message.</summary>
        /// <param name="value">The identifier.</param>
        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void Time_NonPositivePlaceOrLanguage_GivesItsMessage(int value)
        {
            var place = Time();
            place.PlaceId = value;
            var language = Time();
            language.LanguageId = value;

            Assert.Equal([ParishMessages.MassSchedulePlaceRequired], Messages(place));
            Assert.Equal([ParishMessages.MassScheduleLanguageRequired], Messages(language));
        }

        /// <summary>A note is valid at its limit and refused one character above it.</summary>
        [Fact]
        public void Time_NoteLimit_IsTheEdge()
        {
            var input = Time();
            input.Note = new string('a', MassScheduleLimits.TextMaxLength);
            Assert.Empty(Messages(input));

            input.Note = new string('a', MassScheduleLimits.TextMaxLength + 1);
            Assert.Equal([ParishMessages.MassScheduleNoteTooLong], Messages(input));
        }

        /// <summary>The shared validator holds the description and times rules, not the type rules.</summary>
        [Fact]
        public void Base_HoldsTheSharedRulesOnly()
        {
            Assert.Equal([ParishMessages.MassScheduleNoTime], BaseMessages(new MassScheduleBaseDTO()));
            Assert.Empty(BaseMessages(new MassScheduleBaseDTO { Times = Times(1) }));
            Assert.Equal(
                [ParishMessages.MassScheduleDescriptionTooLong, ParishMessages.MassScheduleTimesTooMany],
                BaseMessages(new MassScheduleBaseDTO { Description = new string('a', MassScheduleLimits.TextMaxLength + 1), Times = Times(MassScheduleLimits.TimesMax + 1) }));
        }

        /// <summary>A valid edit form passes without days, date or description: the type rules are the procedure's against the row's type.</summary>
        [Fact]
        public void Update_Valid_IsValidWithoutTheTypeRules()
        {
            Assert.Empty(Messages(Update()));
        }

        /// <summary>An empty edit form gives the time and schedule messages, in rule order.</summary>
        [Fact]
        public void Update_Empty_GivesTheTimeAndScheduleMessages()
        {
            Assert.Equal([ParishMessages.MassScheduleNoTime, ParishMessages.MassScheduleInvalid], Messages(new MassScheduleUpdateDTO()));
        }

        /// <summary>An edit form without a positive identifier gives the schedule message only.</summary>
        /// <param name="id">The identifier.</param>
        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void Update_NonPositiveId_GivesTheScheduleMessage(int id)
        {
            var input = Update();
            input.Id = id;

            Assert.Equal([ParishMessages.MassScheduleInvalid], Messages(input));
        }

        /// <summary>An edit form keeps the shared rules: the description and note limits, the times limit and the time rules.</summary>
        [Fact]
        public void Update_KeepsTheSharedRules()
        {
            var input = Update();
            input.Times = Times(MassScheduleLimits.TimesMax);
            Assert.Empty(Messages(input));

            input.Times = Times(MassScheduleLimits.TimesMax + 1);
            Assert.Equal([ParishMessages.MassScheduleTimesTooMany], Messages(input));

            input.Times = [new MassScheduleTimeDTO { StartsAt = new TimeSpan(9, 0, 0), PlaceId = 2, LanguageId = 1, Note = new string('a', MassScheduleLimits.TextMaxLength + 1) }];
            input.Description = new string('a', MassScheduleLimits.TextMaxLength + 1);
            Assert.Equal([ParishMessages.MassScheduleDescriptionTooLong, ParishMessages.MassScheduleNoteTooLong], Messages(input));
        }

        /// <summary>A new place (id 0) and a rename (positive id) are valid.</summary>
        /// <param name="id">The identifier.</param>
        [Theory]
        [InlineData(0)]
        [InlineData(4)]
        public void Place_Valid_IsValid(int id)
        {
            Assert.Empty(Messages(new MassPlaceDTO { Id = id, Name = "Main Church" }));
        }

        /// <summary>A negative identifier gives the schedule message only.</summary>
        [Fact]
        public void Place_NegativeId_GivesTheInvalidMessage()
        {
            Assert.Equal([ParishMessages.MassScheduleInvalid], Messages(new MassPlaceDTO { Id = -1, Name = "Main Church" }));
        }

        /// <summary>A place name is required, white space only counts as missing.</summary>
        /// <param name="name">The name.</param>
        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void Place_NoName_GivesTheRequiredMessage(string name)
        {
            Assert.Equal([ParishMessages.MassPlaceNameRequired], Messages(new MassPlaceDTO { Name = name }));
        }

        /// <summary>An empty place with a negative id gives both messages, in rule order.</summary>
        [Fact]
        public void Place_Empty_GivesBothMessages()
        {
            Assert.Equal([ParishMessages.MassScheduleInvalid, ParishMessages.MassPlaceNameRequired], Messages(new MassPlaceDTO { Id = -1 }));
        }

        /// <summary>A place name is valid at its limit and refused one character above it.</summary>
        [Fact]
        public void Place_NameLimit_IsTheEdge()
        {
            Assert.Empty(Messages(new MassPlaceDTO { Name = new string('a', MassScheduleLimits.PlaceNameMaxLength) }));
            Assert.Equal([ParishMessages.MassPlaceNameTooLong], Messages(new MassPlaceDTO { Name = new string('a', MassScheduleLimits.PlaceNameMaxLength + 1) }));
        }

        /// <summary>A month and a single day are valid calendar ranges.</summary>
        [Fact]
        public void Calendar_AMonth_IsValid()
        {
            Assert.Empty(Messages(Range(new DateTime(2026, 11, 1), new DateTime(2026, 11, 30))));
            Assert.Empty(Messages(Range(new DateTime(2026, 11, 1), new DateTime(2026, 11, 1))));
        }

        /// <summary>A missing day gives the range message, once per missing day.</summary>
        [Fact]
        public void Calendar_MissingDays_GiveTheRangeMessage()
        {
            Assert.Equal([ParishMessages.LiturgyCalendarRangeInvalid], Messages(Range(null, new DateTime(2026, 11, 30))));
            Assert.Equal([ParishMessages.LiturgyCalendarRangeInvalid], Messages(Range(new DateTime(2026, 11, 1), null)));
            Assert.Equal([ParishMessages.LiturgyCalendarRangeInvalid, ParishMessages.LiturgyCalendarRangeInvalid], Messages(Range(null, null)));
        }

        /// <summary>A last day before the first gives the range message.</summary>
        [Fact]
        public void Calendar_ToBeforeFrom_GivesTheRangeMessage()
        {
            Assert.Equal([ParishMessages.LiturgyCalendarRangeInvalid], Messages(Range(new DateTime(2026, 11, 2), new DateTime(2026, 11, 1))));
        }

        /// <summary>A span of 61 days is valid and one of 62 days (the maximum) is refused.</summary>
        [Fact]
        public void Calendar_SpanOf62DaysIsRefusedAnd61IsValid()
        {
            var from = new DateTime(2026, 10, 26);

            Assert.Empty(Messages(Range(from, from.AddDays(61))));
            Assert.Empty(Messages(Range(from, from.AddDays(MassScheduleLimits.CalendarMaxDays - 1))));
            Assert.Equal([ParishMessages.LiturgyCalendarRangeInvalid], Messages(Range(from, from.AddDays(62))));
            Assert.Equal([ParishMessages.LiturgyCalendarRangeInvalid], Messages(Range(from, from.AddDays(MassScheduleLimits.CalendarMaxDays))));
        }
    }
}
