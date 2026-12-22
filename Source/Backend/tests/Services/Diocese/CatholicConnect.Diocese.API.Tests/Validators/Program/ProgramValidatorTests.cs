namespace CatholicConnect.Diocese.API.Tests.Validators.Program
{
    /// <summary>
    /// Tests for the program validators: the name, the establishment date, the status and the three texts (limits are those of Diocese.Program), the identifier of an update and the shared
    /// paging rules of the list.
    /// </summary>
    public class ProgramValidatorTests
    {
        private static ProgramDTO Valid()
        {
            return new ProgramDTO { Name = "Youth Camp", EstablishedOn = new DateTime(2020, 1, 1), Status = 1, Vision = "V", Mission = "M", Description = "D" };
        }

        private static string[] Messages(ProgramDTO input)
        {
            return [.. new ProgramDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void Valid_PassesWithoutErrors()
        {
            Assert.Empty(Messages(Valid()));
        }

        [Fact]
        public void Texts_MayBeNull()
        {
            var input = Valid();
            input.Vision = null;
            input.Mission = null;
            input.Description = null;

            Assert.Empty(Messages(input));
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void Name_Empty_FailsWithNameRequired(string name)
        {
            var input = Valid();
            input.Name = name;

            Assert.Equal([DioceseMessages.ProgramNameRequired], Messages(input));
        }

        [Fact]
        public void Name_AtTheLimit_PassesAndOneOverFails()
        {
            var input = Valid();
            input.Name = new string('n', ProgramLimits.NameMaxLength);
            Assert.Empty(Messages(input));

            input.Name = new string('n', ProgramLimits.NameMaxLength + 1);
            Assert.Equal([DioceseMessages.ProgramNameTooLong], Messages(input));
        }

        [Fact]
        public void EstablishedOn_NotGiven_FailsWithRequired()
        {
            var input = Valid();
            input.EstablishedOn = default;

            Assert.Equal([DioceseMessages.ProgramEstablishedRequired], Messages(input));
        }

        [Fact]
        public void EstablishedOn_InTheFuture_Fails()
        {
            var input = Valid();
            input.EstablishedOn = DateTime.UtcNow.AddDays(3);

            Assert.Equal([DioceseMessages.ProgramEstablishedInFuture], Messages(input));
        }

        [Fact]
        public void EstablishedOn_Today_Passes()
        {
            var input = Valid();
            input.EstablishedOn = DateTime.UtcNow.Date;

            Assert.Empty(Messages(input));
        }

        [Theory]
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(3)]
        public void Status_OneToThree_Passes(int status)
        {
            var input = Valid();
            input.Status = status;

            Assert.Empty(Messages(input));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(4)]
        [InlineData(-1)]
        public void Status_OutsideOneToThree_Fails(int status)
        {
            var input = Valid();
            input.Status = status;

            Assert.Equal([DioceseMessages.ProgramStatusInvalid], Messages(input));
        }

        [Fact]
        public void Texts_OverTheLimit_EachFailsWithItsOwnMessage()
        {
            var input = Valid();
            input.Vision = new string('v', ProgramLimits.TextMaxLength + 1);
            input.Mission = new string('m', ProgramLimits.TextMaxLength + 1);
            input.Description = new string('d', ProgramLimits.TextMaxLength + 1);

            string[] messages = Messages(input);

            Assert.Contains(DioceseMessages.ProgramVisionTooLong, messages);
            Assert.Contains(DioceseMessages.ProgramMissionTooLong, messages);
            Assert.Contains(DioceseMessages.ProgramDescriptionTooLong, messages);
        }

        [Fact]
        public void Texts_AtTheLimit_Pass()
        {
            var input = Valid();
            input.Vision = new string('v', ProgramLimits.TextMaxLength);
            input.Mission = new string('m', ProgramLimits.TextMaxLength);
            input.Description = new string('d', ProgramLimits.TextMaxLength);

            Assert.Empty(Messages(input));
        }

        [Fact]
        public void Update_WithoutAnId_FailsWithProgramRequired()
        {
            var input = new ProgramUpdateDTO { Name = "Youth Camp", EstablishedOn = new DateTime(2020, 1, 1), Status = 1 };

            string[] messages = [.. new ProgramUpdateDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];

            Assert.Equal([DioceseMessages.ProgramIdRequired], messages);
        }

        [Fact]
        public void Update_WithAnId_Passes()
        {
            var input = new ProgramUpdateDTO { Id = 3, Name = "Youth Camp", EstablishedOn = new DateTime(2020, 1, 1), Status = 2 };

            Assert.True(new ProgramUpdateDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Query_PagingRulesAreTheSharedOnes()
        {
            Assert.True(new ProgramQueryDTOValidator().Validate(new ProgramQueryDTO { PageNumber = 1, PageSize = 10 }).IsValid);
            Assert.False(new ProgramQueryDTOValidator().Validate(new ProgramQueryDTO { PageNumber = 0, PageSize = 10 }).IsValid);
            Assert.False(new ProgramQueryDTOValidator().Validate(new ProgramQueryDTO { PageNumber = 1, PageSize = Constant.Paging.MaxPageSize + 1 }).IsValid);
        }

        /// <summary>
        /// Every plain-text field of a program refuses an HTML tag with its own message.
        /// </summary>
        [Fact]
        public void PlainTextFields_WithHtmlTag_EachFailsWithTheHtmlMessage()
        {
            var input = Valid();
            input.Name = "<b>x</b>";
            input.Vision = "<b>x</b>";
            input.Mission = "<b>x</b>";
            input.Description = "<b>x</b>";

            Assert.Equal(["Name Must Start With A Letter And Contain Only Letters, Spaces, Periods, Apostrophes And Hyphens.", "Vision Must Not Contain HTML Tags.", "Mission Must Not Contain HTML Tags.", "Description Must Not Contain HTML Tags."], Messages(input));
        }

        /// <summary>
        /// Plain text with punctuation passes the HTML check.
        /// </summary>
        [Fact]
        public void PlainTextFields_WithPunctuation_Pass()
        {
            var input = Valid();
            input.Name = "St. Mary's Sons-Guild";
            input.Vision = "Under 5 < 6 people";

            Assert.Empty(Messages(input));
        }
    }
}
