namespace CatholicConnect.Parish.API.Tests.Validators.Member
{
    /// <summary>
    /// Tests for <see cref="MemberBaseDTOValidator"/> (through the forms that include it), <see cref="MemberDTOValidator"/> and
    /// <see cref="MemberUpdateDTOValidator"/>: a valid form passes and each failing rule gives its catalog message, the password policy and the photo
    /// signature included.
    /// </summary>
    public class MemberValidatorTests
    {
        private static readonly byte[] _png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3];

        private static readonly byte[] _jpeg = [0xFF, 0xD8, 0xFF, 1, 2, 3];

        private static void Fill(MemberBaseDTO input)
        {
            input.FamilyId = 2;
            input.FirstName = "Ann";
            input.LastName = "Smith";
            input.DateOfBirth = new DateTime(1985, 6, 1, 0, 0, 0, DateTimeKind.Utc);
            input.Gender = 1;
            input.EthnicityId = 1;
            input.RelationshipTypeId = 2;
            input.Mobile = "(555) 123-4567";
            input.BloodGroupId = 1;
        }

        private static MemberDTO Member()
        {
            var input = new MemberDTO();
            Fill(input);
            return input;
        }

        private static MemberUpdateDTO Update()
        {
            var input = new MemberUpdateDTO { Id = 3 };
            Fill(input);
            return input;
        }

