namespace CatholicConnect.DPCommon.Application.Tests.Validators.CongregationHouse
{
    /// <summary>
    /// Tests for <see cref="CongregationHouseDTOValidator"/> and <see cref="CongregationHouseUpdateDTOValidator"/> over the shared
    /// <see cref="CongregationHouseFieldsDTOValidator"/>: valid forms pass and each failing rule gives its catalog message.
    /// </summary>
    public class CongregationHouseValidatorTests
    {
        private readonly CongregationHouseDTOValidator _add = new();
        private readonly CongregationHouseUpdateDTOValidator _update = new();

        private static CongregationHouseDTO Valid()
        {
            return new CongregationHouseDTO { PresenceId = 3, Name = "St Joseph Convent", HouseTypeId = 1 };
        }

        private string Single(CongregationHouseDTO input)
        {
            return Assert.Single(_add.Validate(input).Errors).ErrorMessage;
        }

        [Fact]
        public void Validate_Minimal_Passes()
        {
            Assert.True(_add.Validate(Valid()).IsValid);
            Assert.True(_update.Validate(new CongregationHouseUpdateDTO { Id = 4, Name = "St Joseph Convent", HouseTypeId = 1 }).IsValid);
        }

        [Fact]
        public void Validate_EveryField_Passes()
        {
            var input = Valid();
            input.ParishId = 8;
            input.BishopConsentOn = new DateTime(1950, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            input.EstablishedOn = new DateTime(1951, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            input.ClosedOn = new DateTime(1951, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            input.AddressLine1 = new string('a', CongregationLimits.AddressMaxLength);
            input.AddressLine2 = "Suite 2";
            input.City = new string('c', CongregationLimits.CityMaxLength);
            input.StateId = 5;
            input.ZipCode = new string('1', CongregationLimits.ZipMaxLength);
            input.CountryId = 1;
            input.Phone = new string('2', CongregationLimits.PhoneMaxLength);
            input.Email = "house@example.org";
            input.Notes = new string('n', CongregationLimits.NotesMaxLength);

            Assert.True(_add.Validate(input).IsValid);
        }

        [Fact]
        public void Validate_NoPresenceOrNoId_Fails()
        {
            var input = Valid();
            input.PresenceId = 0;

            Assert.Equal(DPCommonMessages.CongregationRequired, Single(input));
            Assert.Equal(DPCommonMessages.SelectionInvalid, Assert.Single(_update.Validate(new CongregationHouseUpdateDTO { Name = "A", HouseTypeId = 1 }).Errors).ErrorMessage);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void Validate_NoName_FailsWithRequired(string name)
        {
            var input = Valid();
            input.Name = name;

            Assert.Equal(DPCommonMessages.HouseNameRequired, Single(input));
        }

        [Fact]
        public void Validate_NameTooLong_Fails()
        {
            var input = Valid();
            input.Name = new string('a', CongregationLimits.HouseNameMaxLength + 1);

            Assert.Equal(DPCommonMessages.HouseNameTooLong, Single(input));
        }

        [Fact]
        public void Validate_NoHouseType_Fails()
        {
            var input = Valid();
            input.HouseTypeId = 0;

            Assert.Equal(DPCommonMessages.HouseTypeRequired, Single(input));
        }

        [Fact]
        public void Validate_InvalidIdentifiers_FailWithTheirMessages()
        {
            var parish = Valid();
            parish.ParishId = 0;
            var state = Valid();
            state.StateId = -1;
            var country = Valid();
            country.CountryId = 0;

            Assert.Equal(DPCommonMessages.SelectionInvalid, Single(parish));
            Assert.Equal(DPCommonMessages.SelectionInvalid, Single(state));
            Assert.Equal(DPCommonMessages.CountryInvalid, Single(country));
        }

        [Fact]
        public void Validate_DatesInTheFutureOrOutOfOrder_FailWithTheirMessages()
        {
            var consent = Valid();
            consent.BishopConsentOn = DateTime.UtcNow.AddDays(3);
            var established = Valid();
            established.EstablishedOn = DateTime.UtcNow.AddDays(3);
            var closed = Valid();
            closed.EstablishedOn = new DateTime(2000, 1, 2, 0, 0, 0, DateTimeKind.Utc);
            closed.ClosedOn = new DateTime(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc);

            Assert.Equal(DPCommonMessages.BishopConsentOnInFuture, Single(consent));
            Assert.Equal(DPCommonMessages.EstablishedOnInFuture, Single(established));
            Assert.Equal(DPCommonMessages.HouseClosedBeforeEstablished, Single(closed));
        }

        [Fact]
        public void Validate_TextsTooLongOrInvalid_FailWithTheirMessages()
        {
            var address = Valid();
            address.AddressLine2 = new string('a', CongregationLimits.AddressMaxLength + 1);
            var city = Valid();
            city.City = new string('c', CongregationLimits.CityMaxLength + 1);
            var zip = Valid();
            zip.ZipCode = new string('1', CongregationLimits.ZipMaxLength + 1);
            var phone = Valid();
            phone.Phone = new string('2', CongregationLimits.PhoneMaxLength + 1);
            var email = Valid();
            email.Email = "no-at-sign";
            var notes = Valid();
            notes.Notes = new string('n', CongregationLimits.NotesMaxLength + 1);

            Assert.Equal(DPCommonMessages.AddressTooLong, Single(address));
            Assert.Equal(DPCommonMessages.CityTooLong, Single(city));
            Assert.Equal(DPCommonMessages.HouseZipTooLong, Single(zip));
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
            input.Phone = value;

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
            input.Phone = value;

            Assert.True(_add.Validate(input).IsValid);
        }
    }
}
