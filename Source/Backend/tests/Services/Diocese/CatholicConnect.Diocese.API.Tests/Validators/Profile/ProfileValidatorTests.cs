namespace CatholicConnect.Diocese.API.Tests.Validators.Profile
{
    /// <summary>
    /// Tests for <see cref="ContactDTOValidator"/> and <see cref="ProfilePhotoDTOValidator"/>: a valid dialog passes, the address rules always apply, the mailing address rules apply
    /// only when it differs from the address, the mobile and zip code formats equal the ones of the Pastors and Staff forms, and a photo must be a PNG or JPEG of at most 1 MB.
    /// </summary>
    public class ProfileValidatorTests
    {
        private static readonly byte[] _png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3];
        private static readonly byte[] _jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 1, 2, 3];

        private static ContactDTO Valid()
        {
            return new ContactDTO { Mobile = "(555) 123-4567", AddressLine1 = "1 Main St", City = "Springfield", StateId = 5, CountryId = 1, ZipCode = "12345-6789", MailingSameAsAddress = true };
        }

        private static string[] Messages(ContactDTO input)
        {
            return [.. new ContactDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        private static FormFile File(byte[] content, string name)
        {
            return new FormFile(new MemoryStream(content), 0, content.Length, "image", name);
        }

        private static string[] PhotoMessages(IFormFile? image)
        {
            return [.. new ProfilePhotoDTOValidator().Validate(new ProfilePhotoDTO { Image = image }).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void Contact_AddressOnlyWithTheSameMailingAddress_IsValid()
        {
            Assert.Empty(Messages(Valid()));
        }

        [Fact]
        public void Contact_DifferentMailingAddressFilled_IsValid()
        {
            var input = Valid();
            input.MailingSameAsAddress = false;
            input.MailingAddressLine1 = "2 Side St";
            input.MailingCity = "Shelbyville";
            input.MailingStateId = 6;
            input.MailingCountryId = 1;
            input.MailingZipCode = "54321";

            Assert.Empty(Messages(input));
        }

        [Fact]
        public void Contact_MailingFieldsAreIgnoredWhenTheMailingAddressIsTheAddress_IsValid()
        {
            var input = Valid();
            input.MailingAddressLine1 = new string('x', ProfileLimits.AddressMaxLength + 1);

            Assert.Empty(Messages(input));
        }

        [Theory]
        [InlineData("", "Mobile Number Is Required.")]
        [InlineData("555-1234", "Please Enter Minimum 10 Digits.")]
        [InlineData("5551234567", "Please Enter Minimum 10 Digits.")]
        public void Contact_MobileMissingOrNotInTheFormOfTheOtherForms_FailsWithItsMessage(string mobile, string message)
        {
            var input = Valid();
            input.Mobile = mobile;

            Assert.Equal([message], Messages(input));
        }

        [Fact]
        public void Contact_AddressLine1Missing_FailsWithAddressLine1Required()
        {
            var input = Valid();
            input.AddressLine1 = " ";

            Assert.Equal([DioceseMessages.AddressLine1Required], Messages(input));
        }

        [Fact]
        public void Contact_AddressLinesAtTheColumnSize_AreValidAndOneMoreFails()
        {
            var input = Valid();
            input.AddressLine1 = new string('a', ProfileLimits.AddressMaxLength);
            input.AddressLine2 = new string('b', ProfileLimits.AddressMaxLength);
            Assert.Empty(Messages(input));

            input.AddressLine1 += "a";
            input.AddressLine2 += "b";

            Assert.Equal([DioceseMessages.AddressTooLong, DioceseMessages.AddressTooLong], Messages(input));
        }

        [Fact]
        public void Contact_CityMissingOrTooLong_FailsWithItsMessage()
        {
            var input = Valid();
            input.City = string.Empty;
            Assert.Equal([DioceseMessages.CityRequired], Messages(input));

            input.City = new string('c', ProfileLimits.CityMaxLength + 1);
            Assert.Equal([DioceseMessages.CityTooLong], Messages(input));
        }

        [Fact]
        public void Contact_CountryMissing_FailsWithCountryRequired()
        {
            var input = Valid();
            input.CountryId = 0;

            Assert.Equal([DioceseMessages.CountryRequired], Messages(input));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-4)]
        public void Contact_StateNotPositive_FailsWithStateRequired(int stateId)
        {
            var input = Valid();
            input.StateId = stateId;

            Assert.Equal([DioceseMessages.StateRequired], Messages(input));
        }

        [Fact]
        public void Contact_NoState_IsLeftToTheProcedureBecauseOnlyTheCountryKnowsIfStatesExist()
        {
            var input = Valid();
            input.StateId = null;

            Assert.Empty(Messages(input));
        }

        [Theory]
        [InlineData("", "Zip Code Is Required.")]
        [InlineData("1234", "Enter A Valid Zip Code.")]
        [InlineData("12345-67", "Enter A Valid Zip Code.")]
        [InlineData("ABCDE", "Enter A Valid Zip Code.")]
        [InlineData("12345-67890", "Enter A Valid Zip Code.")]
        public void Contact_ZipCodeMissingOrInvalid_FailsWithItsMessage(string zip, string message)
        {
            var input = Valid();
            input.ZipCode = zip;

            Assert.Equal([message], Messages(input));
        }

        [Fact]
        public void Contact_DifferentMailingAddressIncomplete_FailsWithEachMailingMessage()
        {
            var input = new ContactDTO { Mobile = "(555) 123-4567", AddressLine1 = "1 Main St", City = "Springfield", StateId = 5, CountryId = 1, ZipCode = "12345", MailingSameAsAddress = false };

            string[] messages = Messages(input);

            Assert.Contains(DioceseMessages.ProfileMailingAddressLine1Required, messages);
            Assert.Contains(DioceseMessages.ProfileMailingCityRequired, messages);
            Assert.Contains(DioceseMessages.ProfileMailingCountryRequired, messages);
            Assert.Contains(DioceseMessages.ProfileMailingZipCodeRequired, messages);
        }

        [Fact]
        public void Contact_DifferentMailingAddressWithBadValues_FailsWithTheirMessages()
        {
            var input = Valid();
            input.MailingSameAsAddress = false;
            input.MailingAddressLine1 = new string('a', ProfileLimits.AddressMaxLength + 1);
            input.MailingAddressLine2 = new string('a', ProfileLimits.AddressMaxLength + 1);
            input.MailingCity = new string('c', ProfileLimits.CityMaxLength + 1);
            input.MailingStateId = 0;
            input.MailingCountryId = 0;
            input.MailingZipCode = "12";

            string[] messages = Messages(input);

            Assert.Contains(DioceseMessages.AddressTooLong, messages);
            Assert.Contains(DioceseMessages.CityTooLong, messages);
            Assert.Contains(DioceseMessages.ProfileMailingStateRequired, messages);
            Assert.Contains(DioceseMessages.ProfileMailingCountryRequired, messages);
            Assert.Contains(DioceseMessages.ZipCodeInvalid, messages);
        }

        [Fact]
        public void Photo_Png_IsValid()
        {
            Assert.Empty(PhotoMessages(File(_png, "a.png")));
        }

        [Theory]
        [InlineData("a.jpg")]
        [InlineData("a.jpeg")]
        public void Photo_Jpeg_IsValid(string name)
        {
            Assert.Empty(PhotoMessages(File(_jpeg, name)));
        }

        [Fact]
        public void Photo_Missing_FailsWithImageRequired()
        {
            Assert.Equal([DioceseMessages.ImageRequired], PhotoMessages(null));
        }

        [Fact]
        public void Photo_Empty_FailsWithImageRequired()
        {
            Assert.Equal([DioceseMessages.ImageRequired], PhotoMessages(File([], "a.png")));
        }

        [Theory]
        [InlineData("a.gif")]
        [InlineData("a.txt")]
        public void Photo_NotAnImageByItsExtension_FailsWithInvalidType(string name)
        {
            Assert.Equal([DioceseMessages.ImageInvalidType], PhotoMessages(File(_png, name)));
        }

        [Fact]
        public void Photo_NotAnImageByItsSignature_FailsWithInvalidType()
        {
            byte[] text = [(byte)'h', (byte)'i', (byte)'!', 1, 2, 3, 4, 5, 6];

            Assert.Equal([DioceseMessages.ImageInvalidType], PhotoMessages(File(text, "a.png")));
        }

        [Fact]
        public void Photo_JpegContentNamedPng_FailsWithInvalidType()
        {
            Assert.Equal([DioceseMessages.ImageInvalidType], PhotoMessages(File(_jpeg, "a.png")));
        }

        [Fact]
        public void Photo_LargerThanOneMegabyte_FailsWithTooLarge()
        {
            byte[] big = new byte[ProfileLimits.PhotoMaxBytes + 1];
            _png.CopyTo(big, 0);

            Assert.Equal([DioceseMessages.ProfilePhotoTooLarge], PhotoMessages(File(big, "a.png")));
        }

        [Fact]
        public void Photo_ExactlyOneMegabyte_IsValid()
        {
            byte[] exact = new byte[ProfileLimits.PhotoMaxBytes];
            _png.CopyTo(exact, 0);

            Assert.Empty(PhotoMessages(File(exact, "a.png")));
        }
    }
}
