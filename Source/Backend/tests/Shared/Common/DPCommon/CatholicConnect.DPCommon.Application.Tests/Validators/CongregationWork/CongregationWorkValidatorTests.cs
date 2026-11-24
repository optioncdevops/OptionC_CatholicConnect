namespace CatholicConnect.DPCommon.Application.Tests.Validators.CongregationWork
{
    /// <summary>
    /// Tests for <see cref="CongregationWorkDTOValidator"/> and <see cref="CongregationWorkUpdateDTOValidator"/> over the shared
    /// <see cref="CongregationWorkFieldsDTOValidator"/>: valid forms pass and each failing rule gives its catalog message.
    /// </summary>
    public class CongregationWorkValidatorTests
    {
        private readonly CongregationWorkDTOValidator _add = new();
        private readonly CongregationWorkUpdateDTOValidator _update = new();

        private static CongregationWorkDTO Valid()
        {
            return new CongregationWorkDTO { PresenceId = 3, Name = "St Joseph School", WorkTypeId = 1 };
        }

        private string Single(CongregationWorkDTO input)
        {
            return Assert.Single(_add.Validate(input).Errors).ErrorMessage;
        }

        [Fact]
        public void Validate_Minimal_Passes()
        {
            Assert.True(_add.Validate(Valid()).IsValid);
            Assert.True(_update.Validate(new CongregationWorkUpdateDTO { Id = 4, Name = "St Joseph School", WorkTypeId = 1 }).IsValid);
        }

        [Fact]
        public void Validate_EveryField_Passes()
        {
            var input = Valid();
            input.ParishId = 8;
            input.ParishInstitutionId = 9;
            input.StartedOn = new DateTime(1950, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            input.EndedOn = new DateTime(1950, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            input.AddressLine1 = new string('a', CongregationLimits.AddressMaxLength);
            input.City = new string('c', CongregationLimits.CityMaxLength);
            input.StateId = 5;
            input.ZipCode = new string('1', CongregationLimits.ZipMaxLength);
            input.CountryId = 1;
            input.Phone = new string('2', CongregationLimits.PhoneMaxLength);
            input.Email = "school@example.org";
            input.Website = "https://school.example.org";
            input.Notes = new string('n', CongregationLimits.NotesMaxLength);

            Assert.True(_add.Validate(input).IsValid);
        }

        [Fact]
        public void Validate_NoPresenceOrNoId_Fails()
        {
            var input = Valid();
            input.PresenceId = 0;

            Assert.Equal(DPCommonMessages.CongregationRequired, Single(input));
            Assert.Equal(DPCommonMessages.SelectionInvalid, Assert.Single(_update.Validate(new CongregationWorkUpdateDTO { Name = "A", WorkTypeId = 1 }).Errors).ErrorMessage);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void Validate_NoName_FailsWithRequired(string name)
        {
            var input = Valid();
            input.Name = name;

            Assert.Equal(DPCommonMessages.WorkNameRequired, Single(input));
        }

        [Fact]
        public void Validate_NameTooLongOrNoType_Fails()
        {
            var name = Valid();
            name.Name = new string('a', CongregationLimits.WorkNameMaxLength + 1);
            var type = Valid();
            type.WorkTypeId = 0;

            Assert.Equal(DPCommonMessages.WorkNameTooLong, Single(name));
            Assert.Equal(DPCommonMessages.WorkTypeRequired, Single(type));
        }

        [Fact]
        public void Validate_InvalidIdentifiers_FailWithTheirMessages()
        {
            var parish = Valid();
            parish.ParishId = 0;
            var institution = Valid();
            institution.ParishInstitutionId = -1;
            var state = Valid();
            state.StateId = 0;
            var country = Valid();
            country.CountryId = 0;

            Assert.Equal(DPCommonMessages.SelectionInvalid, Single(parish));
            Assert.Equal(DPCommonMessages.SelectionInvalid, Single(institution));
            Assert.Equal(DPCommonMessages.SelectionInvalid, Single(state));
            Assert.Equal(DPCommonMessages.CountryInvalid, Single(country));
        }

        [Fact]
        public void Validate_DatesInTheFutureOrOutOfOrder_FailWithTheirMessages()
        {
            var started = Valid();
            started.StartedOn = DateTime.UtcNow.AddDays(3);
            var ended = Valid();
            ended.StartedOn = new DateTime(2000, 1, 2, 0, 0, 0, DateTimeKind.Utc);
            ended.EndedOn = new DateTime(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc);

            Assert.Equal(DPCommonMessages.WorkStartedOnInFuture, Single(started));
            Assert.Equal(DPCommonMessages.WorkEndedBeforeStarted, Single(ended));
        }

        [Theory]
        [InlineData("school.example.org")]
        [InlineData("ftp://school.example.org")]
        public void Validate_WebsiteNotHttp_Fails(string website)
        {
            var input = Valid();
            input.Website = website;

            Assert.Equal(DPCommonMessages.WebsiteInvalid, Single(input));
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
            var website = Valid();
            website.Website = "https://" + new string('w', CongregationLimits.WebsiteMaxLength);
            var notes = Valid();
            notes.Notes = new string('n', CongregationLimits.NotesMaxLength + 1);

            Assert.Equal(DPCommonMessages.AddressTooLong, Single(address));
            Assert.Equal(DPCommonMessages.CityTooLong, Single(city));
            Assert.Equal(DPCommonMessages.HouseZipTooLong, Single(zip));
            Assert.Equal(DPCommonMessages.PhoneTooLong, Single(phone));
            Assert.Equal(DPCommonMessages.EmailInvalid, Single(email));
            Assert.Equal(DPCommonMessages.WebsiteInvalid, Single(website));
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
