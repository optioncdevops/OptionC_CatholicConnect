namespace CatholicConnect.Event.API.Tests.Validators.Participant
{
    /// <summary>
    /// Tests for <see cref="ParticipantSignUpDTOValidator"/> and <see cref="VerifyEmailDTOValidator"/> (decisions P5-2, P5-3): a valid input passes and each failing
    /// rule gives its catalog message.
    /// </summary>
    public class ParticipantValidatorTests
    {
        private static ParticipantSignUpDTO Valid()
        {
            return new ParticipantSignUpDTO
            {
                Email = "grace@example.org",
                Password = "N3w!Password",
                ConfirmPassword = "N3w!Password",
                FirstName = "Grace",
                LastName = "Okafor",
                Phone = "5551234567",
                AddressLine1 = "12 Main Street",
                City = "Springfield",
                ZipCode = "62704",
                CaptchaId = "0123456789abcdef0123456789abcdef",
                CaptchaAnswer = "AB234"
            };
        }

        private static string[] SignUpMessages(ParticipantSignUpDTO input)
        {
            return [.. new ParticipantSignUpDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        private static string[] VerifyMessages(string code)
        {
            return [.. new VerifyEmailDTOValidator().Validate(new VerifyEmailDTO { Code = code }).Errors.Select(error => error.ErrorMessage)];
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("0123456789abcdef0123456789abcdef0")]
        public void SignUp_CaptchaId_IsRequiredAndAtMost32Characters(string? id)
        {
            var input = Valid();
            input.CaptchaId = id;

            Assert.Equal([EventMessages.CaptchaFailed], SignUpMessages(input));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("ABCDEFGHIJK")]
        public void SignUp_CaptchaAnswer_IsRequiredAndAtMostTenCharacters(string? answer)
        {
            var input = Valid();
            input.CaptchaAnswer = answer;

            Assert.Equal([EventMessages.CaptchaFailed], SignUpMessages(input));
        }

        [Fact]
        public void SignUp_CaptchaAnswerOfTheMaximumLength_IsAccepted()
        {
            var input = Valid();
            input.CaptchaAnswer = new string('A', ParticipantLimits.CaptchaAnswerMaxLength);

            Assert.Empty(SignUpMessages(input));
        }

        [Fact]
        public void SignUp_Valid_HasNoError()
        {
            Assert.Empty(SignUpMessages(Valid()));
        }

        [Fact]
        public void SignUp_EveryOptionalFieldFilled_HasNoError()
        {
            var input = Valid();
            input.MiddleName = "Ada";
            input.DateOfBirth = "1990-05-17";
            input.Gender = ParticipantLimits.GenderMax;
            input.AddressLine2 = "Apartment 4";
            input.StateId = 14;
            input.CountryId = 1;

            Assert.Empty(SignUpMessages(input));
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void SignUp_EmailMissing_FailsWithEmailRequired(string email)
        {
            var input = Valid();
            input.Email = email;

            Assert.Equal([EventMessages.ParticipantEmailRequired], SignUpMessages(input));
        }

        [Theory]
        [InlineData("not-an-email")]
        [InlineData("grace@")]
        [InlineData("grace@example")]
        public void SignUp_EmailMalformed_FailsWithEmailInvalid(string email)
        {
            var input = Valid();
            input.Email = email;

            Assert.Equal([EventMessages.ParticipantEmailInvalid], SignUpMessages(input));
        }

        [Fact]
        public void SignUp_EmailOver255_FailsWithEmailInvalid()
        {
            var input = Valid();
            input.Email = new string('a', AuthenticationLimits.EmailMaxLength) + "@example.org";

            Assert.Equal([EventMessages.ParticipantEmailInvalid], SignUpMessages(input));
        }

        [Fact]
        public void SignUp_PasswordMissing_FailsWithPasswordRequired()
        {
            var input = Valid();
            input.Password = string.Empty;
            input.ConfirmPassword = string.Empty;

            Assert.Equal([EventMessages.PasswordRequired], SignUpMessages(input));
        }

        [Fact]
        public void SignUp_PasswordShorterThan8_FailsWithPasswordTooShort()
        {
            var input = Valid();
            input.Password = "Sh0rt!";
            input.ConfirmPassword = "Sh0rt!";

            Assert.Equal([EventMessages.ParticipantPasswordTooShort], SignUpMessages(input));
        }

        [Fact]
        public void SignUp_PasswordLongerThan40_FailsWithPasswordTooLong()
        {
            var input = Valid();
            input.Password = "Aa1!" + new string('x', AuthenticationLimits.PasswordMaxLength);
            input.ConfirmPassword = input.Password;

            Assert.Equal([EventMessages.PasswordTooLong], SignUpMessages(input));
        }

        [Theory]
        [InlineData("nouppercase1!")]
        [InlineData("NOLOWERCASE1!")]
        [InlineData("NoDigits!Here")]
        [InlineData("N0Special1234")]
        public void SignUp_PasswordWeak_FailsWithPasswordWeak(string password)
        {
            var input = Valid();
            input.Password = password;
            input.ConfirmPassword = password;

            Assert.Equal([EventMessages.ParticipantPasswordWeak], SignUpMessages(input));
        }

        [Fact]
        public void SignUp_ConfirmPasswordDiffers_FailsWithPasswordsDoNotMatch()
        {
            var input = Valid();
            input.ConfirmPassword = "Other!Passw0rd";

            Assert.Equal([EventMessages.ParticipantPasswordsDoNotMatch], SignUpMessages(input));
        }

        [Theory]
        [InlineData("")]
        [InlineData("  ")]
        public void SignUp_FirstNameMissing_FailsWithFirstNameRequired(string name)
        {
            var input = Valid();
            input.FirstName = name;

            Assert.Equal([EventMessages.ParticipantFirstNameRequired], SignUpMessages(input));
        }

        [Theory]
        [InlineData("R2D2")]
        [InlineData("<b>x</b>")]
        [InlineData("Bob;DROP TABLE")]
        public void SignUp_NameWithAnOtherCharacter_FailsWithNameInvalid(string name)
        {
            var first = Valid();
            first.FirstName = name;
            var middle = Valid();
            middle.MiddleName = name;
            var last = Valid();
            last.LastName = name;

            Assert.Equal([EventMessages.ParticipantNameInvalid], SignUpMessages(first));
            Assert.Equal([EventMessages.ParticipantNameInvalid], SignUpMessages(middle));
            Assert.Equal([EventMessages.ParticipantNameInvalid], SignUpMessages(last));
        }

        [Theory]
        [InlineData("Mary-Jane")]
        [InlineData("O'Brien")]
        [InlineData("St. John")]
        [InlineData("José")]
        public void SignUp_NameWithLettersSpacesApostropheHyphenPeriod_HasNoError(string name)
        {
            var input = Valid();
            input.FirstName = name;
            input.LastName = name;

            Assert.Empty(SignUpMessages(input));
        }

        [Fact]
        public void SignUp_FirstNameOf51_FailsWithFirstNameTooLong()
        {
            var input = Valid();
            input.FirstName = new string('f', ParticipantLimits.NameMaxLength + 1);

            Assert.Equal([EventMessages.ParticipantFirstNameTooLong], SignUpMessages(input));
        }

        [Fact]
        public void SignUp_FirstNameOf50_HasNoError()
        {
            var input = Valid();
            input.FirstName = new string('f', ParticipantLimits.NameMaxLength);

            Assert.Empty(SignUpMessages(input));
        }

        [Fact]
        public void SignUp_MiddleNameOf51_FailsWithMiddleNameTooLong()
        {
            var input = Valid();
            input.MiddleName = new string('m', ParticipantLimits.NameMaxLength + 1);

            Assert.Equal([EventMessages.ParticipantMiddleNameTooLong], SignUpMessages(input));
        }

        [Theory]
        [InlineData("")]
        [InlineData("  ")]
        public void SignUp_LastNameMissing_FailsWithLastNameRequired(string name)
        {
            var input = Valid();
            input.LastName = name;

            Assert.Equal([EventMessages.ParticipantLastNameRequired], SignUpMessages(input));
        }

        [Fact]
        public void SignUp_LastNameOf51_FailsWithLastNameTooLong()
        {
            var input = Valid();
            input.LastName = new string('l', ParticipantLimits.NameMaxLength + 1);

            Assert.Equal([EventMessages.ParticipantLastNameTooLong], SignUpMessages(input));
        }

        [Theory]
        [InlineData("not-a-date")]
        [InlineData("17/05/1990")]
        [InlineData("2999-01-01")]
        public void SignUp_DateOfBirthInvalidOrInTheFuture_FailsWithDateOfBirthInvalid(string date)
        {
            var input = Valid();
            input.DateOfBirth = date;

            Assert.Equal([EventMessages.ParticipantDateOfBirthInvalid], SignUpMessages(input));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("1990-05-17")]
        public void SignUp_DateOfBirthBlankOrInThePast_HasNoError(string? date)
        {
            var input = Valid();
            input.DateOfBirth = date;

            Assert.Empty(SignUpMessages(input));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(4)]
        [InlineData(-1)]
        public void SignUp_GenderOutsideTheRange_FailsWithGenderInvalid(int gender)
        {
            var input = Valid();
            input.Gender = gender;

            Assert.Equal([EventMessages.ParticipantGenderInvalid], SignUpMessages(input));
        }

        [Theory]
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(3)]
        public void SignUp_GenderInTheRange_HasNoError(int gender)
        {
            var input = Valid();
            input.Gender = gender;

            Assert.Empty(SignUpMessages(input));
        }

        [Fact]
        public void SignUp_WithoutPhoneAndAddress_IsValid()
        {
            var input = Valid();
            input.Phone = null;
            input.AddressLine1 = null;
            input.City = null;
            input.ZipCode = null;

            Assert.Empty(SignUpMessages(input));
        }

        [Theory]
        [InlineData("")]
        [InlineData("  ")]
        public void SignUp_PhoneMissing_IsValid(string phone)
        {
            var input = Valid();
            input.Phone = phone;

            Assert.Empty(SignUpMessages(input));
        }

        [Fact]
        public void SignUp_PhoneOf21_FailsWithPhoneTooLong()
        {
            var input = Valid();
            input.Phone = new string('5', ParticipantLimits.PhoneMaxLength + 1);

            Assert.Equal([EventMessages.ParticipantPhoneTooLong], SignUpMessages(input));
        }

        [Theory]
        [InlineData("")]
        [InlineData("  ")]
        public void SignUp_AddressMissing_IsValid(string line)
        {
            var input = Valid();
            input.AddressLine1 = line;

            Assert.Empty(SignUpMessages(input));
        }

        [Fact]
        public void SignUp_AddressLine1Of101_FailsWithAddressTooLong()
        {
            var input = Valid();
            input.AddressLine1 = new string('a', ParticipantLimits.AddressMaxLength + 1);

            Assert.Equal([EventMessages.ParticipantAddressTooLong], SignUpMessages(input));
        }

        [Fact]
        public void SignUp_AddressLine2Of101_FailsWithAddressTooLong()
        {
            var input = Valid();
            input.AddressLine2 = new string('a', ParticipantLimits.AddressMaxLength + 1);

            Assert.Equal([EventMessages.ParticipantAddressTooLong], SignUpMessages(input));
        }

        [Theory]
        [InlineData("")]
        [InlineData("  ")]
        public void SignUp_CityMissing_IsValid(string city)
        {
            var input = Valid();
            input.City = city;

            Assert.Empty(SignUpMessages(input));
        }

        [Fact]
        public void SignUp_CityOf51_FailsWithCityTooLong()
        {
            var input = Valid();
            input.City = new string('c', ParticipantLimits.CityMaxLength + 1);

            Assert.Equal([EventMessages.ParticipantCityTooLong], SignUpMessages(input));
        }

        [Theory]
        [InlineData("")]
        [InlineData("  ")]
        public void SignUp_ZipCodeMissing_IsValid(string zip)
        {
            var input = Valid();
            input.ZipCode = zip;

            Assert.Empty(SignUpMessages(input));
        }

        [Fact]
        public void SignUp_ZipCodeOf11_FailsWithZipCodeTooLong()
        {
            var input = Valid();
            input.ZipCode = new string('9', ParticipantLimits.ZipCodeMaxLength + 1);

            Assert.Equal([EventMessages.ParticipantZipCodeTooLong], SignUpMessages(input));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-3)]
        public void SignUp_StateNotPositive_FailsWithPlaceInvalid(int stateId)
        {
            var input = Valid();
            input.StateId = stateId;

            Assert.Equal([EventMessages.ParticipantPlaceInvalid], SignUpMessages(input));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-3)]
        public void SignUp_CountryNotPositive_FailsWithPlaceInvalid(int countryId)
        {
            var input = Valid();
            input.CountryId = countryId;

            Assert.Equal([EventMessages.ParticipantPlaceInvalid], SignUpMessages(input));
        }

        [Theory]
        [InlineData("123456")]
        [InlineData("000000")]
        public void VerifyEmail_SixDigits_HasNoError(string code)
        {
            Assert.Empty(VerifyMessages(code));
        }

        [Theory]
        [InlineData("")]
        [InlineData("12345")]
        [InlineData("1234567")]
        [InlineData("12a456")]
        [InlineData("12 456")]
        public void VerifyEmail_NotSixDigits_FailsWithCodeInvalid(string code)
        {
            Assert.Equal([EventMessages.VerificationCodeInvalid], VerifyMessages(code));
        }
    }
}
