namespace CatholicConnect.Institution.API.Tests.Validators.Staff
{
    /// <summary>
    /// Tests for the Staff validators: a valid value and each failing rule with its message.
    /// </summary>
    public class StaffValidatorsTests
    {
        private static StaffDTO Entered()
        {
            return new StaffDTO { PersonSource = (int)StaffSource.Entered, FirstName = "Ada", LastName = "Lee", Email = "ada@example.org", JobRoleId = 3, DateFrom = new DateTime(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc) };
        }

        private static string[] Messages<T>(AbstractValidator<T> validator, T input)
        {
            return [.. validator.Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void StaffDTOValidator_EnteredPerson_IsValid()
        {
            Assert.Empty(Messages(new StaffDTOValidator(), Entered()));
        }

        [Fact]
        public void StaffDTOValidator_PickedPersonWithoutNames_IsValid()
        {
            var input = new StaffDTO { PersonSource = (int)StaffSource.Religious, PersonId = 12, JobRoleId = 3, DateFrom = new DateTime(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc) };

            Assert.Empty(Messages(new StaffDTOValidator(), input));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(2)]
        [InlineData(6)]
        public void StaffDTOValidator_SourceNotChoosable_IsRefused(int source)
        {
            var input = Entered();
            input.PersonSource = source;

            Assert.Contains(StaffMessages.PersonSourceInvalid, Messages(new StaffDTOValidator(), input));
        }

        [Fact]
        public void StaffDTOValidator_PickedPersonMissing_IsRefused()
        {
            var input = Entered();
            input.PersonSource = (int)StaffSource.ParishMember;

            Assert.Contains(StaffMessages.PersonRequired, Messages(new StaffDTOValidator(), input));
        }

        [Fact]
        public void StaffDTOValidator_EnteredPersonWithoutNames_IsRefused()
        {
            var input = Entered();
            input.FirstName = " ";
            input.LastName = null;

            string[] messages = Messages(new StaffDTOValidator(), input);

            Assert.Contains(InstitutionMessages.FirstNameRequired, messages);
            Assert.Contains(InstitutionMessages.LastNameRequired, messages);
        }

        [Fact]
        public void StaffBaseDTOValidator_EachRuleBroken_AnswersItsMessage()
        {
            var input = Entered();
            input.JobRoleId = 0;
            input.DateFrom = null;
            input.Email = "not-an-email";
            input.Phone = new string('1', StaffLimits.PhoneMaxLength + 1);
            input.Notes = new string('n', StaffLimits.NotesMaxLength + 1);
            input.ZipCode = new string('9', StaffLimits.ZipCodeMaxLength + 1);
            input.City = new string('c', StaffLimits.CityMaxLength + 1);
            input.AddressLine1 = new string('a', StaffLimits.AddressLineMaxLength + 1);

            string[] messages = Messages(new StaffDTOValidator(), input);

            Assert.Contains(StaffMessages.JobRoleRequired, messages);
            Assert.Contains(StaffMessages.DateFromRequired, messages);
            Assert.Contains(InstitutionMessages.EmailInvalid, messages);
            Assert.Contains(StaffMessages.PhoneTooLong, messages);
            Assert.Contains(StaffMessages.NotesTooLong, messages);
            Assert.Contains(StaffMessages.ZipCodeTooLong, messages);
            Assert.Contains(StaffMessages.CityTooLong, messages);
            Assert.Contains(StaffMessages.AddressLineTooLong, messages);
        }

        /// <summary>A phone with letters, or with fewer than 10 digits, is refused with the phone message of the institution profile.</summary>
        /// <param name="phone">The phone sent.</param>
        [Theory]
        [InlineData("abcdefghij")]
        [InlineData("555-1234")]
        [InlineData("(555) 123-45x7")]
        public void StaffBaseDTOValidator_PhoneNotValid_IsRefused(string phone)
        {
            var input = Entered();
            input.Phone = phone;

            Assert.Equal([InstitutionProfileMessages.PhoneInvalid], Messages(new StaffDTOValidator(), input));
        }

        /// <summary>A phone of at least 10 digits with the usual separators is accepted.</summary>
        /// <param name="phone">The phone sent.</param>
        [Theory]
        [InlineData("(555) 123-4567")]
        [InlineData("555.123.4567")]
        [InlineData("+1 555 123 4567")]
        public void StaffBaseDTOValidator_PhoneValid_IsAccepted(string phone)
        {
            var input = Entered();
            input.Phone = phone;

            Assert.Empty(Messages(new StaffDTOValidator(), input));
        }

        /// <summary>A zip code that is not 12345 or 12345-6789 is refused for a US (or no) country and accepted for another country.</summary>
        [Fact]
        public void StaffBaseDTOValidator_ZipCode_FollowsTheUnitedStatesFormat()
        {
            var input = Entered();
            input.ZipCode = "ABC12";
            Assert.Equal([InstitutionProfileMessages.ZipInvalidUnitedStates], Messages(new StaffDTOValidator(), input));

            input.CountryId = InstitutionProfileLimits.UnitedStatesCountryId;
            Assert.Equal([InstitutionProfileMessages.ZipInvalidUnitedStates], Messages(new StaffDTOValidator(), input));

            input.CountryId = InstitutionProfileLimits.UnitedStatesCountryId + 1;
            Assert.Empty(Messages(new StaffDTOValidator(), input));

            input.CountryId = null;
            input.ZipCode = "12345-6789";
            Assert.Empty(Messages(new StaffDTOValidator(), input));
        }

        /// <summary>Edit Staff refuses a phone that is not valid too (the shared rules).</summary>
        [Fact]
        public void StaffUpdateDTOValidator_PhoneNotValid_IsRefused()
        {
            var input = new StaffUpdateDTO { Id = 4, FirstName = "Ada", LastName = "Lee", JobRoleId = 3, DateFrom = DateTime.UtcNow.Date, Phone = "call me" };

            Assert.Contains(InstitutionProfileMessages.PhoneInvalid, Messages(new StaffUpdateDTOValidator(), input));
        }

        [Fact]
        public void StaffUpdateDTOValidator_RowAndNamesMissing_IsRefused()
        {
            var input = new StaffUpdateDTO { JobRoleId = 3, DateFrom = new DateTime(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc) };

            string[] messages = Messages(new StaffUpdateDTOValidator(), input);

            Assert.Contains(StaffMessages.StaffRequired, messages);
            Assert.Contains(InstitutionMessages.FirstNameRequired, messages);
        }

        [Fact]
        public void StaffUpdateDTOValidator_DateFromToday_IsValid()
        {
            Assert.Empty(Messages(new StaffUpdateDTOValidator(), new StaffUpdateDTO { Id = 4, FirstName = "Ada", LastName = "Lee", JobRoleId = 3, DateFrom = DateTime.UtcNow.Date }));
        }

        [Fact]
        public void StaffUpdateDTOValidator_DateFromInTheFuture_IsRefused()
        {
            var input = new StaffUpdateDTO { Id = 4, FirstName = "Ada", LastName = "Lee", JobRoleId = 3, DateFrom = DateTime.UtcNow.Date.AddDays(1) };

            Assert.Contains(StaffMessages.DateFromFuture, Messages(new StaffUpdateDTOValidator(), input));
        }

        [Fact]
        public void StaffEndDTOValidator_DateToToday_IsValid()
        {
            Assert.Empty(Messages(new StaffEndDTOValidator(), new StaffEndDTO { Id = 4, DateTo = DateTime.UtcNow.Date }));
        }

        [Fact]
        public void StaffEndDTOValidator_DateToMissingOrFutureOrRowMissing_IsRefused()
        {
            Assert.Contains(StaffMessages.DateToRequired, Messages(new StaffEndDTOValidator(), new StaffEndDTO { Id = 4 }));
            Assert.Contains(StaffMessages.DateToFuture, Messages(new StaffEndDTOValidator(), new StaffEndDTO { Id = 4, DateTo = DateTime.UtcNow.Date.AddDays(2) }));
            Assert.Contains(StaffMessages.StaffRequired, Messages(new StaffEndDTOValidator(), new StaffEndDTO { DateTo = DateTime.UtcNow.Date }));
        }

        [Fact]
        public void StaffSignInAndAdminValidators_RowMissing_IsRefused()
        {
            Assert.Contains(StaffMessages.StaffRequired, Messages(new StaffSignInDTOValidator(), new StaffSignInDTO()));
            Assert.Contains(StaffMessages.StaffRequired, Messages(new StaffAdminDTOValidator(), new StaffAdminDTO()));
            Assert.Empty(Messages(new StaffSignInDTOValidator(), new StaffSignInDTO { Id = 2, CanSignIn = true }));
            Assert.Empty(Messages(new StaffAdminDTOValidator(), new StaffAdminDTO { Id = 2 }));
        }

        [Fact]
        public void StaffQueryDTOValidator_FiltersAndSort_AreChecked()
        {
            Assert.Empty(Messages(new StaffQueryDTOValidator(), new StaffQueryDTO { Status = 1, Source = 5, JobRoleId = 2, SortBy = StaffLimits.SortByDateFrom }));
            Assert.Contains(StaffMessages.StatusInvalid, Messages(new StaffQueryDTOValidator(), new StaffQueryDTO { Status = 3 }));
            Assert.Contains(StaffMessages.SourceInvalid, Messages(new StaffQueryDTOValidator(), new StaffQueryDTO { Source = 6 }));
            Assert.Contains(StaffMessages.SortByInvalid, Messages(new StaffQueryDTOValidator(), new StaffQueryDTO { SortBy = "email" }));
        }

        [Fact]
        public void StaffPersonQueryDTOValidator_ThreeCharacters_IsValid()
        {
            Assert.Empty(Messages(new StaffPersonQueryDTOValidator(), new StaffPersonQueryDTO { PersonSource = 4, Search = "Jon" }));
        }

        [Fact]
        public void StaffPersonQueryDTOValidator_FewerThanThreeCharactersOrSourceNotPickable_IsRefused()
        {
            Assert.Contains(StaffMessages.PersonSearchTooShort, Messages(new StaffPersonQueryDTOValidator(), new StaffPersonQueryDTO { PersonSource = 4, Search = "Jo" }));
            Assert.Contains(StaffMessages.PersonSearchTooShort, Messages(new StaffPersonQueryDTOValidator(), new StaffPersonQueryDTO { PersonSource = 4, Search = " Jo " }));
            Assert.Contains(StaffMessages.PersonSourceInvalid, Messages(new StaffPersonQueryDTOValidator(), new StaffPersonQueryDTO { PersonSource = 1, Search = "Jon" }));
        }
    }
}
