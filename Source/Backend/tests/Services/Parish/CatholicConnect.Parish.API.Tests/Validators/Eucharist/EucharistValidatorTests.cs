namespace CatholicConnect.Parish.API.Tests.Validators.Eucharist
{
    /// <summary>
    /// Tests for <see cref="EucharistDTOValidator"/> and <see cref="EucharistUpdateDTOValidator"/>: a valid form passes with and without the optional fields, and each
    /// failing rule gives its catalog message (the person, the date of the holy eucharist, the reconciliation not after it, the optional parents, the shared
    /// register columns).
    /// </summary>
    public class EucharistValidatorTests
    {
        private static void Fill(EucharistDTO input)
        {
            input.FirstName = "Anna";
            input.LastName = "Plan";
            input.EucharistDate = new DateTime(2020, 6, 1, 0, 0, 0, DateTimeKind.Utc);
            input.Place = "Saint Test Church";
            input.MinisterName = "Fr. John Test";
        }

        private static EucharistDTO Eucharist()
        {
            var input = new EucharistDTO();
            Fill(input);
            return input;
        }

        private static string[] Messages(EucharistDTO input)
        {
            return [.. new EucharistDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void Eucharist_ValidNonMemberWithoutParents_IsValid()
        {
            Assert.Empty(Messages(Eucharist()));
        }

        [Fact]
        public void Eucharist_EveryOptionalFieldFilled_IsValid()
        {
            var input = Eucharist();
            input.MemberId = 4;
            input.Code = "E-1";
            input.MiddleName = "Rose";
            input.FatherName = "Peter Plan";
            input.MotherName = "Mary Plan";
            input.ReconciliationDate = new DateTime(2020, 5, 1, 0, 0, 0, DateTimeKind.Utc);
            input.BookNumber = "3";
            input.BookPage = "41";
            input.EntryNumber = "12";
            input.Notations = "Note.";
            input.Remarks = "Remark.";

            Assert.Empty(Messages(input));
        }

        [Fact]
        public void Eucharist_ReconciliationOnTheSameDay_IsValid()
        {
            var input = Eucharist();
            input.ReconciliationDate = input.EucharistDate;

            Assert.Empty(Messages(input));
        }

        [Fact]
        public void Eucharist_ReconciliationAfterTheEucharist_FailsWithItsMessage()
        {
            var input = Eucharist();
            input.ReconciliationDate = new DateTime(2020, 6, 2, 0, 0, 0, DateTimeKind.Utc);

            Assert.Equal([ParishMessages.ReconciliationAfterEucharist], Messages(input));
        }

        [Fact]
        public void Eucharist_NoDate_FailsWithItsMessageOnly()
        {
            var input = Eucharist();
            input.EucharistDate = null;
            input.ReconciliationDate = new DateTime(2020, 6, 2, 0, 0, 0, DateTimeKind.Utc);

            Assert.Equal([ParishMessages.EucharistDateRequired], Messages(input));
        }

        [Fact]
        public void Eucharist_DateInTheFuture_FailsWithItsMessage()
        {
            var input = Eucharist();
            input.EucharistDate = DateTime.UtcNow.Date.AddDays(4);

            Assert.Equal([ParishMessages.EucharistDateInFuture], Messages(input));
        }

        [Fact]
        public void Eucharist_RequiredTextsEmpty_FailWithTheirMessages()
        {
            var input = new EucharistDTO { EucharistDate = new DateTime(2020, 6, 1, 0, 0, 0, DateTimeKind.Utc) };

            Assert.Equal([ParishMessages.SacramentPlaceRequired, ParishMessages.MinisterNameRequired, ParishMessages.FirstNameRequired, ParishMessages.LastNameRequired], Messages(input));
        }

        [Fact]
        public void Eucharist_MemberIdNotPositive_FailsWithItsMessage()
        {
            var input = Eucharist();
            input.MemberId = 0;

            Assert.Equal([ParishMessages.MemberInvalid], Messages(input));
        }

        [Fact]
        public void Eucharist_LongTexts_FailWithTheirMessages()
        {
            var input = Eucharist();
            input.Code = new string('a', SacramentLimits.CodeMaxLength + 1);
            input.LastName = new string('a', SacramentLimits.NameMaxLength + 1);
            input.FatherName = new string('a', SacramentLimits.PersonNameMaxLength + 1);
            input.MotherName = new string('a', SacramentLimits.PersonNameMaxLength + 1);
            input.Remarks = new string('a', SacramentLimits.RemarksMaxLength + 1);

            Assert.Equal([ParishMessages.RemarksTooLong, ParishMessages.PersonNameTooLong, ParishMessages.SacramentPersonNameTooLong, ParishMessages.SacramentPersonNameTooLong, ParishMessages.EucharistCodeTooLong], Messages(input));
        }

        [Fact]
        public void EucharistUpdate_ValidForm_IsValid()
        {
            var input = new EucharistUpdateDTO { Id = 3 };
            Fill(input);

            Assert.True(new EucharistUpdateDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void EucharistUpdate_NoId_FailsWithItsMessage()
        {
            var input = new EucharistUpdateDTO();
            Fill(input);

            var messages = new EucharistUpdateDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage);

            Assert.Equal([ParishMessages.EucharistInvalid], messages);
        }
    }
}
