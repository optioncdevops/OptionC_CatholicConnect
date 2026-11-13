namespace CatholicConnect.Parish.API.Tests.Validators.Baptism
{
    /// <summary>
    /// Tests for <see cref="BaptismDTOValidator"/> and <see cref="BaptismUpdateDTOValidator"/>: a valid form passes for a member and for a non-member, and each
    /// failing rule gives its catalog message (the person, the gender, the parents, the Christian name, the dates, the godparents, the shared register columns).
    /// </summary>
    public class BaptismValidatorTests
    {
        private static void Fill(BaptismDTO input)
        {
            input.FirstName = "Anna";
            input.LastName = "Plan";
            input.Gender = 1;
            input.DateOfBirth = new DateTime(2020, 5, 1, 0, 0, 0, DateTimeKind.Utc);
            input.FatherName = "Peter Plan";
            input.MotherName = "Mary Plan";
            input.BaptismName = "Anna Maria";
            input.BaptismDate = new DateTime(2020, 6, 1, 0, 0, 0, DateTimeKind.Utc);
            input.Place = "Saint Test Church";
            input.MinisterName = "Fr. John Test";
            input.GodfatherName = "John Sponsor";
        }

        private static BaptismDTO Baptism()
        {
            var input = new BaptismDTO();
            Fill(input);
            return input;
        }

        private static string[] Messages(BaptismDTO input)
        {
            return [.. new BaptismDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void Baptism_ValidNonMember_IsValid()
        {
            Assert.Empty(Messages(Baptism()));
        }

        [Fact]
        public void Baptism_EveryOptionalFieldFilled_IsValid()
        {
            var input = Baptism();
            input.MemberId = 4;
            input.Code = "B-1";
            input.MiddleName = "Rose";
            input.PlaceOfBirth = "Testville";
            input.GodmotherName = "Martha Sponsor";
            input.BookNumber = "3";
            input.BookPage = "41";
            input.EntryNumber = "12";
            input.Notations = "Confirmed 2035.";
            input.Remarks = "Private baptism.";

            Assert.Empty(Messages(input));
        }

        [Fact]
        public void Baptism_OnlyAGodmother_IsValid()
        {
            var input = Baptism();
            input.GodfatherName = null;
            input.GodmotherName = "Martha Sponsor";

            Assert.Empty(Messages(input));
        }

        [Fact]
        public void Baptism_NoGodparent_FailsWithItsMessage()
        {
            var input = Baptism();
            input.GodfatherName = " ";
            input.GodmotherName = null;

            Assert.Equal([ParishMessages.GodparentRequired], Messages(input));
        }

        [Fact]
        public void Baptism_RequiredTextsEmpty_FailWithTheirMessages()
        {
            var input = new BaptismDTO { Gender = 0, BaptismDate = new DateTime(2020, 6, 1, 0, 0, 0, DateTimeKind.Utc), GodfatherName = "John" };

            Assert.Equal([ParishMessages.SacramentPlaceRequired, ParishMessages.MinisterNameRequired, ParishMessages.FirstNameRequired, ParishMessages.LastNameRequired, ParishMessages.FatherNameRequired, ParishMessages.MotherNameRequired, ParishMessages.BaptismNameRequired], Messages(input));
        }

        [Fact]
        public void Baptism_NoGenderOrAnInvalidOne_FailsWithItsMessage()
        {
            var input = Baptism();
            input.Gender = null;
            Assert.Equal([ParishMessages.GenderRequired], Messages(input));

            input.Gender = 2;
            Assert.Equal([ParishMessages.GenderRequired], Messages(input));
        }

        [Fact]
        public void Baptism_MemberIdNotPositive_FailsWithItsMessage()
        {
            var input = Baptism();
            input.MemberId = 0;

            Assert.Equal([ParishMessages.MemberInvalid], Messages(input));
        }

        [Fact]
        public void Baptism_NoBaptismDate_FailsWithItsMessage()
        {
            var input = Baptism();
            input.BaptismDate = null;

            Assert.Equal([ParishMessages.BaptismDateRequired], Messages(input));
        }

        [Fact]
        public void Baptism_DatesInTheFuture_FailWithTheirMessages()
        {
            var input = Baptism();
            input.DateOfBirth = DateTime.UtcNow.Date.AddDays(3);
            input.BaptismDate = DateTime.UtcNow.Date.AddDays(4);

            Assert.Equal([ParishMessages.DateOfBirthInFuture, ParishMessages.BaptismDateInFuture], Messages(input));
        }

        [Fact]
        public void Baptism_BaptismBeforeBirth_FailsWithItsMessage()
        {
            var input = Baptism();
            input.BaptismDate = new DateTime(2020, 4, 30, 0, 0, 0, DateTimeKind.Utc);

            Assert.Equal([ParishMessages.BaptismBeforeBirth], Messages(input));
        }

        [Fact]
        public void Baptism_NoDateOfBirth_AnyPastBaptismDateIsValid()
        {
            var input = Baptism();
            input.DateOfBirth = null;
            input.BaptismDate = new DateTime(1950, 1, 1, 0, 0, 0, DateTimeKind.Utc);

            Assert.Empty(Messages(input));
        }

        [Fact]
        public void Baptism_LongTexts_FailWithTheirMessages()
        {
            var input = Baptism();
            input.Code = new string('a', SacramentLimits.CodeMaxLength + 1);
            input.FirstName = new string('a', SacramentLimits.NameMaxLength + 1);
            input.PlaceOfBirth = new string('a', SacramentLimits.PersonNameMaxLength + 1);
            input.FatherName = new string('a', SacramentLimits.PersonNameMaxLength + 1);
            input.BaptismName = new string('a', SacramentLimits.NameMaxLength + 1);
            input.GodfatherName = new string('a', SacramentLimits.PersonNameMaxLength + 1);

            Assert.Equal([ParishMessages.PersonNameTooLong, ParishMessages.BaptismCodeTooLong, ParishMessages.PlaceOfBirthTooLong, ParishMessages.SacramentPersonNameTooLong, ParishMessages.BaptismNameTooLong, ParishMessages.SacramentPersonNameTooLong], Messages(input));
        }

        [Fact]
        public void Baptism_LongRegisterColumns_FailWithTheirMessages()
        {
            var input = Baptism();
            input.Place = new string('a', SacramentLimits.PersonNameMaxLength + 1);
            input.MinisterName = new string('a', SacramentLimits.PersonNameMaxLength + 1);
            input.BookNumber = new string('a', SacramentLimits.BookMaxLength + 1);
            input.BookPage = new string('a', SacramentLimits.BookMaxLength + 1);
            input.EntryNumber = new string('a', SacramentLimits.BookMaxLength + 1);
            input.Notations = new string('a', SacramentLimits.NotationsMaxLength + 1);
            input.Remarks = new string('a', SacramentLimits.RemarksMaxLength + 1);

            Assert.Equal([ParishMessages.RegisterPlaceTooLong, ParishMessages.SacramentPersonNameTooLong, ParishMessages.RegisterBookTooLong, ParishMessages.RegisterBookTooLong, ParishMessages.RegisterBookTooLong, ParishMessages.NotationsTooLong, ParishMessages.RemarksTooLong], Messages(input));
        }

        [Fact]
        public void BaptismUpdate_ValidForm_IsValid()
        {
            var input = new BaptismUpdateDTO { Id = 3 };
            Fill(input);

            Assert.True(new BaptismUpdateDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void BaptismUpdate_NoId_FailsWithItsMessage()
        {
            var input = new BaptismUpdateDTO();
            Fill(input);

            var messages = new BaptismUpdateDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage);

            Assert.Equal([ParishMessages.BaptismInvalid], messages);
        }
    }
}
