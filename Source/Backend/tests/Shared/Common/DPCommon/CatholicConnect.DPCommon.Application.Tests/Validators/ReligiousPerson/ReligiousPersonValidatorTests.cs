namespace CatholicConnect.DPCommon.Application.Tests.Validators.ReligiousPerson
{
    /// <summary>
    /// Tests for <see cref="ReligiousPersonBaseDTOValidator"/> (through the forms that include it), <see cref="ReligiousPersonSacramentDTOValidator"/>,
    /// <see cref="ReligiousEducationDTOValidator"/>, <see cref="ReligiousFormationDTOValidator"/>, <see cref="ReligiousPersonDTOValidator"/>,
    /// <see cref="ReligiousPersonUpdateDTOValidator"/> and <see cref="ReligiousPersonPhotoDTOValidator"/>: a valid form passes and each failing rule gives its
    /// catalog message, the mailing address only when it differs, the sign-in data only with sign-in access, the grids row by row and the photo signature.
    /// </summary>
    public class ReligiousPersonValidatorTests
    {
        private static readonly byte[] _png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3];

        private static readonly byte[] _jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 1, 2, 3];

        private static readonly DateTime _past = new(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        private static readonly DateTime _future = DateTime.UtcNow.AddDays(30);

        private static void Fill(ReligiousPersonBaseDTO input)
        {
            input.FirstName = "Ann";
            input.LastName = "Smith";
            input.DateOfBirth = new DateTime(1985, 6, 1, 0, 0, 0, DateTimeKind.Utc);
            input.DesignationId = 3;
            input.Mobile = "(555) 123-4567";
            input.Email = "ann.smith@example.org";
            input.AddressLine1 = "1 Main Street";
            input.City = "Springfield";
            input.StateId = 3;
            input.CountryId = 1;
            input.ZipCode = "12345";
            input.IsMailingSameAsPhysical = true;
        }

        private static ReligiousPersonDTO Person()
        {
            var input = new ReligiousPersonDTO();
            Fill(input);
            return input;
        }

        private static ReligiousPersonUpdateDTO Update()
        {
            var input = new ReligiousPersonUpdateDTO { Id = 4 };
            Fill(input);
            return input;
        }

        private static ReligiousEducationDTO Education()
        {
            return new ReligiousEducationDTO { EducationLevelId = 4, EducationProgramId = 9, Institution = "State University", YearOfPassing = 2005 };
        }

        private static ReligiousFormationDTO Formation()
        {
            return new ReligiousFormationDTO { FormationStageId = 2, Institution = "Novitiate", HeadOfInstitution = "Sister Mary", DateFrom = _past, DateTo = _past.AddYears(1) };
        }

        private static string[] Messages(ReligiousPersonDTO input)
        {
            return [.. new ReligiousPersonDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        private static string[] Messages(ReligiousPersonUpdateDTO input)
        {
            return [.. new ReligiousPersonUpdateDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        private static string[] PhotoMessages(IFormFile? photo, int id = 4)
        {
            return [.. new ReligiousPersonPhotoDTOValidator().Validate(new ReligiousPersonPhotoDTO { Id = id, Photo = photo }).Errors.Select(error => error.ErrorMessage)];
        }

        private static FormFile File(byte[] content, string name)
        {
            return new FormFile(new MemoryStream(content), 0, content.Length, "photo", name);
        }

        [Fact]
        public void Person_ValidForm_IsValid()
        {
            Assert.Empty(Messages(Person()));
        }

        [Fact]
        public void Person_ValidFormWithGridsAndSignIn_IsValid()
        {
            var input = Person();
            input.Educations = [Education(), new ReligiousEducationDTO { EducationLevelId = 2, Institution = "High School", YearOfPassing = 1999 }];
            input.Formations = [Formation()];
            input.HasPortalAccess = true;
            input.LoginEmail = "ann@example.org";
            input.Password = "Passw0rd!";
            input.ConfirmPassword = "Passw0rd!";

            Assert.Empty(Messages(input));
        }

        [Fact]
        public void Update_ValidForm_IsValid()
        {
            Assert.Empty(Messages(Update()));
        }

        [Fact]
        public void Update_NoId_FailsWithPersonInvalid()
        {
            var input = Update();
            input.Id = 0;

            Assert.Equal([DPCommonMessages.PersonInvalid], Messages(input));
        }

        [Fact]
        public void Update_SignInAccessWithoutPassword_IsValid()
        {
            var input = Update();
            input.HasPortalAccess = true;
            input.LoginEmail = "ann@example.org";

            Assert.Empty(Messages(input));
        }

        [Fact]
        public void Person_SignInAccessWithoutPassword_FailsWithSignInDataRequired()
        {
            var input = Person();
            input.HasPortalAccess = true;
            input.LoginEmail = "ann@example.org";

            Assert.Equal([DPCommonMessages.SignInDataRequired], Messages(input));
        }

        [Fact]
        public void Person_SignInAccessWithoutLoginEmail_FailsWithSignInDataRequired()
        {
            var input = Person();
            input.HasPortalAccess = true;
            input.Password = "Passw0rd!";
            input.ConfirmPassword = "Passw0rd!";

            Assert.Equal([DPCommonMessages.SignInDataRequired], Messages(input));
        }

        [Fact]
        public void Person_EmptyNames_FailWithTheRequiredMessages()
        {
            var input = Person();
            input.FirstName = string.Empty;
            input.LastName = string.Empty;

            Assert.Equal([DPCommonMessages.FirstNameRequired, DPCommonMessages.LastNameRequired], Messages(input));
        }

        [Fact]
        public void Person_LongName_FailsWithPersonNameTooLong()
        {
            var input = Person();
            input.MiddleName = new string('a', ReligiousPersonLimits.NameMaxLength + 1);

            Assert.Equal([DPCommonMessages.PersonNameTooLong], Messages(input));
        }

        [Fact]
        public void Person_NoDateOfBirth_FailsWithDateOfBirthRequired()
        {
            var input = Person();
            input.DateOfBirth = null;

            Assert.Equal([DPCommonMessages.DateOfBirthRequired], Messages(input));
        }

        [Fact]
        public void Person_FutureDateOfBirth_FailsWithDateOfBirthInFuture()
        {
            var input = Person();
            input.DateOfBirth = _future;

            Assert.Equal([DPCommonMessages.DateOfBirthInFuture], Messages(input));
        }

        [Fact]
        public void Person_NoDesignation_FailsWithDesignationRequired()
        {
            var input = Person();
            input.DesignationId = 0;

            Assert.Equal([DPCommonMessages.DesignationRequired], Messages(input));
        }

        [Fact]
        public void Person_NegativeSelects_FailWithSelectionInvalid()
        {
            var input = Person();
            input.ParishId = -1;
            input.MissionParishId = 0;
            input.PrefixId = -2;
            input.BloodGroupId = 0;

            Assert.Equal([DPCommonMessages.SelectionInvalid, DPCommonMessages.SelectionInvalid, DPCommonMessages.SelectionInvalid, DPCommonMessages.SelectionInvalid], Messages(input));
        }

        [Fact]
        public void Person_LongConsecrators_FailsWithConsecratorsTooLong()
        {
            var input = Person();
            input.Consecrators = new string('a', ReligiousPersonLimits.ConsecratorsMaxLength + 1);

            Assert.Equal([DPCommonMessages.ConsecratorsTooLong], Messages(input));
        }

        [Theory]
        [InlineData("", DPCommonMessages.MobileRequired)]
        [InlineData("555-1234", DPCommonMessages.MobileInvalid)]
        [InlineData("555 123 4567 x", DPCommonMessages.MobileInvalid)]
        public void Person_BadMobile_FailsWithItsMessage(string mobile, string message)
        {
            var input = Person();
            input.Mobile = mobile;

            Assert.Equal([message], Messages(input));
        }

        [Theory]
        [InlineData("", DPCommonMessages.EmailRequired)]
        [InlineData("not-an-email", DPCommonMessages.EmailInvalid)]
        public void Person_BadEmail_FailsWithItsMessage(string email, string message)
        {
            var input = Person();
            input.Email = email;

            Assert.Equal([message], Messages(input));
        }

        [Fact]
        public void Person_BadFax_FailsWithFaxInvalid()
        {
            var input = Person();
            input.Fax = "fax#";

            Assert.Equal([DPCommonMessages.FaxInvalid], Messages(input));
        }

        [Fact]
        public void Person_EmptyPhysicalAddress_FailsWithEachRequiredMessage()
        {
            var input = Person();
            input.AddressLine1 = string.Empty;
            input.City = string.Empty;
            input.CountryId = 0;
            input.ZipCode = string.Empty;

            Assert.Equal([DPCommonMessages.Address1Required, DPCommonMessages.CityRequired, DPCommonMessages.CountryRequired, DPCommonMessages.ZipRequired], Messages(input));
        }

        [Fact]
        public void Person_UnitedStatesZipInBadFormat_FailsWithZipInvalidUnitedStates()
        {
            var input = Person();
            input.ZipCode = "1234";

            Assert.Equal([DPCommonMessages.ZipInvalidUnitedStates], Messages(input));
        }

        [Fact]
        public void Person_OtherCountryZip_IsNotCheckedForTheUnitedStatesFormat()
        {
            var input = Person();
            input.CountryId = 2;
            input.ZipCode = "SW1A 1AA";

            Assert.Empty(Messages(input));
        }

        [Fact]
        public void Person_MailingSameAsPhysical_IgnoresTheMailingColumns()
        {
            var input = Person();
            input.MailingFax = "fax#";
            input.MailingZipCode = "1";

            Assert.Empty(Messages(input));
        }

        [Fact]
        public void Person_MailingDiffersAndIsEmpty_FailsWithEachRequiredMessage()
        {
            var input = Person();
            input.IsMailingSameAsPhysical = false;

            Assert.Equal([DPCommonMessages.Address1Required, DPCommonMessages.CityRequired, DPCommonMessages.CountryRequired, DPCommonMessages.ZipRequired], Messages(input));
        }

        [Fact]
        public void Person_MailingDiffersAndIsFilled_IsValid()
        {
            var input = Person();
            input.IsMailingSameAsPhysical = false;
            input.MailingAddressLine1 = "PO Box 1";
            input.MailingCity = "Springfield";
            input.MailingCountryId = 1;
            input.MailingStateId = 3;
            input.MailingZipCode = "12345-6789";
            input.MailingFax = "555 123 4567";

            Assert.Empty(Messages(input));
        }

        [Fact]
        public void Person_LongNotes_FailsWithNotesTooLong()
        {
            var input = Person();
            input.Notes = new string('a', ReligiousPersonLimits.NotesMaxLength + 1);

            Assert.Equal([DPCommonMessages.NotesTooLong], Messages(input));
        }

        [Theory]
        [InlineData("short1!")]
        [InlineData("alllowercase1!")]
        [InlineData("NoDigitHere!")]
        [InlineData("NoSpecial123")]
        public void Person_WeakPassword_FailsWithPasswordInvalid(string password)
        {
            var input = Person();
            input.Password = password;
            input.ConfirmPassword = password;

            Assert.Equal([DPCommonMessages.PasswordInvalid], Messages(input));
        }

        [Fact]
        public void Person_ConfirmPasswordDiffers_FailsWithConfirmPasswordMismatch()
        {
            var input = Person();
            input.Password = "Passw0rd!";
            input.ConfirmPassword = "Passw0rd?";

            Assert.Equal([DPCommonMessages.ConfirmPasswordMismatch], Messages(input));
        }

        [Fact]
        public void Person_BadLoginEmail_FailsWithLoginEmailInvalid()
        {
            var input = Person();
            input.LoginEmail = "nope";

            Assert.Equal([DPCommonMessages.LoginEmailInvalid], Messages(input));
        }

        [Fact]
        public void Person_FutureSacramentDate_FailsWithSacramentDateInFuture()
        {
            var input = Person();
            input.BaptismDate = _past;
            input.ReconciliationDate = _future;

            Assert.Equal([DPCommonMessages.SacramentDateInFuture], Messages(input));
        }

        [Fact]
        public void Person_LongSacramentTexts_FailWithTheirMessages()
        {
            var input = Person();
            input.OrdinationWitness1 = new string('a', ReligiousPersonLimits.SacramentNameMaxLength + 1);
            input.BurialRites = new string('a', ReligiousPersonLimits.SacramentPlaceMaxLength + 1);
            input.AnointingParish = new string('a', ReligiousPersonLimits.AnointingPlaceMaxLength + 1);

            Assert.Equal([DPCommonMessages.SacramentNameTooLong, DPCommonMessages.SacramentPlaceTooLong, DPCommonMessages.AnointingPlaceTooLong], Messages(input));
        }

        [Fact]
        public void Person_TooManyEducationRows_FailsWithTooManyRows()
        {
            var input = Person();
            input.Educations = [.. Enumerable.Range(0, ReligiousPersonLimits.MaxGridRows + 1).Select(_ => Education())];

            Assert.Equal([DPCommonMessages.TooManyRows], Messages(input));
        }

        [Fact]
        public void Person_TooManyFormationRows_FailsWithTooManyRows()
        {
            var input = Person();
            input.Formations = [.. Enumerable.Range(0, ReligiousPersonLimits.MaxGridRows + 1).Select(_ => Formation())];

            Assert.Equal([DPCommonMessages.TooManyRows], Messages(input));
        }

        [Fact]
        public void Education_LevelAboveThreeWithoutProgram_FailsWithProgramRequired()
        {
            var input = Person();
            var row = Education();
            row.EducationProgramId = null;
            input.Educations = [row];

            Assert.Equal([DPCommonMessages.ProgramRequired], Messages(input));
        }

        [Fact]
        public void Education_EmptyRow_FailsWithEachMessage()
        {
            var input = Person();
            input.Educations = [new ReligiousEducationDTO()];

            Assert.Equal([DPCommonMessages.EducationLevelRequired, DPCommonMessages.InstitutionRequired, DPCommonMessages.YearOfPassingInvalid], Messages(input));
        }

        [Fact]
        public void Education_FutureYearAndLongTexts_FailWithTheirMessages()
        {
            var input = Person();
            var row = Education();
            row.YearOfPassing = DateTime.UtcNow.Year + 2;
            row.Institution = new string('a', ReligiousPersonLimits.InstitutionMaxLength + 1);
            row.Notes = new string('a', ReligiousPersonLimits.EducationNotesMaxLength + 1);
            input.Educations = [row];

            Assert.Equal([DPCommonMessages.InstitutionTooLong, DPCommonMessages.YearOfPassingInvalid, DPCommonMessages.EducationNotesTooLong], Messages(input));
        }

        [Fact]
        public void Education_NegativeProgramAtALowLevel_FailsWithSelectionInvalid()
        {
            var input = Person();
            input.Educations = [new ReligiousEducationDTO { EducationLevelId = 2, EducationProgramId = -1, Institution = "School", YearOfPassing = 2000 }];

            Assert.Equal([DPCommonMessages.SelectionInvalid], Messages(input));
        }

        [Theory]
        [InlineData(15)]
        [InlineData(16)]
        [InlineData(17)]
        public void Formation_TheNewMensStages_Pass(int stage)
        {
            var input = Person();
            var row = Formation();
            row.FormationStageId = stage;
            input.Formations = [row];

            Assert.Empty(Messages(input));
        }

        [Fact]
        public void Formation_EmptyRow_FailsWithEachMessage()
        {
            var input = Person();
            input.Formations = [new ReligiousFormationDTO()];

            Assert.Equal([DPCommonMessages.FormationStageRequired, DPCommonMessages.InstitutionRequired, DPCommonMessages.HeadOfInstitutionRequired, DPCommonMessages.FormationDatesRequired, DPCommonMessages.FormationDatesRequired], Messages(input));
        }

        [Fact]
        public void Formation_DateToBeforeDateFrom_FailsWithFormationDateOrder()
        {
            var input = Person();
            var row = Formation();
            row.DateTo = _past.AddDays(-1);
            input.Formations = [row];

            Assert.Equal([DPCommonMessages.FormationDateOrder], Messages(input));
        }

        [Fact]
        public void Formation_FutureDates_FailWithFormationDateInFuture()
        {
            var input = Person();
            var row = Formation();
            row.DateFrom = _future;
            row.DateTo = _future;
            input.Formations = [row];

            Assert.Equal([DPCommonMessages.FormationDateInFuture, DPCommonMessages.FormationDateInFuture], Messages(input));
        }

        [Fact]
        public void Formation_LongTexts_FailWithTheirMessages()
        {
            var input = Person();
            var row = Formation();
            row.HeadOfInstitution = new string('a', ReligiousPersonLimits.HeadOfInstitutionMaxLength + 1);
            row.Place = new string('a', ReligiousPersonLimits.FormationPlaceMaxLength + 1);
            input.Formations = [row];

            Assert.Equal([DPCommonMessages.HeadOfInstitutionTooLong, DPCommonMessages.FormationPlaceTooLong], Messages(input));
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
            Assert.Equal([DPCommonMessages.PhotoRequired], PhotoMessages(null));
        }

        [Fact]
        public void Photo_Empty_FailsWithPhotoRequired()
        {
            Assert.Equal([DPCommonMessages.PhotoRequired], PhotoMessages(File([], "photo.png")));
        }

        [Fact]
        public void Photo_TooLarge_FailsWithPhotoTooLarge()
        {
            byte[] content = new byte[ReligiousPersonLimits.PhotoMaxBytes + 1];
            _png.CopyTo(content, 0);

            Assert.Equal([DPCommonMessages.PhotoTooLarge], PhotoMessages(File(content, "photo.png")));
        }

        [Theory]
        [InlineData("photo.jpg")]
        [InlineData("photo.gif")]
        public void Photo_SignatureAndExtensionDiffer_FailsWithPhotoInvalidType(string name)
        {
            Assert.Equal([DPCommonMessages.PhotoInvalidType], PhotoMessages(File(_png, name)));
        }

        [Fact]
        public void Photo_NoPerson_FailsWithPersonInvalid()
        {
            Assert.Equal([DPCommonMessages.PersonInvalid], PhotoMessages(File(_png, "photo.png"), 0));
        }
    }
}
