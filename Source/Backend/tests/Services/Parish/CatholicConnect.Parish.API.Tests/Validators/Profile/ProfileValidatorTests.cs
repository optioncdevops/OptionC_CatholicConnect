namespace CatholicConnect.Parish.API.Tests.Validators.Profile
{
    /// <summary>
    /// Tests for <see cref="ContactDTOValidator"/> and <see cref="ProfilePhotoDTOValidator"/>: a valid dialog passes, the mailing address rules always
    /// apply, the physical address rules apply only when it differs, the United States zip format applies to that country only, and a photo must be a PNG or
    /// JPEG of at most 1 MB.
    /// </summary>
    public class ProfileValidatorTests
    {
        private static readonly byte[] _png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3];
        private static readonly byte[] _jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 1, 2, 3];

        private static ContactDTO Valid()
        {
            return new ContactDTO { Mobile = "(555) 123-4567", MailingAddressLine1 = "1 Main St", MailingCity = "Springfield", MailingStateId = 5, MailingCountryId = 1, MailingZipCode = "12345-6789", IsPhysicalSameAsMailing = true };
        }

        private static string[] Messages(ContactDTO input)
        {
            return [.. new ContactDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        private static FormFile File(byte[] content, string name)
        {
            return new FormFile(new MemoryStream(content), 0, content.Length, "photo", name);
        }

        private static string[] PhotoMessages(IFormFile? photo)
        {
            return [.. new ProfilePhotoDTOValidator().Validate(new ProfilePhotoDTO { Photo = photo }).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void Contact_MailingOnlyWithTheSamePhysicalAddress_IsValid()
        {
            Assert.Empty(Messages(Valid()));
        }

        [Fact]
        public void Contact_DifferentPhysicalAddressFilled_IsValid()
        {
            var input = Valid();
            input.IsPhysicalSameAsMailing = false;
            input.PhysicalAddressLine1 = "2 Side St";
            input.PhysicalCity = "Shelbyville";
            input.PhysicalCountryId = 2;
            input.PhysicalZipCode = "A1B 2C3";

            Assert.Empty(Messages(input));
        }

        [Theory]
        [InlineData("", "Mobile Number Is Required.")]
        [InlineData("555-1234", "Enter A Valid Mobile Number With At Least 10 Digits.")]
        [InlineData("555123456x", "Enter A Valid Mobile Number With At Least 10 Digits.")]
        public void Contact_MobileMissingOrInvalid_FailsWithItsMessage(string mobile, string message)
        {
            var input = Valid();
            input.Mobile = mobile;

            Assert.Equal([message], Messages(input));
        }

        [Fact]
        public void Contact_MailingRequiredFieldsMissing_ReportEachOne()
        {
            var input = Valid();
            input.MailingAddressLine1 = string.Empty;
            input.MailingCity = string.Empty;
            input.MailingCountryId = 0;
            input.MailingZipCode = string.Empty;

            Assert.Equal([ParishMessages.Address1Required, ParishMessages.CityRequired, ParishMessages.CountryRequired, ParishMessages.ZipRequired], Messages(input));
        }

        [Theory]
        [InlineData("1234")]
        [InlineData("123456")]
        [InlineData("12345-67")]
        public void Contact_UnitedStatesZipInTheWrongFormat_FailsWithZipInvalid(string zip)
        {
            var input = Valid();
            input.MailingZipCode = zip;

            Assert.Equal([ParishMessages.ZipInvalidUnitedStates], Messages(input));
        }

        [Fact]
        public void Contact_OtherCountryZipIsFreeText_IsValid()
        {
            var input = Valid();
            input.MailingCountryId = 2;
            input.MailingZipCode = "A1B 2C3";

            Assert.Empty(Messages(input));
        }

        [Fact]
        public void Contact_PhysicalRequiredFieldsMissingWhenDifferent_ReportEachOne()
        {
            var input = Valid();
            input.IsPhysicalSameAsMailing = false;

            Assert.Equal([ParishMessages.Address1Required, ParishMessages.CityRequired, ParishMessages.CountryRequired, ParishMessages.ZipRequired], Messages(input));
        }

        [Fact]
        public void Contact_PhysicalFieldsIgnoredWhenSame_IsValid()
        {
            var input = Valid();
            input.PhysicalAddressLine1 = new string('a', 500);

            Assert.Empty(Messages(input));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void Contact_MailingStateNotPositive_FailsWithStateInvalid(int stateId)
        {
            var input = Valid();
            input.MailingStateId = stateId;

            Assert.Equal([ParishMessages.StateInvalidValue], Messages(input));
        }

        [Fact]
        public void Contact_FieldsLongerThanTheColumns_FailWithTooLong()
        {
            var input = Valid();
            input.MailingAddressLine1 = new string('a', 151);
            input.MailingCity = new string('c', 51);
            input.MailingZipCode = new string('1', 21);
            input.MailingCountryId = 2;

            Assert.Equal([ParishMessages.AddressTooLong, ParishMessages.CityTooLong, ParishMessages.ZipTooLong], Messages(input));
        }

        [Theory]
        [InlineData("photo.png")]
        [InlineData("Photo.PNG")]
        public void Photo_PngBySignatureAndExtension_IsValid(string name)
        {
            Assert.Empty(PhotoMessages(File(_png, name)));
        }

        [Theory]
        [InlineData("photo.jpg")]
        [InlineData("photo.jpeg")]
        public void Photo_JpegBySignatureAndExtension_IsValid(string name)
        {
            Assert.Empty(PhotoMessages(File(_jpeg, name)));
        }

        [Fact]
        public void Photo_Missing_FailsWithPhotoRequired()
        {
            Assert.Equal([ParishMessages.PhotoRequired], PhotoMessages(null));
            Assert.Equal([ParishMessages.PhotoRequired], PhotoMessages(File([], "photo.png")));
        }

        [Fact]
        public void Photo_LargerThanOneMegabyte_FailsWithPhotoTooLarge()
        {
            byte[] content = new byte[ProfileLimits.PhotoMaxBytes + 1];
            _png.CopyTo(content, 0);

            Assert.Equal([ParishMessages.PhotoTooLarge], PhotoMessages(File(content, "photo.png")));
        }

        [Theory]
        [InlineData("photo.gif")]
        [InlineData("photo.jpg")]
        public void Photo_PngContentWithAnotherExtension_FailsWithPhotoInvalidType(string name)
        {
            Assert.Equal([ParishMessages.PhotoInvalidType], PhotoMessages(File(_png, name)));
        }

        [Fact]
        public void Photo_TextContentWithAPngExtension_FailsWithPhotoInvalidType()
        {
            Assert.Equal([ParishMessages.PhotoInvalidType], PhotoMessages(File([0x3C, 0x73, 0x63, 0x72, 0x69, 0x70, 0x74, 0x3E], "photo.png")));
        }

        [Fact]
        public void SendEmailChangeCode_ValidEmail_IsValid()
        {
            Assert.True(new SendEmailChangeCodeDTOValidator().Validate(new SendEmailChangeCodeDTO { Email = "new@example.org" }).IsValid);
        }

        [Theory]
        [InlineData("", ParishMessages.EmailRequired)]
        [InlineData("not-an-email", ParishMessages.EmailInvalid)]
        public void SendEmailChangeCode_EmailMissingOrInvalid_FailsWithItsMessage(string email, string message)
        {
            string[] messages = [.. new SendEmailChangeCodeDTOValidator().Validate(new SendEmailChangeCodeDTO { Email = email }).Errors.Select(error => error.ErrorMessage)];

            Assert.Equal([message], messages);
        }

        [Fact]
        public void ChangeEmail_EmailAndSixDigitCode_IsValid()
        {
            Assert.True(new ChangeEmailDTOValidator().Validate(new ChangeEmailDTO { Email = "new@example.org", Code = "012345" }).IsValid);
        }

        [Theory]
        [InlineData("", ParishMessages.EmailCodeRequired)]
        [InlineData("12345", ParishMessages.EmailCodeInvalid)]
        [InlineData("1234567", ParishMessages.EmailCodeInvalid)]
        [InlineData("12a456", ParishMessages.EmailCodeInvalid)]
        public void ChangeEmail_CodeMissingOrNotSixDigits_FailsWithItsMessage(string code, string message)
        {
            string[] messages = [.. new ChangeEmailDTOValidator().Validate(new ChangeEmailDTO { Email = "new@example.org", Code = code }).Errors.Select(error => error.ErrorMessage)];

            Assert.Equal([message], messages);
        }

        [Fact]
        public void ChangeEmail_InvalidEmail_FailsWithTheEmailRuleOfTheBase()
        {
            string[] messages = [.. new ChangeEmailDTOValidator().Validate(new ChangeEmailDTO { Email = "x", Code = "123456" }).Errors.Select(error => error.ErrorMessage)];

            Assert.Equal([ParishMessages.EmailInvalid], messages);
        }
    }
}
