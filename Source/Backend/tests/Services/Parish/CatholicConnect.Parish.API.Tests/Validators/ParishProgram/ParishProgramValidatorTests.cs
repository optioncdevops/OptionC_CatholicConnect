namespace CatholicConnect.Parish.API.Tests.Validators.ParishProgram
{
    /// <summary>
    /// Tests for the program validators: a valid program, update and query pass, a future establishment date is allowed (a pending program may start later), and
    /// each failing rule gives its catalog message (the name, the establishment date, the status, the three texts and the identifier).
    /// </summary>
    public class ParishProgramValidatorTests
    {
        private static ParishProgramDTO ProgramForm()
        {
            return new ParishProgramDTO { Name = "Youth Camp", EstablishedOn = new DateTime(2010, 1, 1), Status = ParishProgramStatus.InProgress };
        }

        private static string[] Messages(ParishProgramDTO input)
        {
            return [.. new ParishProgramDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void Program_Valid_IsValid()
        {
            Assert.Empty(Messages(ProgramForm()));
        }

        [Fact]
        public void Program_NoNameNoDate_GivesTheirMessages()
        {
            var input = ProgramForm();
            input.Name = string.Empty;
            input.EstablishedOn = null;

            Assert.Equal([ParishMessages.ProgramNameRequired, ParishMessages.EstablishmentDateRequired], Messages(input));
        }

        [Fact]
        public void Program_TooLong_GiveTheirMessages()
        {
            var input = ProgramForm();
            input.Name = new string('a', ParishProgramLimits.NameMaxLength + 1);
            input.Vision = new string('a', ParishProgramLimits.TextMaxLength + 1);
            input.Mission = new string('a', ParishProgramLimits.TextMaxLength + 1);
            input.Description = new string('a', ParishProgramLimits.TextMaxLength + 1);

            Assert.Equal([ParishMessages.ProgramNameTooLong, ParishMessages.VisionTooLong, ParishMessages.MissionTooLong, ParishMessages.DescriptionTooLong], Messages(input));
        }

        [Fact]
        public void Program_AtTheColumnSizesWithAFutureDate_IsValid()
        {
            var input = ProgramForm();
            input.Name = new string('a', ParishProgramLimits.NameMaxLength);
            input.Vision = new string('a', ParishProgramLimits.TextMaxLength);
            input.Mission = new string('a', ParishProgramLimits.TextMaxLength);
            input.Description = new string('a', ParishProgramLimits.TextMaxLength);
            input.EstablishedOn = DateTime.UtcNow.AddDays(30);

            Assert.Empty(Messages(input));
        }

        [Theory]
        [InlineData(ParishProgramStatus.Pending)]
        [InlineData(ParishProgramStatus.InProgress)]
        [InlineData(ParishProgramStatus.Completed)]
        public void Program_EveryStatus_IsValid(byte status)
        {
            var input = ProgramForm();
            input.Status = status;

            Assert.Empty(Messages(input));
        }

        [Theory]
        [InlineData((byte)0)]
        [InlineData((byte)4)]
        public void Program_StatusOutOfRange_GivesTheStatusMessage(byte status)
        {
            var input = ProgramForm();
            input.Status = status;

            Assert.Equal([ParishMessages.RequestStatusInvalid], Messages(input));
        }

        [Fact]
        public void Update_NoId_GivesTheProgramMessage()
        {
            var input = new ParishProgramUpdateDTO { Name = "Youth Camp", EstablishedOn = new DateTime(2010, 1, 1) };

            Assert.Equal(ParishMessages.ProgramInvalid, Assert.Single(new ParishProgramUpdateDTOValidator().Validate(input).Errors).ErrorMessage);
        }

        [Fact]
        public void Update_Valid_IsValid()
        {
            var input = new ParishProgramUpdateDTO { Id = 3, Name = "Youth Camp", EstablishedOn = new DateTime(2010, 1, 1), Status = ParishProgramStatus.Completed };

            Assert.True(new ParishProgramUpdateDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Query_PageSizeAboveTheMaximum_IsRefused()
        {
            Assert.False(new ParishProgramQueryDTOValidator().Validate(new ParishProgramQueryDTO { PageSize = Constant.Paging.MaxPageSize + 1 }).IsValid);
            Assert.True(new ParishProgramQueryDTOValidator().Validate(new ParishProgramQueryDTO()).IsValid);
        }
    }
}
