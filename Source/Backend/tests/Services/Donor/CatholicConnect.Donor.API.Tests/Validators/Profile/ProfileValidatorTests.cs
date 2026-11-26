namespace CatholicConnect.Donor.API.Tests.Validators.Profile
{
    /// <summary>
    /// Tests for <see cref="ProfileDTOValidator"/> and <see cref="ImageUploadDTOValidator"/>: a valid input passes and each failing rule gives
    /// its catalog message; an image is refused when it is missing, larger than 1 MB, of another type, or renamed (content not matching).
    /// </summary>
    public class ProfileValidatorTests
    {
        private static ProfileDTO Profile()
        {
            return new ProfileDTO { FirstName = "First", LastName = "Last", PhoneNumber = "5551234567", Gender = 3, HomeNumber = "5551112222", PhysicalZipCode = "10001-1234", PhysicalState = 1, PhysicalCountry = 1, DateOfBirth = DateTime.Today.AddYears(-30) };
        }

        private static FormFile File(string name, byte[] content)
        {
            return new FormFile(new MemoryStream(content), 0, content.Length, "file", name);
        }

        [Fact]
        public void Profile_ValidInput_IsValid()
        {
            Assert.True(new ProfileDTOValidator().Validate(Profile()).IsValid);
        }

        [Fact]
        public void Profile_MissingRequiredFields_FailWithTheirMessages()
        {
            var result = new ProfileDTOValidator().Validate(new ProfileDTO());

            Assert.Contains(result.Errors, error => error.ErrorMessage == DonorMessages.FirstNameRequired);
            Assert.Contains(result.Errors, error => error.ErrorMessage == DonorMessages.LastNameRequired);
            Assert.Contains(result.Errors, error => error.ErrorMessage == DonorMessages.PhoneNumberRequired);
        }

        [Theory]
        [InlineData("(555) 123-4567")]
        [InlineData("555123456")]
        public void Profile_PhoneNotTenDigits_Fails(string phone)
        {
            var input = Profile();
            input.PhoneNumber = phone;

            Assert.Equal(DonorMessages.PhoneNumberInvalid, Assert.Single(new ProfileDTOValidator().Validate(input).Errors).ErrorMessage);
        }

        [Fact]
        public void Profile_InvalidOptionalFields_FailWithTheirMessages()
        {
            var input = Profile();
            input.Gender = 4;
            input.HomeNumber = "12";
            input.WorkNumber = "abc";
            input.DateOfBirth = DateTime.Today;
            input.PhysicalZipCode = "1234";
            input.MailingState = 0;
            input.MailingCountry = -1;
            input.PhysicalAddress1 = new string('a', ProfileLimits.AddressMaxLength + 1);
            input.MailingCity = new string('a', ProfileLimits.CityMaxLength + 1);
            input.HighSchoolAttended = new string('a', ProfileLimits.HighSchoolAttendedMaxLength + 1);
            input.Interests = new string('a', ProfileLimits.InterestsMaxLength + 1);

            var messages = new ProfileDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage).ToList();

            Assert.Contains(DonorMessages.GenderInvalid, messages);
            Assert.Contains(DonorMessages.HomeNumberInvalid, messages);
            Assert.Contains(DonorMessages.WorkNumberInvalid, messages);
            Assert.Contains(DonorMessages.DateOfBirthInFuture, messages);
            Assert.Contains(DonorMessages.ZipCodeInvalid, messages);
            Assert.Contains(DonorMessages.StateInvalid, messages);
            Assert.Contains(DonorMessages.CountryInvalid, messages);
            Assert.Contains(DonorMessages.AddressTooLong, messages);
            Assert.Contains(DonorMessages.CityTooLong, messages);
            Assert.Contains(DonorMessages.HighSchoolAttendedTooLong, messages);
            Assert.Contains(DonorMessages.InterestsTooLong, messages);
        }

        [Theory]
        [InlineData("Ann3", "Last", "City", DonorMessages.FirstNameNoDigits)]
        [InlineData("First", "Smith2", "City", DonorMessages.LastNameNoDigits)]
        [InlineData("First", "Last", "Area 51", DonorMessages.CityNoDigits)]
        [InlineData("First", "Last", "9th Street", DonorMessages.CityNoDigits)]
        public void Profile_WithDigits_FailsWithTheMessage(string firstName, string lastName, string city, string message)
        {
            var input = Profile();
            input.FirstName = firstName;
            input.LastName = lastName;
            input.PhysicalCity = city;
            input.MailingCity = "Albany";

            Assert.Equal(message, Assert.Single(new ProfileDTOValidator().Validate(input).Errors).ErrorMessage);
        }

        [Fact]
        public void Profile_MailingCityWithDigits_FailsWithCityNoDigits()
        {
            var input = Profile();
            input.MailingCity = "Albany 2";

            Assert.Equal(DonorMessages.CityNoDigits, Assert.Single(new ProfileDTOValidator().Validate(input).Errors).ErrorMessage);
        }

        [Fact]
        public void Profile_NoDigitEdgeValuesAndEmptyCities_AreValid()
        {
            var input = Profile();
            input.FirstName = "Mary-Ann";
            input.LastName = "O'Brien Jr.";
            input.PhysicalCity = string.Empty;
            input.MailingCity = "St. Louis";

            Assert.True(new ProfileDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Profile_TextsAtTheirFormLimits_AreValid()
        {
            var input = Profile();
            input.EducationLevel = new string('a', ProfileLimits.EducationLevelMaxLength);
            input.CollegeAttended = new string('a', ProfileLimits.CollegeAttendedMaxLength);
            input.Occupation = new string('a', ProfileLimits.OccupationMaxLength);

            Assert.True(new ProfileDTOValidator().Validate(input).IsValid);
        }

        [Theory]
        [InlineData("a.png", new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0 })]
        [InlineData("a.JPG", new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 0 })]
        [InlineData("a.jpeg", new byte[] { 0xFF, 0xD8, 0xFF, 0xE1, 0 })]
        [InlineData("a.gif", new byte[] { 0x47, 0x49, 0x46, 0x38, 0x39, 0x61, 0 })]
        public void Image_ValidImage_IsValid(string name, byte[] content)
        {
            ArgumentNullException.ThrowIfNull(content);
            Assert.True(new ImageUploadDTOValidator().Validate(new ImageUploadDTO { File = File(name, content) }).IsValid);
        }

        [Fact]
        public void Image_Missing_FailsWithImageRequired()
        {
            Assert.Equal(DonorMessages.ImageRequired, Assert.Single(new ImageUploadDTOValidator().Validate(new ImageUploadDTO()).Errors).ErrorMessage);
        }

        [Fact]
        public void Image_LargerThanOneMegabyte_FailsWithImageTooLarge()
        {
            byte[] content = new byte[ImageUploadLimits.MaxBytes + 1];
            content[0] = 0x89;

            Assert.Equal(DonorMessages.ImageTooLarge, Assert.Single(new ImageUploadDTOValidator().Validate(new ImageUploadDTO { File = File("big.png", content) }).Errors).ErrorMessage);
        }

        [Theory]
        [InlineData("a.txt", new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A })]
        [InlineData("a.png", new byte[] { 0x25, 0x50, 0x44, 0x46, 0x2D })]
        [InlineData("a.gif", new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 })]
        public void Image_WrongTypeOrRenamed_FailsWithImageInvalidType(string name, byte[] content)
        {
            ArgumentNullException.ThrowIfNull(content);
            Assert.Equal(DonorMessages.ImageInvalidType, Assert.Single(new ImageUploadDTOValidator().Validate(new ImageUploadDTO { File = File(name, content) }).Errors).ErrorMessage);
        }
    }
}
