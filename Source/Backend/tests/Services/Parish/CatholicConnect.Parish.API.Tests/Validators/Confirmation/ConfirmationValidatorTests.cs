namespace CatholicConnect.Parish.API.Tests.Validators.Confirmation
{
    /// <summary>
    /// Tests for <see cref="ConfirmationDTOValidator"/> and <see cref="ConfirmationUpdateDTOValidator"/>: a valid form passes with and without the optional fields
    /// (the sponsor and the confirmation name are optional), and each failing rule gives its catalog message.
    /// </summary>
    public class ConfirmationValidatorTests
    {
        private static void Fill(ConfirmationDTO input)
        {
            input.FirstName = "Anna";
            input.LastName = "Plan";
            input.ConfirmationDate = new DateTime(2024, 6, 1, 0, 0, 0, DateTimeKind.Utc);
            input.Place = "Saint Test Church";
            input.MinisterName = "Bishop Test";
        }

        private static ConfirmationDTO Confirmation()
        {
            var input = new ConfirmationDTO();
            Fill(input);
            return input;
        }

        private static string[] Messages(ConfirmationDTO input)
        {
            return [.. new ConfirmationDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void Confirmation_ValidNonMemberWithoutSponsor_IsValid()
        {
            Assert.Empty(Messages(Confirmation()));
        }

        [Fact]
        public void Confirmation_EveryOptionalFieldFilled_IsValid()
        {
            var input = Confirmation();
            input.MemberId = 4;
            input.Code = "C-1";
            input.FatherName = "Peter Plan";
            input.MotherName = "Mary Plan";
            input.ConfirmationName = "Teresa";
            input.SponsorName = "Martha Sponsor";
            input.Notations = "Note.";

            Assert.Empty(Messages(input));
        }

        [Fact]
        public void Confirmation_NoDate_FailsWithItsMessage()
        {
            var input = Confirmation();
            input.ConfirmationDate = null;

            Assert.Equal([ParishMessages.ConfirmationDateRequired], Messages(input));
        }

        [Fact]
        public void Confirmation_DateInTheFuture_FailsWithItsMessage()
        {
            var input = Confirmation();
            input.ConfirmationDate = DateTime.UtcNow.Date.AddDays(4);

            Assert.Equal([ParishMessages.ConfirmationDateInFuture], Messages(input));
        }

        [Fact]
        public void Confirmation_RequiredTextsEmpty_FailWithTheirMessages()
        {
            var input = new ConfirmationDTO { ConfirmationDate = new DateTime(2024, 6, 1, 0, 0, 0, DateTimeKind.Utc) };

            Assert.Equal([ParishMessages.SacramentPlaceRequired, ParishMessages.MinisterNameRequired, ParishMessages.FirstNameRequired, ParishMessages.LastNameRequired], Messages(input));
        }

        [Fact]
        public void Confirmation_LongTexts_FailWithTheirMessages()
        {
            var input = Confirmation();
            input.Code = new string('a', SacramentLimits.CodeMaxLength + 1);
            input.FatherName = new string('a', SacramentLimits.PersonNameMaxLength + 1);
            input.ConfirmationName = new string('a', SacramentLimits.NameMaxLength + 1);
            input.SponsorName = new string('a', SacramentLimits.PersonNameMaxLength + 1);
            input.MinisterName = new string('a', SacramentLimits.PersonNameMaxLength + 1);

            Assert.Equal([ParishMessages.SacramentPersonNameTooLong, ParishMessages.SacramentPersonNameTooLong, ParishMessages.ConfirmationCodeTooLong, ParishMessages.ConfirmationNameTooLong, ParishMessages.SponsorNameTooLong], Messages(input));
        }

        [Fact]
        public void ConfirmationUpdate_ValidForm_IsValid()
        {
            var input = new ConfirmationUpdateDTO { Id = 3 };
            Fill(input);

            Assert.True(new ConfirmationUpdateDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void ConfirmationUpdate_NoId_FailsWithItsMessage()
        {
            var input = new ConfirmationUpdateDTO();
            Fill(input);

            var messages = new ConfirmationUpdateDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage);

            Assert.Equal([ParishMessages.ConfirmationInvalid], messages);
        }
    }
}
