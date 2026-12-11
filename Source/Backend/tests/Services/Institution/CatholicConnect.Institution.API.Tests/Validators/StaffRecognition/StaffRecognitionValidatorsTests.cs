namespace CatholicConnect.Institution.API.Tests.Validators.StaffRecognition
{
    /// <summary>
    /// Tests for <see cref="StaffRecognitionDTOValidator"/>, <see cref="StaffRecognitionUpdateDTOValidator"/> and <see cref="StaffRecognitionQueryDTOValidator"/>: a valid
    /// award passes, each failing rule (staff row, title, date, milestone, lengths, sort) answers its message.
    /// </summary>
    public class StaffRecognitionValidatorsTests
    {
        private readonly StaffRecognitionDTOValidator _add = new();

        private static StaffRecognitionDTO Valid()
        {
            return new StaffRecognitionDTO { StaffId = 12, Title = "10 Years Of Service", AwardedBy = "Principal", AwardedOn = new DateTime(2025, 9, 1), MilestoneYears = 10 };
        }

        [Fact]
        public void Add_Valid_IsValid()
        {
            Assert.True(_add.Validate(Valid()).IsValid);
        }

        [Fact]
        public void Add_NoStaffNoTitleNoDate_AreRefused()
        {
            var errors = _add.Validate(new StaffRecognitionDTO { Title = " " }).Errors;

            Assert.Contains(errors, error => error.ErrorMessage == StaffTrackingMessages.StaffRequired);
            Assert.Contains(errors, error => error.ErrorMessage == StaffTrackingMessages.TitleRequired);
            Assert.Contains(errors, error => error.ErrorMessage == StaffTrackingMessages.AwardedOnRequired);
        }

        [Fact]
        public void Add_FutureDate_IsRefused()
        {
            var input = Valid();
            input.AwardedOn = DateTime.UtcNow.Date.AddDays(1);

            Assert.Contains(_add.Validate(input).Errors, error => error.ErrorMessage == StaffTrackingMessages.AwardedOnFuture);
        }

        [Theory]
        [InlineData(5, true)]
        [InlineData(25, true)]
        [InlineData(7, false)]
        public void Add_Milestone_OnlyFiveTenOrTwentyFive(byte years, bool valid)
        {
            var input = Valid();
            input.MilestoneYears = years;

            Assert.Equal(valid, _add.Validate(input).IsValid);
        }

        [Fact]
        public void Add_TooLongTexts_AreRefused()
        {
            var input = Valid();
            input.Title = new string('a', StaffTrackingLimits.TitleMaxLength + 1);
            input.AwardedBy = new string('a', StaffTrackingLimits.AwardedByMaxLength + 1);
            input.Note = new string('a', StaffTrackingLimits.NotesMaxLength + 1);

            var errors = _add.Validate(input).Errors;

            Assert.Contains(errors, error => error.ErrorMessage == StaffTrackingMessages.TitleTooLong);
            Assert.Contains(errors, error => error.ErrorMessage == StaffTrackingMessages.AwardedByTooLong);
            Assert.Contains(errors, error => error.ErrorMessage == StaffTrackingMessages.NoteTooLong);
        }

        [Fact]
        public void Update_NoId_IsRefused()
        {
            Assert.Contains(new StaffRecognitionUpdateDTOValidator().Validate(new StaffRecognitionUpdateDTO { Title = "Award", AwardedOn = new DateTime(2025, 1, 1) }).Errors, error => error.ErrorMessage == StaffTrackingMessages.RecordRequired);
        }

        [Theory]
        [InlineData(StaffTrackingLimits.SortByTitle, true)]
        [InlineData(StaffTrackingLimits.SortByAwardedOn, true)]
        [InlineData("CreatedBy", false)]
        public void Query_SortWhitelist(string sortBy, bool valid)
        {
            Assert.Equal(valid, new StaffRecognitionQueryDTOValidator().Validate(new StaffRecognitionQueryDTO { StaffId = 12, SortBy = sortBy }).IsValid);
        }
    }
}
