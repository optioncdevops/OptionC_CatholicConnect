namespace CatholicConnect.Donor.API.Tests.Validators.Registration
{
    /// <summary>
    /// Tests for <see cref="CheckEmailDTOValidator"/> and <see cref="SignUpDTOValidator"/>: a valid input passes and each failing rule gives
    /// its catalog message.
    /// </summary>
    public class RegistrationValidatorTests
    {
        private static SignUpDTO Form(int organizationId = 1047, string email = "user@example.org", string firstName = "First", string lastName = "Last", string password = "N3w!Password", string phoneNumber = "5551234567")
        {
            return new SignUpDTO { OrganizationId = organizationId, Email = email, FirstName = firstName, LastName = lastName, Password = password, PhoneNumber = phoneNumber };
        }

        [Fact]
        public void CheckEmail_ValidInput_IsValid()
        {
            Assert.True(new CheckEmailDTOValidator().Validate(new CheckEmailDTO { OrganizationId = 1047, Email = "user@example.org" }).IsValid);
        }

        [Theory]
        [InlineData(0, "user@example.org", DonorMessages.OrganizationRequired)]
        [InlineData(1047, "", DonorMessages.EmailRequired)]
        [InlineData(1047, "nope", DonorMessages.EmailInvalid)]
        [InlineData(1047, "user@example", DonorMessages.EmailInvalid)]
        [InlineData(1047, "user@example.c", DonorMessages.EmailInvalid)]
        [InlineData(1047, "user name@example.org", DonorMessages.EmailInvalid)]
        [InlineData(1047, "user@@example.org", DonorMessages.EmailInvalid)]
        [InlineData(1047, "user@exa_mple.org", DonorMessages.EmailInvalid)]
        [InlineData(1047, "us\u00e9r@example.org", DonorMessages.EmailInvalid)]
        public void CheckEmail_InvalidInput_FailsWithTheMessage(int organizationId, string email, string message)
        {
            var result = new CheckEmailDTOValidator().Validate(new CheckEmailDTO { OrganizationId = organizationId, Email = email });

            Assert.Equal(message, Assert.Single(result.Errors).ErrorMessage);
        }

        [Theory]
        [InlineData("a@b.co")]
        [InlineData("first.last+tag@mail.example.org")]
        [InlineData("USER_100%@sub-domain.example.info")]
        public void CheckEmail_EdgeValidAddress_IsValid(string email)
        {
            Assert.True(new CheckEmailDTOValidator().Validate(new CheckEmailDTO { OrganizationId = 1047, Email = email }).IsValid);
        }

        [Fact]
        public void SignUp_ValidInput_IsValid()
        {
            Assert.True(new SignUpDTOValidator().Validate(Form()).IsValid);
        }

        [Theory]
        [InlineData("Mary-Ann")]
        [InlineData("O'Brien")]
        [InlineData("St. John")]
        [InlineData("John  Smith")]
        [InlineData("J\u00f6rg")]
        [InlineData("A")]
        public void SignUp_NamesWithoutDigits_AreValid(string name)
        {
            Assert.True(new SignUpDTOValidator().Validate(Form(firstName: name, lastName: name)).IsValid);
        }

        [Theory]
        [InlineData("John3")]
        [InlineData("0John")]
        [InlineData("Jo9hn")]
        public void SignUp_NamesWithDigits_FailWithTheirMessages(string name)
        {
            var result = new SignUpDTOValidator().Validate(Form(firstName: name, lastName: name));

            Assert.Equal([DonorMessages.FirstNameNoDigits, DonorMessages.LastNameNoDigits], result.Errors.Select(error => error.ErrorMessage));
        }

        [Theory]
        [InlineData("", DonorMessages.PhoneNumberRequired)]
        [InlineData("555123456", DonorMessages.PhoneNumberInvalid)]
        [InlineData("55512345678", DonorMessages.PhoneNumberInvalid)]
        [InlineData("(555) 123-4567", DonorMessages.PhoneNumberInvalid)]
        [InlineData("555123456a", DonorMessages.PhoneNumberInvalid)]
        public void SignUp_InvalidPhoneNumber_FailsWithTheMessage(string phoneNumber, string message)
        {
            var result = new SignUpDTOValidator().Validate(Form(phoneNumber: phoneNumber));

            Assert.Equal(message, Assert.Single(result.Errors).ErrorMessage);
        }

        [Fact]
        public void SignUp_MissingNames_FailWithTheirMessages()
        {
            var result = new SignUpDTOValidator().Validate(Form(firstName: string.Empty, lastName: string.Empty));

            Assert.Contains(result.Errors, error => error.ErrorMessage == DonorMessages.FirstNameRequired);
            Assert.Contains(result.Errors, error => error.ErrorMessage == DonorMessages.LastNameRequired);
        }

        [Fact]
        public void SignUp_TooLongNames_FailWithTheirMessages()
        {
            string tooLong = new('a', AuthenticationLimits.NameMaxLength + 1);

            var result = new SignUpDTOValidator().Validate(Form(firstName: tooLong, lastName: tooLong));

            Assert.Contains(result.Errors, error => error.ErrorMessage == DonorMessages.FirstNameTooLong);
            Assert.Contains(result.Errors, error => error.ErrorMessage == DonorMessages.LastNameTooLong);
        }

        [Theory]
        [InlineData("", DonorMessages.PasswordRequired)]
        [InlineData("Sh0rt!", DonorMessages.NewPasswordTooShort)]
        [InlineData("weakpassword", DonorMessages.NewPasswordWeak)]
        public void SignUp_InvalidPassword_FailsWithTheMessage(string password, string message)
        {
            var result = new SignUpDTOValidator().Validate(Form(password: password));

            Assert.Equal(message, Assert.Single(result.Errors).ErrorMessage);
        }

        [Fact]
        public void SignUp_NoOrganization_Fails()
        {
            var result = new SignUpDTOValidator().Validate(Form(organizationId: 0));

            Assert.Equal(DonorMessages.OrganizationRequired, Assert.Single(result.Errors).ErrorMessage);
        }
    }
}
