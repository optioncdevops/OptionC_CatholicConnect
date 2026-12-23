namespace CatholicConnect.Diocese.API.Tests.Validators.DioceseLeadership
{
    /// <summary>
    /// Tests for <see cref="DioceseLeadershipDTOValidator"/>, <see cref="DioceseLeadershipUpdateDTOValidator"/> and <see cref="DioceseLeadershipKeyDTOValidator"/>:
    /// the rules of the leadership history, each with its catalog message.
    /// </summary>
    public class DioceseLeadershipValidatorTests
    {
        private static DioceseLeadershipDTO Valid()
        {
            return new DioceseLeadershipDTO { RoleKind = (int)DioceseLeadershipRole.Bishop, PersonName = "John O'Brien-Smith", StartDate = new DateTime(2000, 1, 1), EndDate = new DateTime(2010, 1, 1), Notes = "Retired." };
        }

        private static DioceseLeadershipUpdateDTO ValidUpdate()
        {
            return new DioceseLeadershipUpdateDTO { Id = 3, PersonName = "John Smith", StartDate = new DateTime(2000, 1, 1), EndDate = new DateTime(2010, 1, 1), Notes = null };
        }

        /// <summary>A complete past holder is valid.</summary>
        [Fact]
        public void Add_CompleteForm_IsValid()
        {
            Assert.True(new DioceseLeadershipDTOValidator().Validate(Valid()).IsValid);
        }

        /// <summary>The empty form lists the required fields.</summary>
        [Fact]
        public void Add_EmptyForm_ListsTheRequiredFields()
        {
            var messages = new DioceseLeadershipDTOValidator().Validate(new DioceseLeadershipDTO()).Errors.Select(error => error.ErrorMessage).ToList();

            Assert.Contains(DioceseMessages.LeadershipRoleInvalid, messages);
            Assert.Contains(DioceseMessages.LeadershipNameRequired, messages);
            Assert.Contains(DioceseMessages.LeadershipJoinedOnRequired, messages);
            Assert.Contains(DioceseMessages.LeadershipEndedOnRequired, messages);
        }

        /// <summary>Each of the four offices is accepted.</summary>
        /// <param name="role">The office number.</param>
        [Theory]
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(3)]
        [InlineData(4)]
        public void Add_EachOffice_IsValid(int role)
        {
            var input = Valid();
            input.RoleKind = role;

            Assert.True(new DioceseLeadershipDTOValidator().Validate(input).IsValid);
        }

        /// <summary>A number outside 1 to 4 is refused.</summary>
        /// <param name="role">The office number.</param>
        [Theory]
        [InlineData(0)]
        [InlineData(5)]
        [InlineData(-1)]
        public void Add_OfficeOutsideTheFour_Fails(int role)
        {
            var input = Valid();
            input.RoleKind = role;

            Assert.Contains(new DioceseLeadershipDTOValidator().Validate(input).Errors, error => error.ErrorMessage == DioceseMessages.LeadershipRoleInvalid);
        }

        /// <summary>A name longer than the column is refused, and one of exactly the column length is accepted.</summary>
        [Fact]
        public void Add_NameLength_IsCheckedAgainstTheColumn()
        {
            var input = Valid();
            input.PersonName = new string('N', DioceseLeadershipLimits.NameMaxLength);
            Assert.True(new DioceseLeadershipDTOValidator().Validate(input).IsValid);

            input.PersonName = new string('N', DioceseLeadershipLimits.NameMaxLength + 1);
            Assert.Contains(new DioceseLeadershipDTOValidator().Validate(input).Errors, error => error.ErrorMessage == DioceseMessages.LeadershipNameTooLong);
        }

        /// <summary>A name with a digit or an HTML tag is refused.</summary>
        /// <param name="name">The name.</param>
        [Theory]
        [InlineData("John 2")]
        [InlineData("<b>John</b>")]
        public void Add_NameWithDigitOrHtml_Fails(string name)
        {
            var input = Valid();
            input.PersonName = name;

            Assert.False(new DioceseLeadershipDTOValidator().Validate(input).IsValid);
        }

        /// <summary>A joined on date in the future is refused.</summary>
        [Fact]
        public void Add_FutureStartDate_Fails()
        {
            var input = Valid();
            input.StartDate = DateTime.UtcNow.Date.AddDays(5);

            Assert.Contains(new DioceseLeadershipDTOValidator().Validate(input).Errors, error => error.ErrorMessage == DioceseMessages.LeadershipJoinedOnInFuture);
        }

        /// <summary>An ended on date in the future is refused.</summary>
        [Fact]
        public void Add_FutureEndDate_Fails()
        {
            var input = Valid();
            input.EndDate = DateTime.UtcNow.Date.AddDays(5);

            Assert.Contains(new DioceseLeadershipDTOValidator().Validate(input).Errors, error => error.ErrorMessage == DioceseMessages.LeadershipEndedOnInFuture);
        }

        /// <summary>A date before 1 January 1500 is refused, and 1 January 1500 is accepted.</summary>
        [Fact]
        public void Add_DatesBeforeTheEarliestYear_Fail()
        {
            var input = Valid();
            input.StartDate = new DateTime(DateLimits.EarliestYear, 1, 1);
            input.EndDate = new DateTime(DateLimits.EarliestYear, 1, 1);
            Assert.True(new DioceseLeadershipDTOValidator().Validate(input).IsValid);

            input.StartDate = new DateTime(1499, 12, 31);
            input.EndDate = new DateTime(1499, 12, 31);
            var messages = new DioceseLeadershipDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage).ToList();

            Assert.Contains(DioceseMessages.LeadershipJoinedOnTooEarly, messages);
            Assert.Contains(DioceseMessages.LeadershipEndedOnTooEarly, messages);
        }

        /// <summary>An end before the start is refused; the same day is accepted.</summary>
        [Fact]
        public void Add_EndBeforeStart_Fails()
        {
            var input = Valid();
            input.EndDate = input.StartDate!.Value.AddDays(-1);
            Assert.Contains(new DioceseLeadershipDTOValidator().Validate(input).Errors, error => error.ErrorMessage == DioceseMessages.LeadershipEndedOnBeforeJoinedOn);

            input.EndDate = input.StartDate;
            Assert.True(new DioceseLeadershipDTOValidator().Validate(input).IsValid);
        }

        /// <summary>Notes over the column length or with an HTML tag are refused.</summary>
        [Fact]
        public void Add_Notes_AreLimitedAndPlainText()
        {
            var input = Valid();
            input.Notes = new string('x', DioceseLeadershipLimits.NotesMaxLength);
            Assert.True(new DioceseLeadershipDTOValidator().Validate(input).IsValid);

            input.Notes = new string('x', DioceseLeadershipLimits.NotesMaxLength + 1);
            Assert.Contains(new DioceseLeadershipDTOValidator().Validate(input).Errors, error => error.ErrorMessage == DioceseMessages.LeadershipNotesTooLong);

            input.Notes = "<script>alert(1)</script>";
            Assert.False(new DioceseLeadershipDTOValidator().Validate(input).IsValid);
        }

        /// <summary>A complete update is valid.</summary>
        [Fact]
        public void Update_CompleteFormWithAnId_IsValid()
        {
            Assert.True(new DioceseLeadershipUpdateDTOValidator().Validate(ValidUpdate()).IsValid);
        }

        /// <summary>The dates of an update are optional: the procedure decides (a current holder has no end date).</summary>
        [Fact]
        public void Update_WithoutDates_IsValid()
        {
            var input = ValidUpdate();
            input.StartDate = null;
            input.EndDate = null;

            Assert.True(new DioceseLeadershipUpdateDTOValidator().Validate(input).IsValid);
        }

        /// <summary>An update without an identifier is refused.</summary>
        [Fact]
        public void Update_WithoutAnId_Fails()
        {
            var input = ValidUpdate();
            input.Id = 0;

            Assert.Contains(new DioceseLeadershipUpdateDTOValidator().Validate(input).Errors, error => error.ErrorMessage == DioceseMessages.LeadershipIdRequired);
        }

        /// <summary>The shared rules also apply to an update.</summary>
        [Fact]
        public void Update_SharedRules_AreReportedToo()
        {
            var input = ValidUpdate();
            input.PersonName = string.Empty;
            input.EndDate = input.StartDate!.Value.AddDays(-1);
            var messages = new DioceseLeadershipUpdateDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage).ToList();

            Assert.Contains(DioceseMessages.LeadershipNameRequired, messages);
            Assert.Contains(DioceseMessages.LeadershipEndedOnBeforeJoinedOn, messages);
        }

        /// <summary>The key needs a positive identifier.</summary>
        /// <param name="id">The identifier.</param>
        /// <param name="valid">Whether the key is valid.</param>
        [Theory]
        [InlineData(1, true)]
        [InlineData(0, false)]
        [InlineData(-3, false)]
        public void Key_IdMustBePositive(int id, bool valid)
        {
            var result = new DioceseLeadershipKeyDTOValidator().Validate(new DioceseLeadershipKeyDTO { Id = id });

            Assert.Equal(valid, result.IsValid);
            Assert.Equal(valid, !result.Errors.Any(error => error.ErrorMessage == DioceseMessages.LeadershipIdRequired));
        }
    }
}
