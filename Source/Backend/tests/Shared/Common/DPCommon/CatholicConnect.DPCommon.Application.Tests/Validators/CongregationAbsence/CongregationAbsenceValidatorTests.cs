namespace CatholicConnect.DPCommon.Application.Tests.Validators.CongregationAbsence
{
    /// <summary>
    /// Tests for the absence validators (<see cref="CongregationAbsenceDTOValidator"/>, <see cref="CongregationAbsenceUpdateDTOValidator"/>,
    /// <see cref="CongregationAbsenceReturnDTOValidator"/>): valid forms pass and each failing rule gives its catalog message.
    /// </summary>
    public class CongregationAbsenceValidatorTests
    {
        private static readonly DateTime _start = new(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        private readonly CongregationAbsenceDTOValidator _add = new();
        private readonly CongregationAbsenceUpdateDTOValidator _update = new();
        private readonly CongregationAbsenceReturnDTOValidator _return = new();

        private static CongregationAbsenceDTO Valid()
        {
            return new CongregationAbsenceDTO { MemberId = 4, AbsencePurposeId = 1, CountryId = 2, City = "Rome", StartDate = _start };
        }

        private string Single(CongregationAbsenceDTO input)
        {
            return Assert.Single(_add.Validate(input).Errors).ErrorMessage;
        }

        [Fact]
        public void Validate_ValidForms_Pass()
        {
            var full = Valid();
            full.HostInstitution = new string('h', CongregationLimits.HostInstitutionMaxLength);
            full.AddressAbroad = "Via Roma 1";
            full.ContactPhone = "0000000000";
            full.ContactEmail = "host@example.org";
            full.ExpectedReturnDate = _start.AddDays(10);
            full.ReturnDate = _start.AddDays(12);

            Assert.True(_add.Validate(Valid()).IsValid);
            Assert.True(_add.Validate(full).IsValid);
            Assert.True(_update.Validate(new CongregationAbsenceUpdateDTO { Id = 5, AbsencePurposeId = 1, CountryId = 2, City = "Rome", StartDate = _start }).IsValid);
            Assert.True(_return.Validate(new CongregationAbsenceReturnDTO { Id = 5, ReturnDate = _start }).IsValid);
        }

        [Fact]
        public void Validate_MissingFields_FailWithTheirMessages()
        {
            var member = Valid();
            member.MemberId = 0;
            var purpose = Valid();
            purpose.AbsencePurposeId = 0;
            var country = Valid();
            country.CountryId = 0;
            var city = Valid();
            city.City = "";
            var start = Valid();
            start.StartDate = null;

            Assert.Equal(DPCommonMessages.MemberRequired, Single(member));
            Assert.Equal(DPCommonMessages.PurposeRequired, Single(purpose));
            Assert.Equal(DPCommonMessages.CountryRequired, Single(country));
            Assert.Equal(DPCommonMessages.CityRequired, Single(city));
            Assert.Equal(DPCommonMessages.StartDateRequired, Single(start));
            Assert.Equal(DPCommonMessages.SelectionInvalid, Assert.Single(_update.Validate(new CongregationAbsenceUpdateDTO { AbsencePurposeId = 1, CountryId = 2, City = "Rome", StartDate = _start }).Errors).ErrorMessage);
        }

        [Fact]
        public void Validate_TextsAndEmail_Fail()
        {
            var cityLong = Valid();
            cityLong.City = new string('c', CongregationLimits.CityMaxLength + 1);
            var host = Valid();
            host.HostInstitution = new string('h', CongregationLimits.HostInstitutionMaxLength + 1);
            var address = Valid();
            address.AddressAbroad = new string('a', CongregationLimits.AddressMaxLength + 1);
            var phone = Valid();
            phone.ContactPhone = new string('1', CongregationLimits.PhoneMaxLength + 1);
            var email = Valid();
            email.ContactEmail = "not-an-email";
            var notes = Valid();
            notes.Notes = new string('n', CongregationLimits.NotesMaxLength + 1);

            Assert.Equal(DPCommonMessages.CityTooLong, Single(cityLong));
            Assert.Equal(DPCommonMessages.HostInstitutionTooLong, Single(host));
            Assert.Equal(DPCommonMessages.AddressAbroadTooLong, Single(address));
            Assert.Equal(DPCommonMessages.PhoneTooLong, Single(phone));
            Assert.Equal(DPCommonMessages.EmailInvalid, Single(email));
            Assert.Equal(DPCommonMessages.RequestNotesTooLong, Single(notes));
        }

        /// <summary>
        /// A phone with a letter or a character other than digits, spaces, +, (, ), - and dots fails with PhoneInvalid (QA: the phone format was not checked).
        /// </summary>
        /// <param name="value">The phone.</param>
        [Theory]
        [InlineData("555-CALL")]
        [InlineData("555#0100")]
        [InlineData("call me")]
        public void Validate_PhoneWithInvalidCharacters_FailsWithPhoneInvalid(string value)
        {
            var input = Valid();
            input.ContactPhone = value;

            Assert.Equal(DPCommonMessages.PhoneInvalid, Single(input));
        }

        /// <summary>
        /// A formatted phone (digits with spaces, +, (, ), - or dots) passes.
        /// </summary>
        /// <param name="value">The phone.</param>
        [Theory]
        [InlineData("+1 (410) 555-0100")]
        [InlineData("410.555.0100")]
        [InlineData("5550100")]
        public void Validate_FormattedPhone_Passes(string value)
        {
            var input = Valid();
            input.ContactPhone = value;

            Assert.True(_add.Validate(input).IsValid);
        }

        [Fact]
        public void Validate_Dates_Fail()
        {
            var expected = Valid();
            expected.ExpectedReturnDate = _start.AddDays(-1);
            var returned = Valid();
            returned.ReturnDate = _start.AddDays(-1);
            var future = Valid();
            future.ReturnDate = DateTime.UtcNow.Date.AddDays(3);

            Assert.Equal(DPCommonMessages.ExpectedReturnBeforeStart, Single(expected));
            Assert.Equal(DPCommonMessages.ReturnBeforeStart, Single(returned));
            Assert.Equal(DPCommonMessages.ReturnDateInFuture, Single(future));
        }

        [Fact]
        public void Validate_ReturnRules_Fail()
        {
            Assert.Equal(DPCommonMessages.ReturnDateRequired, Assert.Single(_return.Validate(new CongregationAbsenceReturnDTO { Id = 5 }).Errors).ErrorMessage);
            Assert.Equal(DPCommonMessages.ReturnDateInFuture, Assert.Single(_return.Validate(new CongregationAbsenceReturnDTO { Id = 5, ReturnDate = DateTime.UtcNow.Date.AddDays(3) }).Errors).ErrorMessage);
            Assert.Equal(DPCommonMessages.SelectionInvalid, Assert.Single(_return.Validate(new CongregationAbsenceReturnDTO { ReturnDate = _start }).Errors).ErrorMessage);
        }
    }
}
