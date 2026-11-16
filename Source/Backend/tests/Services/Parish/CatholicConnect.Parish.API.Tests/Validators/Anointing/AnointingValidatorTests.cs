namespace CatholicConnect.Parish.API.Tests.Validators.Anointing
{
    /// <summary>
    /// Tests for <see cref="AnointingDTOValidator"/> and <see cref="AnointingUpdateDTOValidator"/>: a valid form passes with and without the optional fields, and each
    /// failing rule gives its catalog message (the date of the anointing, the location, the date of the Mass, the person, the shared register columns).
    /// </summary>
    public class AnointingValidatorTests
    {
        private static void Fill(AnointingDTO input)
        {
            input.FirstName = "Anna";
            input.LastName = "Plan";
            input.AnointingDate = new DateTime(2024, 1, 10, 0, 0, 0, DateTimeKind.Utc);
            input.Place = "Testville";
            input.MinisterName = "Fr. John Test";
        }

        private static AnointingDTO Anointing()
        {
            var input = new AnointingDTO();
            Fill(input);
            return input;
        }

        private static string[] Messages(AnointingDTO input)
        {
            return [.. new AnointingDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void Anointing_ValidNonMember_IsValid()
        {
            Assert.Empty(Messages(Anointing()));
        }

        [Fact]
        public void Anointing_EveryOptionalFieldFilled_IsValid()
        {
            var input = Anointing();
            input.MemberId = 4;
            input.Code = "A-1";
            input.MiddleName = "Rose";
            input.Location = "City Hospital";
            input.MassDate = new DateTime(2024, 1, 11, 0, 0, 0, DateTimeKind.Utc);
            input.BookNumber = "3";
            input.BookPage = "41";
            input.EntryNumber = "12";
            input.Notations = "Note.";
            input.Remarks = "Remark.";

            Assert.Empty(Messages(input));
        }

        [Fact]
        public void Anointing_NoDate_FailsWithItsMessage()
        {
            var input = Anointing();
            input.AnointingDate = null;

            Assert.Equal([ParishMessages.AnointingDateRequired], Messages(input));
        }

        [Fact]
        public void Anointing_DatesInTheFuture_FailWithTheirMessages()
        {
            var input = Anointing();
            input.AnointingDate = DateTime.UtcNow.Date.AddDays(3);
            input.MassDate = DateTime.UtcNow.Date.AddDays(3);

            Assert.Equal([ParishMessages.AnointingDateInFuture, ParishMessages.MassDateInFuture], Messages(input));
        }

        [Fact]
        public void Anointing_TooLongValues_FailWithTheirMessages()
        {
            var input = Anointing();
            input.Code = new string('a', SacramentLimits.CodeMaxLength + 1);
            input.Location = new string('a', SacramentLimits.PersonNameMaxLength + 1);

            Assert.Equal([ParishMessages.AnointingCodeTooLong, ParishMessages.AnointingLocationTooLong], Messages(input));
        }

        [Fact]
        public void Anointing_PersonAndRegisterRules_Apply()
        {
            var input = Anointing();
            input.FirstName = string.Empty;
            input.MemberId = 0;
            input.Place = string.Empty;

            Assert.Equal([ParishMessages.SacramentPlaceRequired, ParishMessages.MemberInvalid, ParishMessages.FirstNameRequired], Messages(input));
        }

        [Fact]
        public void AnointingUpdate_ValidWithId_IsValid()
        {
            var input = new AnointingUpdateDTO { Id = 3 };
            Fill(input);

            Assert.True(new AnointingUpdateDTOValidator().Validate(input).IsValid);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-2)]
        public void AnointingUpdate_InvalidId_FailsWithItsMessage(int id)
        {
            var input = new AnointingUpdateDTO { Id = id };
            Fill(input);

            Assert.Equal([ParishMessages.AnointingInvalid], new AnointingUpdateDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage));
        }
    }
}
