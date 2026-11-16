namespace CatholicConnect.Parish.API.Tests.Validators.Funeral
{
    /// <summary>
    /// Tests for <see cref="FuneralDTOValidator"/> and <see cref="FuneralUpdateDTOValidator"/>: a valid form passes with and without the optional fields, and each
    /// failing rule gives its catalog message (the date and place of death, the date of burial not before the death, the optional texts, the shared register
    /// columns).
    /// </summary>
    public class FuneralValidatorTests
    {
        private static void Fill(FuneralDTO input)
        {
            input.FirstName = "Fred";
            input.LastName = "Other";
            input.DateOfDeath = new DateTime(2026, 1, 5, 0, 0, 0, DateTimeKind.Utc);
            input.PlaceOfDeath = "Home";
            input.BurialDate = new DateTime(2026, 1, 7, 0, 0, 0, DateTimeKind.Utc);
            input.Place = "Saint Test Church";
            input.MinisterName = "Fr. John Test";
        }

        private static FuneralDTO Funeral()
        {
            var input = new FuneralDTO();
            Fill(input);
            return input;
        }

        private static string[] Messages(FuneralDTO input)
        {
            return [.. new FuneralDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void Funeral_ValidNonMember_IsValid()
        {
            Assert.Empty(Messages(Funeral()));
        }

        [Fact]
        public void Funeral_EveryOptionalFieldFilled_IsValid()
        {
            var input = Funeral();
            input.MemberId = 4;
            input.Code = "F-1";
            input.CauseOfDeath = "Age";
            input.SpouseName = "Mary Other";
            input.BurialPlace = "Town Cemetery";
            input.Notations = "Note.";

            Assert.Empty(Messages(input));
        }

        [Fact]
        public void Funeral_BurialOnTheDayOfDeath_IsValid()
        {
            var input = Funeral();
            input.BurialDate = input.DateOfDeath;

            Assert.Empty(Messages(input));
        }

        [Fact]
        public void Funeral_BurialBeforeTheDeath_FailsWithItsMessage()
        {
            var input = Funeral();
            input.BurialDate = new DateTime(2026, 1, 4, 0, 0, 0, DateTimeKind.Utc);

            Assert.Equal([ParishMessages.BurialBeforeDeath], Messages(input));
        }

        [Fact]
        public void Funeral_RequiredValuesMissing_FailWithTheirMessages()
        {
            var input = Funeral();
            input.DateOfDeath = null;
            input.PlaceOfDeath = string.Empty;
            input.BurialDate = null;

            Assert.Equal([ParishMessages.DeathDateRequired, ParishMessages.PlaceOfDeathRequired, ParishMessages.BurialDateRequired], Messages(input));
        }

        [Fact]
        public void Funeral_DatesInTheFuture_FailWithTheirMessages()
        {
            var input = Funeral();
            input.DateOfDeath = DateTime.UtcNow.Date.AddDays(3);
            input.BurialDate = DateTime.UtcNow.Date.AddDays(4);

            Assert.Equal([ParishMessages.DeathDateInFuture, ParishMessages.BurialDateInFuture], Messages(input));
        }

        [Fact]
        public void Funeral_TooLongTexts_FailWithTheirMessages()
        {
            var input = Funeral();
            input.Code = new string('a', SacramentLimits.CodeMaxLength + 1);
            input.CauseOfDeath = new string('a', SacramentLimits.PersonNameMaxLength + 1);
            input.SpouseName = new string('a', SacramentLimits.PersonNameMaxLength + 1);

            Assert.Equal([ParishMessages.FuneralCodeTooLong, ParishMessages.FuneralTextTooLong, ParishMessages.FuneralTextTooLong], Messages(input));
        }

        [Fact]
        public void FuneralUpdate_ValidWithId_IsValid()
        {
            var input = new FuneralUpdateDTO { Id = 3 };
            Fill(input);

            Assert.True(new FuneralUpdateDTOValidator().Validate(input).IsValid);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-2)]
        public void FuneralUpdate_InvalidId_FailsWithItsMessage(int id)
        {
            var input = new FuneralUpdateDTO { Id = id };
            Fill(input);

            Assert.Equal([ParishMessages.FuneralInvalid], new FuneralUpdateDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage));
        }
    }
}