        private static string[] Messages(MemberDTO input)
        {
            return [.. new MemberDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        private static string[] Messages(MemberUpdateDTO input)
        {
            return [.. new MemberUpdateDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        private static FormFile File(byte[] content, string name)
        {
            return new FormFile(new MemoryStream(content), 0, content.Length, "photo", name);
        }

        [Fact]
        public void Member_ValidForm_IsValid()
        {
            Assert.Empty(Messages(Member()));
        }

        [Fact]
        public void Update_ValidForm_IsValid()
        {
            Assert.Empty(Messages(Update()));
        }

        [Fact]
        public void Member_RequiredFieldsMissing_ReportEachOne()
        {
            var input = new MemberDTO();

            Assert.Equal([ParishMessages.FamilyInvalid, ParishMessages.FirstNameRequired, ParishMessages.LastNameRequired, ParishMessages.DateOfBirthRequired, ParishMessages.GenderRequired, ParishMessages.EthnicityRequired, ParishMessages.RelationshipRequired, ParishMessages.MobileRequired], Messages(input));
        }

        /// <summary>The blood group of a member is optional (script 894): none is valid, a given one must be a list id.</summary>
        [Fact]
        public void Member_BloodGroup_IsOptionalButMustBeAListId()
        {
            var input = Update();
            input.BloodGroupId = null;
            Assert.Empty(Messages(input));

            input.BloodGroupId = -1;
            Assert.Equal([ParishMessages.ParishSelectionInvalid], Messages(input));
        }

        [Fact]
        public void Update_IdMissing_FailsWithMemberInvalid()
        {
            var input = Update();
            input.Id = 0;

            Assert.Equal([ParishMessages.MemberInvalid], Messages(input));
        }

        [Fact]
        public void Member_DateOfBirthInTheFuture_FailsWithItsMessage()
        {
            var input = Member();
            input.DateOfBirth = DateTime.UtcNow.AddDays(3);

            Assert.Equal([ParishMessages.DateOfBirthInFuture], Messages(input));
        }

        [Fact]
        public void Member_AccessWithoutSignInData_FailsWithSignInDataRequired()
        {
            var input = Member();
            input.HasPortalAccess = true;

            Assert.Equal([ParishMessages.SignInDataRequired, ParishMessages.SignInDataRequired], Messages(input));
        }

        [Fact]
        public void Member_WeakPasswordAndMissingConfirmation_FailWithTheirMessages()
        {
            var input = Member();
            input.Password = "weakpassword";

            Assert.Equal([ParishMessages.PasswordInvalid, ParishMessages.ConfirmPasswordMismatch], Messages(input));
        }

        [Fact]
        public void Member_StrongPasswordWithItsConfirmation_IsValid()
        {
            var input = Member();
            input.HasPortalAccess = true;
            input.LoginEmail = "ann@example.org";
            input.Password = "Secret@123";
            input.ConfirmPassword = "Secret@123";

            Assert.Empty(Messages(input));
        }

        /// <summary>Sign-in access needs the age of 18: from the birthday itself it is allowed, the day before it is not, and without access the age does not matter.</summary>
        /// <param name="daysAfter">The days the birth date is after the day 18 years ago.</param>
        /// <param name="hasAccess">True when the member gets sign-in access.</param>
        /// <param name="valid">True when the form is valid.</param>
        [Theory]
        [InlineData(0, true, true)]
        [InlineData(1, true, false)]
        [InlineData(1, false, true)]
        public void Member_SignInAccess_NeedsTheAgeOf18(int daysAfter, bool hasAccess, bool valid)
        {
            var input = Member();
            input.DateOfBirth = DateTime.UtcNow.Date.AddYears(-MemberLimits.SignInMinimumAge).AddDays(daysAfter);
            input.HasPortalAccess = hasAccess;
            input.LoginEmail = "ann@example.org";
            input.Password = "Secret@123";
            input.ConfirmPassword = "Secret@123";

            Assert.Equal(valid ? [] : [ParishMessages.SignInUnderAge], Messages(input));
        }

        [Fact]
        public void Update_EmptyPassword_KeepsTheCurrentOneAndIsValid()
        {
            var input = Update();
            input.HasPortalAccess = true;
            input.LoginEmail = "ann@example.org";

            Assert.Empty(Messages(input));
        }

        [Theory]
        [InlineData("photo.png", true)]
        [InlineData("photo.jpg", false)]
        public void Member_PngContent_PassesOnlyWithThePngExtension(string name, bool valid)
        {
            var input = Member();
            input.Photo = File(_png, name);

            Assert.Equal(valid ? [] : [ParishMessages.PhotoInvalidType], Messages(input));
        }

        [Theory]
        [InlineData("photo.jpg")]
        [InlineData("photo.jpeg")]
        public void Member_JpegContent_PassesWithTheJpegExtensions(string name)
        {
            var input = Member();
            input.Photo = File(_jpeg, name);

            Assert.Empty(Messages(input));
        }

        [Fact]
        public void Member_PhotoOverOneMegabyte_FailsWithPhotoTooLarge()
        {
            byte[] content = new byte[MemberLimits.PhotoMaxBytes + 1];
            _png.CopyTo(content, 0);
            var input = Member();
            input.Photo = File(content, "photo.png");

            Assert.Equal([ParishMessages.PhotoTooLarge], Messages(input));
        }

        [Fact]
        public void Member_SacramentDateInTheFuture_FailsWithItsMessage()
        {
            var input = Member();
            input.BaptismDate = DateTime.UtcNow.AddDays(3);

            Assert.Equal([ParishMessages.SacramentDateInFuture], Messages(input));
        }

        [Fact]
        public void Member_SacramentFieldsLongerThanTheColumns_FailWithTooLong()
        {
            var input = Member();
            input.BaptismGodfather = new string('g', MemberLimits.SacramentNameMaxLength + 1);
            input.MatrimonyPlace = new string('p', MemberLimits.SacramentPlaceMaxLength + 1);
            input.AnointingPlace = new string('a', MemberLimits.AnointingPlaceMaxLength + 1);
            input.MatrimonyWitness1 = new string('w', MemberLimits.WitnessMaxLength + 1);

            Assert.Equal([ParishMessages.SacramentNameTooLong, ParishMessages.SacramentPlaceTooLong, ParishMessages.AnointingPlaceTooLong, ParishMessages.WitnessTooLong], Messages(input));
        }

        [Fact]
        public void Member_AnnualIncomeNegative_FailsWithItsMessage()
        {
            var input = Member();
            input.AnnualIncome = -1;

            Assert.Equal([ParishMessages.AnnualIncomeInvalid], Messages(input));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void Member_FamilyNotPositive_FailsWithFamilyInvalidAlone(int familyId)
        {
            var input = Member();
            input.FamilyId = familyId;

            Assert.Equal([ParishMessages.FamilyInvalid], Messages(input));
        }

        [Theory]
        [InlineData("abc")]
        [InlineData("555-1234")]
        public void Member_MobileInvalidOrWithTooFewDigits_FailsWithMobileInvalid(string mobile)
        {
            var input = Member();
            input.Mobile = mobile;

            Assert.Equal([ParishMessages.MobileInvalid], Messages(input));
        }

        [Fact]
        public void Member_InvalidEmail_FailsWithParishEmailInvalid()
        {
            var input = Member();
            input.Email = "not-an-email";

            Assert.Equal([ParishMessages.ParishEmailInvalid], Messages(input));
        }

        [Fact]
        public void Member_InvalidLoginEmailWithAccess_FailsWithLoginEmailInvalid()
        {
            var input = Member();
            input.HasPortalAccess = true;
            input.LoginEmail = "not-an-email";
            input.Password = "Secret@123";
            input.ConfirmPassword = "Secret@123";

            Assert.Equal([ParishMessages.LoginEmailInvalid], Messages(input));
        }

        [Fact]
        public void Member_InvalidLoginEmailWithoutAccess_IsIgnored()
        {
            var input = Member();
            input.LoginEmail = "not-an-email";

            Assert.Empty(Messages(input));
        }

        [Fact]
        public void Member_NamesLongerThanTheColumn_FailWithPersonNameTooLong()
        {
            var input = Member();
            input.FirstName = new string('a', MemberLimits.NameMaxLength + 1);
            input.MiddleName = new string('b', MemberLimits.NameMaxLength + 1);
            input.LastName = new string('c', MemberLimits.NameMaxLength + 1);

            Assert.Equal([ParishMessages.PersonNameTooLong, ParishMessages.PersonNameTooLong, ParishMessages.PersonNameTooLong], Messages(input));
        }

        [Fact]
        public void Member_CodeLongerThanTheColumn_FailsWithMemberCodeTooLong()
        {
            var input = Member();
            input.Code = new string('C', MemberLimits.CodeMaxLength + 1);

            Assert.Equal([ParishMessages.MemberCodeTooLong], Messages(input));
        }

        [Fact]
        public void Member_OptionalSelectionsNotPositive_FailWithParishSelectionInvalid()
        {
            var input = Member();
            input.PrefixId = 0;
            input.StudyLevelId = 0;
            input.ProgramId = -1;
            input.OccupationId = 0;

            Assert.Equal([ParishMessages.ParishSelectionInvalid, ParishMessages.ParishSelectionInvalid, ParishMessages.ParishSelectionInvalid, ParishMessages.ParishSelectionInvalid], Messages(input));
        }

        [Fact]
        public void Member_MaritalStatusOutOfRange_FailsWithItsMessage()
        {
            var input = Member();
            input.MaritalStatus = 3;

            Assert.Equal([ParishMessages.MaritalStatusInvalid], Messages(input));
        }
    }
}
