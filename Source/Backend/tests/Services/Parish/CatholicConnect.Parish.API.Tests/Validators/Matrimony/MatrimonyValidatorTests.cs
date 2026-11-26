namespace CatholicConnect.Parish.API.Tests.Validators.Matrimony
{
    /// <summary>
    /// Tests for <see cref="MatrimonyDTOValidator"/> and <see cref="MatrimonyUpdateDTOValidator"/>: a valid form passes with and without the optional fields, and each
    /// failing rule gives its catalog message (the groom and the bride, not the same member, the date of the marriage, the dates of birth before it, the two
    /// witnesses, the shared register columns).
    /// </summary>
    public class MatrimonyValidatorTests
    {
        private static void Fill(MatrimonyDTO input)
        {
            input.GroomFirstName = "Paul";
            input.GroomLastName = "Plan";
            input.BrideFirstName = "Anna";
            input.BrideLastName = "Test";
            input.MarriageDate = new DateTime(2020, 6, 1, 0, 0, 0, DateTimeKind.Utc);
            input.FirstWitnessName = "Witness One";
            input.SecondWitnessName = "Witness Two";
            input.Place = "Saint Test Church";
            input.MinisterName = "Fr. John Test";
        }

        private static MatrimonyDTO Matrimony()
        {
            var input = new MatrimonyDTO();
            Fill(input);
            return input;
        }

        private static string[] Messages(MatrimonyDTO input)
        {
            return [.. new MatrimonyDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void Matrimony_ValidNonMemberCouple_IsValid()
        {
            Assert.Empty(Messages(Matrimony()));
        }

        [Fact]
        public void Matrimony_EveryOptionalFieldFilled_IsValid()
        {
            var input = Matrimony();
            input.Code = "M-1";
            input.GroomMemberId = 4;
            input.GroomMiddleName = "John";
            input.GroomDateOfBirth = new DateTime(1990, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            input.GroomFatherName = "Peter Plan";
            input.GroomMotherName = "Mary Plan";
            input.BrideMemberId = 5;
            input.BrideMiddleName = "Rose";
            input.BrideDateOfBirth = new DateTime(1992, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            input.BrideFatherName = "Tom Test";
            input.BrideMotherName = "Ann Test";
            input.BookNumber = "3";
            input.BookPage = "41";
            input.EntryNumber = "12";
            input.Notations = "Note.";
            input.Remarks = "Remark.";

            Assert.Empty(Messages(input));
        }

        [Fact]
        public void Matrimony_SameMemberOnBothSides_FailsWithItsMessage()
        {
            var input = Matrimony();
            input.GroomMemberId = 4;
            input.BrideMemberId = 4;

            Assert.Equal([ParishMessages.MatrimonySameMember], Messages(input));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void Matrimony_InvalidMemberIds_FailWithTheMemberMessage(int memberId)
        {
            var input = Matrimony();
            input.GroomMemberId = memberId;
            input.BrideMemberId = memberId - 1;

            Assert.Equal([ParishMessages.MemberInvalid, ParishMessages.MemberInvalid], Messages(input));
        }

        [Fact]
        public void Matrimony_NamesMissing_FailWithTheirMessages()
        {
            var input = Matrimony();
            input.GroomFirstName = string.Empty;
            input.GroomLastName = " ";
            input.BrideFirstName = string.Empty;
            input.BrideLastName = string.Empty;

            Assert.Equal([ParishMessages.GroomFirstNameRequired, ParishMessages.GroomLastNameRequired, ParishMessages.BrideFirstNameRequired, ParishMessages.BrideLastNameRequired], Messages(input));
        }

        [Fact]
        public void Matrimony_NamesTooLong_FailWithTheirMessages()
        {
            var input = Matrimony();
            input.GroomMiddleName = new string('a', SacramentLimits.NameMaxLength + 1);
            input.BrideMotherName = new string('a', SacramentLimits.PersonNameMaxLength + 1);
            input.Code = new string('a', SacramentLimits.CodeMaxLength + 1);

            Assert.Equal([ParishMessages.MatrimonyCodeTooLong, ParishMessages.PersonNameTooLong, ParishMessages.SacramentPersonNameTooLong], Messages(input));
        }

        [Fact]
        public void Matrimony_NoDate_FailsWithItsMessageOnly()
        {
            var input = Matrimony();
            input.MarriageDate = null;
            input.GroomDateOfBirth = new DateTime(2030, 1, 1, 0, 0, 0, DateTimeKind.Utc);

            Assert.Equal([ParishMessages.MarriageDateRequired], Messages(input));
        }

        [Fact]
        public void Matrimony_DateInTheFuture_FailsWithItsMessage()
        {
            var input = Matrimony();
            input.MarriageDate = DateTime.UtcNow.Date.AddDays(3);

            Assert.Equal([ParishMessages.MarriageDateInFuture], Messages(input));
        }

        [Fact]
        public void Matrimony_BirthOnOrAfterTheMarriage_FailsForEachSpouse()
        {
            var input = Matrimony();
            input.GroomDateOfBirth = input.MarriageDate;
            input.BrideDateOfBirth = new DateTime(2021, 1, 1, 0, 0, 0, DateTimeKind.Utc);

            Assert.Equal([ParishMessages.SpouseBirthAfterMarriage, ParishMessages.SpouseBirthAfterMarriage], Messages(input));
        }

        [Fact]
        public void Matrimony_SecondWitnessMissing_FailsWithSecondWitnessRequired()
        {
            var input = Matrimony();
            input.SecondWitnessName = string.Empty;

            Assert.Equal([ParishMessages.SecondWitnessRequired], Messages(input));
        }

        [Fact]
        public void Matrimony_WitnessesMissing_FailWithTheirMessages()
        {
            var input = Matrimony();
            input.FirstWitnessName = string.Empty;
            input.SecondWitnessName = new string('a', SacramentLimits.PersonNameMaxLength + 1);

            Assert.Equal([ParishMessages.FirstWitnessRequired, ParishMessages.SacramentPersonNameTooLong], Messages(input));
        }

        [Fact]
        public void Matrimony_SharedRegisterRules_Apply()
        {
            var input = Matrimony();
            input.Place = string.Empty;
            input.MinisterName = string.Empty;

            Assert.Equal([ParishMessages.SacramentPlaceRequired, ParishMessages.MinisterNameRequired], Messages(input));
        }

        [Fact]
        public void MatrimonyUpdate_ValidWithId_IsValid()
        {
            var input = new MatrimonyUpdateDTO { Id = 3 };
            Fill(input);

            Assert.True(new MatrimonyUpdateDTOValidator().Validate(input).IsValid);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-2)]
        public void MatrimonyUpdate_InvalidId_FailsWithItsMessage(int id)
        {
            var input = new MatrimonyUpdateDTO { Id = id };
            Fill(input);

            Assert.Equal([ParishMessages.MatrimonyInvalid], new MatrimonyUpdateDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage));
        }
    }
}
