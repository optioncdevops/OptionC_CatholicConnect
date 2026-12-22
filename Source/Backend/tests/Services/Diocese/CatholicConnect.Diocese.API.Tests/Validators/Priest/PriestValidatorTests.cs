namespace CatholicConnect.Diocese.API.Tests.Validators.Priest
{
    /// <summary>
    /// Tests for the pastor validators (<see cref="PriestDTOValidator"/>, <see cref="PriestUpdateDTOValidator"/>, <see cref="PriestQueryDTOValidator"/>, the photo and signature
    /// validators and the row validators of the tabs): the rules of the legacy Add Pastor form, each with its catalog message.
    /// </summary>
    public class PriestValidatorTests
    {
        private static readonly byte[] _png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00];

        private static PriestDTO Valid()
        {
            return new PriestDTO
            {
                RoleId = PriestLimits.PastorRoleId,
                ParishId = 3,
                FirstName = "Mary",
                LastName = "Smith",
                BirthDate = new DateTime(1970, 5, 1),
                BloodGroupId = 1,
                DesignationId = 3,
                ContactEmail = "mary@example.org",
                Mobile = "(555) 123-4567",
                AddressLine1 = "1 Church Street",
                City = "Springfield",
                StateId = 5,
                ZipCode = "12345",
                CountryId = 1
            };
        }

        private static PriestUpdateDTO ValidUpdate()
        {
            return new PriestUpdateDTO
            {
                Id = 4,
                FirstName = "Mary",
                LastName = "Smith",
                BirthDate = new DateTime(1970, 5, 1),
                BloodGroupId = 1,
                DesignationId = 3,
                ContactEmail = "mary@example.org",
                Mobile = "(555) 123-4567",
                AddressLine1 = "1 Church Street",
                City = "Springfield",
                StateId = 5,
                ZipCode = "12345",
                CountryId = 1
            };
        }

        private static string[] Messages(PriestDTO input)
        {
            return [.. new PriestDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        private static FormFile File(byte[] content, string name)
        {
            return new FormFile(new MemoryStream(content), 0, content.Length, "image", name);
        }

        [Fact]
        public void Add_CompleteForm_IsValid()
        {
            Assert.True(new PriestDTOValidator().Validate(Valid()).IsValid);
        }

        [Fact]
        public void Add_EmptyForm_ListsTheFirstFailingRuleOfEveryField()
        {
            var errors = new PriestDTOValidator().Validate(new PriestDTO()).Errors;

            Assert.Contains(errors, error => error.PropertyName == nameof(PriestDTO.FirstName) && error.ErrorMessage == DioceseMessages.PriestFirstNameRequired);
            Assert.Contains(errors, error => error.PropertyName == nameof(PriestDTO.LastName) && error.ErrorMessage == DioceseMessages.PriestLastNameRequired);
            Assert.Contains(errors, error => error.PropertyName == nameof(PriestDTO.BirthDate) && error.ErrorMessage == DioceseMessages.PriestBirthDateRequired);
            Assert.Contains(errors, error => error.PropertyName == nameof(PriestDTO.BloodGroupId) && error.ErrorMessage == DioceseMessages.PriestBloodGroupRequired);
            Assert.Contains(errors, error => error.PropertyName == nameof(PriestDTO.DesignationId) && error.ErrorMessage == DioceseMessages.PriestDesignationRequired);
            Assert.Contains(errors, error => error.PropertyName == nameof(PriestDTO.ContactEmail) && error.ErrorMessage == DioceseMessages.EmailRequired);
            Assert.Contains(errors, error => error.PropertyName == nameof(PriestDTO.Mobile) && error.ErrorMessage == DioceseMessages.MobileRequired);
            Assert.Contains(errors, error => error.PropertyName == nameof(PriestDTO.AddressLine1) && error.ErrorMessage == DioceseMessages.AddressLine1Required);
            Assert.Contains(errors, error => error.PropertyName == nameof(PriestDTO.City) && error.ErrorMessage == DioceseMessages.CityRequired);
            Assert.Contains(errors, error => error.PropertyName == nameof(PriestDTO.StateId) && error.ErrorMessage == DioceseMessages.StateRequired);
            Assert.Contains(errors, error => error.PropertyName == nameof(PriestDTO.CountryId) && error.ErrorMessage == DioceseMessages.CountryRequired);
            Assert.Contains(errors, error => error.PropertyName == nameof(PriestDTO.ZipCode) && error.ErrorMessage == DioceseMessages.ZipCodeRequired);
            Assert.Contains(errors, error => error.PropertyName == nameof(PriestDTO.RoleId) && error.ErrorMessage == DioceseMessages.PriestRoleRequired);
        }

        [Theory]
        [InlineData(PriestLimits.BishopRoleId)]
        [InlineData(PriestLimits.PastorRoleId)]
        [InlineData(PriestLimits.AssociatePastorRoleId)]
        [InlineData(PriestLimits.AssistantPastorRoleId)]
        public void Add_ThePastorRoles_AreValid(int role)
        {
            var input = Valid();
            input.RoleId = role;

            Assert.True(new PriestDTOValidator().Validate(input).IsValid);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(8)]
        [InlineData(35)]
        public void Add_ARoleThatIsNotAPastorRole_Fails(int role)
        {
            var input = Valid();
            input.RoleId = role;

            Assert.Contains(DioceseMessages.PriestRoleRequired, Messages(input));
        }

        [Fact]
        public void Add_NoParish_IsValid()
        {
            var input = Valid();
            input.ParishId = null;

            Assert.True(new PriestDTOValidator().Validate(input).IsValid);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void Add_PastorAsParishPriestOrAsOneOfThePastors_IsValid(bool isParishPriest)
        {
            var input = Valid();
            input.RoleId = PriestLimits.PastorRoleId;
            input.ParishId = 7;
            input.IsParishPriest = isParishPriest;

            Assert.True(new PriestDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Add_ParishIdZero_Fails()
        {
            var input = Valid();
            input.ParishId = 0;

            Assert.Contains(DioceseMessages.PriestParishInvalid, Messages(input));
        }

        [Fact]
        public void Add_NamesLongerThanTheColumns_Fail()
        {
            var input = Valid();
            input.FirstName = new string('F', PriestLimits.NameMaxLength + 1);
            input.LastName = new string('L', PriestLimits.NameMaxLength + 1);
            input.MiddleName = new string('M', PriestLimits.MiddleNameMaxLength + 1);

            string[] messages = Messages(input);

            Assert.Contains(DioceseMessages.PriestFirstNameTooLong, messages);
            Assert.Contains(DioceseMessages.PriestLastNameTooLong, messages);
            Assert.Contains(DioceseMessages.PriestMiddleNameTooLong, messages);
        }

        [Fact]
        public void Add_NamesOfExactlyTheColumnLength_AreValid()
        {
            var input = Valid();
            input.FirstName = new string('F', PriestLimits.NameMaxLength);
            input.MiddleName = new string('M', PriestLimits.MiddleNameMaxLength);

            Assert.True(new PriestDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Add_BirthDateInTheFuture_Fails()
        {
            var input = Valid();
            input.BirthDate = DateTime.UtcNow.AddDays(3);

            Assert.Contains(DioceseMessages.PriestBirthDateInFuture, Messages(input));
        }

        [Theory]
        [InlineData("not-an-email")]
        [InlineData("a@")]
        public void Add_ContactEmailThatIsNotAnAddress_Fails(string email)
        {
            var input = Valid();
            input.ContactEmail = email;

            Assert.Contains(DioceseMessages.EmailInvalid, Messages(input));
        }

        [Fact]
        public void Add_ContactEmailLongerThanTheColumn_Fails()
        {
            var input = Valid();
            input.ContactEmail = new string('a', PriestLimits.EmailMaxLength) + "@example.org";

            Assert.Contains(DioceseMessages.EmailTooLong, Messages(input));
        }

        [Theory]
        [InlineData("5551234567")]
        [InlineData("(555)123-4567")]
        [InlineData("555-123-4567")]
        public void Add_MobileNotInTheFormat_Fails(string mobile)
        {
            var input = Valid();
            input.Mobile = mobile;

            Assert.Contains(DioceseMessages.MobileInvalid, Messages(input));
        }

        [Theory]
        [InlineData("1234")]
        [InlineData("123456")]
        [InlineData("12345-12")]
        public void Add_ZipCodeNotInTheFormat_Fails(string zip)
        {
            var input = Valid();
            input.ZipCode = zip;

            Assert.Contains(DioceseMessages.ZipCodeInvalid, Messages(input));
        }

        [Theory]
        [InlineData("12345")]
        [InlineData("12345-6789")]
        public void Add_ZipCodeInTheFormat_IsValid(string zip)
        {
            var input = Valid();
            input.ZipCode = zip;

            Assert.True(new PriestDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Add_MailingAddressSameAsPhysical_NeedsNoMailingFields()
        {
            var input = Valid();
            input.MailingSameAsAddress = true;
            input.MailingAddressLine1 = null;

            Assert.True(new PriestDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Add_MailingAddressDifferent_RequiresTheMailingFields()
        {
            var input = Valid();
            input.MailingSameAsAddress = false;

            string[] messages = Messages(input);

            Assert.Contains(DioceseMessages.PriestMailingAddressLine1Required, messages);
            Assert.Contains(DioceseMessages.PriestMailingCityRequired, messages);
            Assert.Contains(DioceseMessages.PriestMailingStateRequired, messages);
            Assert.Contains(DioceseMessages.PriestMailingCountryRequired, messages);
            Assert.Contains(DioceseMessages.PriestMailingZipCodeRequired, messages);
        }

        [Fact]
        public void Add_MailingAddressDifferentAndComplete_IsValid()
        {
            var input = Valid();
            input.MailingSameAsAddress = false;
            input.MailingAddressLine1 = "PO Box 4";
            input.MailingCity = "Shelbyville";
            input.MailingStateId = 5;
            input.MailingCountryId = 1;
            input.MailingZipCode = "54321";

            Assert.True(new PriestDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Add_SignInAccessWithoutLoginEmailOrPassword_Fails()
        {
            var input = Valid();
            input.HasPortalAccess = true;

            string[] messages = Messages(input);

            Assert.Contains(DioceseMessages.PriestLoginEmailRequired, messages);
            Assert.Contains(DioceseMessages.PasswordRequired, messages);
        }

        [Fact]
        public void Add_SignInAccessWithAStrongPasswordTypedTwice_IsValid()
        {
            var input = Valid();
            input.HasPortalAccess = true;
            input.LoginEmail = "mary.login@example.org";
            input.Password = "Strong#Pass1";
            input.ConfirmPassword = "Strong#Pass1";

            Assert.True(new PriestDTOValidator().Validate(input).IsValid);
        }

        [Theory]
        [InlineData("Short1#", "New Password Must Be At Least 8 Characters.")]
        [InlineData("alllowercase1#", "New Password Must Contain An Upper-Case Letter, A Lower-Case Letter, A Digit And A Special Character.")]
        public void Add_WeakPassword_Fails(string password, string expected)
        {
            var input = Valid();
            input.HasPortalAccess = true;
            input.LoginEmail = "mary.login@example.org";
            input.Password = password;
            input.ConfirmPassword = password;

            Assert.Contains(expected, Messages(input));
        }

        [Fact]
        public void Add_PasswordsThatDiffer_Fail()
        {
            var input = Valid();
            input.HasPortalAccess = true;
            input.LoginEmail = "mary.login@example.org";
            input.Password = "Strong#Pass1";
            input.ConfirmPassword = "Strong#Pass2";

            Assert.Contains(DioceseMessages.PasswordsDoNotMatch, Messages(input));
        }

        [Fact]
        public void Add_NoSignInAccess_IgnoresThePasswordRules()
        {
            var input = Valid();
            input.HasPortalAccess = false;
            input.Password = "x";

            Assert.True(new PriestDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Add_SacramentDateInTheFuture_Fails()
        {
            var input = Valid();
            input.Sacrament = new PriestSacramentDTO { BaptismDate = DateTime.UtcNow.AddDays(5) };

            Assert.Contains(DioceseMessages.PriestSacramentDateInFuture, Messages(input));
        }

        [Fact]
        public void Add_SacramentDatesOutOfOrder_Fail()
        {
            var input = Valid();
            input.Sacrament = new PriestSacramentDTO { BaptismDate = new DateTime(1990, 1, 1), EucharistDate = new DateTime(1985, 1, 1) };

            Assert.Contains(DioceseMessages.PriestSacramentDateOrder, Messages(input));
        }

        [Fact]
        public void Add_SacramentDatesInOrderWithGaps_AreValid()
        {
            var input = Valid();
            input.Sacrament = new PriestSacramentDTO { BaptismDate = new DateTime(1970, 6, 1), ConfirmationDate = new DateTime(1982, 1, 1), OrdinationDate = new DateTime(1996, 6, 1) };

            Assert.True(new PriestDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Add_SacramentTextLongerThanTheColumn_Fails()
        {
            var input = Valid();
            input.Sacrament = new PriestSacramentDTO { BaptismGodFather = new string('G', PriestLimits.SacramentPersonMaxLength + 1) };

            Assert.Contains(DioceseMessages.PriestSacramentTextTooLong, Messages(input));
        }

        [Fact]
        public void Add_EducationRowWithoutLevelOrInstitution_Fails()
        {
            var input = Valid();
            input.Education = [new PriestEducationDTO { YearOfPassing = 2000 }];

            string[] messages = Messages(input);

            Assert.Contains(DioceseMessages.PriestEducationLevelRequired, messages);
        }

        [Fact]
        public void Add_EducationAboveLevelThreeWithoutProgram_Fails()
        {
            var input = Valid();
            input.Education = [new PriestEducationDTO { EducationLevelId = 4, Institution = "College", YearOfPassing = 2000 }];

            Assert.Contains(DioceseMessages.PriestEducationProgramRequired, Messages(input));
        }

        [Fact]
        public void Add_EducationAboveLevelThreeWithProgram_IsValid()
        {
            var input = Valid();
            input.Education = [new PriestEducationDTO { EducationLevelId = 4, EducationProgramId = 2, Institution = "College", YearOfPassing = 2000 }];

            Assert.True(new PriestDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Add_EducationUpToLevelThreeWithAProgram_Fails()
        {
            var input = Valid();
            input.Education = [new PriestEducationDTO { EducationLevelId = 3, EducationProgramId = 2, Institution = "School", YearOfPassing = 1980 }];

            Assert.Contains(DioceseMessages.PriestEducationInvalid, Messages(input));
        }

        [Theory]
        [InlineData(1899)]
        [InlineData(3000)]
        public void Add_EducationYearOutOfRange_Fails(int year)
        {
            var input = Valid();
            input.Education = [new PriestEducationDTO { EducationLevelId = 3, Institution = "School", YearOfPassing = year }];

            Assert.Contains(DioceseMessages.PriestEducationYearInvalid, Messages(input));
        }

        [Fact]
        public void Add_EducationInstitutionLongerThanTheColumn_Fails()
        {
            var input = Valid();
            input.Education = [new PriestEducationDTO { EducationLevelId = 3, Institution = new string('I', PriestLimits.InstitutionMaxLength + 1), YearOfPassing = 1980 }];

            Assert.Contains(DioceseMessages.PriestInstitutionTooLong, Messages(input));
        }

        [Fact]
        public void Add_FormationRowWithoutRequiredValues_Fails()
        {
            var input = Valid();
            input.Formation = [new PriestFormationDTO()];

            string[] messages = Messages(input);

            Assert.Contains(DioceseMessages.PriestFormationStageRequired, messages);
        }

        [Fact]
        public void Add_FormationDateToBeforeDateFrom_Fails()
        {
            var input = Valid();
            input.Formation = [new PriestFormationDTO { FormationStageId = 2, Institution = "Seminary", Head = "Rector", DateFrom = new DateTime(2000, 1, 1), DateTo = new DateTime(1999, 1, 1) }];

            Assert.Contains(DioceseMessages.PriestFormationDatesOrder, Messages(input));
        }

        [Fact]
        public void Add_FormationDateInTheFuture_Fails()
        {
            var input = Valid();
            input.Formation = [new PriestFormationDTO { FormationStageId = 2, Institution = "Seminary", Head = "Rector", DateFrom = new DateTime(2000, 1, 1), DateTo = DateTime.UtcNow.AddYears(2) }];

            Assert.Contains(DioceseMessages.PriestFormationDateInFuture, Messages(input));
        }

        [Fact]
        public void Add_CompleteFormationRow_IsValid()
        {
            var input = Valid();
            input.Formation = [new PriestFormationDTO { FormationStageId = 2, Institution = "Seminary", Head = "Rector", DateFrom = new DateTime(1990, 1, 1), DateTo = new DateTime(1994, 1, 1), Place = "Town" }];

            Assert.True(new PriestDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Update_CompleteForm_IsValid()
        {
            Assert.True(new PriestUpdateDTOValidator().Validate(ValidUpdate()).IsValid);
        }

        [Fact]
        public void Update_MissingId_Fails()
        {
            var input = ValidUpdate();
            input.Id = 0;

            Assert.Contains(new PriestUpdateDTOValidator().Validate(input).Errors, error => error.ErrorMessage == DioceseMessages.PriestIdRequired);
        }

        [Fact]
        public void Update_EmptyPassword_KeepsTheCurrentOne()
        {
            var input = ValidUpdate();
            input.HasPortalAccess = true;
            input.LoginEmail = "mary.login@example.org";
            input.Password = null;

            Assert.True(new PriestUpdateDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Update_NewPasswordThatIsWeak_Fails()
        {
            var input = ValidUpdate();
            input.Password = "weak";
            input.ConfirmPassword = "weak";

            Assert.Contains(new PriestUpdateDTOValidator().Validate(input).Errors, error => error.ErrorMessage == DioceseMessages.NewPasswordTooShort);
        }

        [Fact]
        public void Update_NewPasswordNotConfirmed_Fails()
        {
            var input = ValidUpdate();
            input.Password = "Strong#Pass1";
            input.ConfirmPassword = "Other#Pass1";

            Assert.Contains(new PriestUpdateDTOValidator().Validate(input).Errors, error => error.ErrorMessage == DioceseMessages.PasswordsDoNotMatch);
        }

        [Fact]
        public void Query_DefaultValues_AreValid()
        {
            Assert.True(new PriestQueryDTOValidator().Validate(new PriestQueryDTO()).IsValid);
        }

        [Fact]
        public void Query_PageSizeAboveTheMaximum_Fails()
        {
            Assert.False(new PriestQueryDTOValidator().Validate(new PriestQueryDTO { PageSize = 1000 }).IsValid);
        }

        [Fact]
        public void Photo_PngOfTheAllowedSize_IsValid()
        {
            var input = new PriestPhotoDTO { Id = 3, Image = File(_png, "photo.png") };

            Assert.True(new PriestPhotoDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Photo_WithoutAnImage_FailsWithImageRequired()
        {
            var errors = new PriestPhotoDTOValidator().Validate(new PriestPhotoDTO { Id = 3 }).Errors;

            Assert.Contains(errors, error => error.ErrorMessage == DioceseMessages.ImageRequired);
        }

        [Fact]
        public void Photo_TextWithAPngExtension_FailsWithImageInvalidType()
        {
            var input = new PriestPhotoDTO { Id = 3, Image = File("<script>alert(1)</script>"u8.ToArray(), "photo.png") };

            Assert.Contains(new PriestPhotoDTOValidator().Validate(input).Errors, error => error.ErrorMessage == DioceseMessages.ImageInvalidType);
        }

        [Fact]
        public void Photo_LargerThanOneMegabyte_FailsWithPriestImageTooLarge()
        {
            byte[] big = new byte[PriestLimits.ImageMaxBytes + 1];
            _png.CopyTo(big, 0);

            var errors = new PriestPhotoDTOValidator().Validate(new PriestPhotoDTO { Id = 3, Image = File(big, "photo.png") }).Errors;

            Assert.Contains(errors, error => error.ErrorMessage == DioceseMessages.PriestImageTooLarge);
        }

        [Fact]
        public void Photo_WithoutThePastor_FailsWithPriestIdRequired()
        {
            var errors = new PriestPhotoDTOValidator().Validate(new PriestPhotoDTO { Image = File(_png, "photo.png") }).Errors;

            Assert.Contains(errors, error => error.ErrorMessage == DioceseMessages.PriestIdRequired);
        }

        [Fact]
        public void Signature_PngAndJpeg_AreValid()
        {
            byte[] jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 0x00];

            Assert.True(new PriestSignatureDTOValidator().Validate(new PriestSignatureDTO { Id = 3, Image = File(_png, "sign.PNG") }).IsValid);
            Assert.True(new PriestSignatureDTOValidator().Validate(new PriestSignatureDTO { Id = 3, Image = File(jpeg, "sign.jpeg") }).IsValid);
        }

        [Fact]
        public void Signature_PngContentWithAJpgExtension_FailsWithImageInvalidType()
        {
            var input = new PriestSignatureDTO { Id = 3, Image = File(_png, "sign.jpg") };

            Assert.Contains(new PriestSignatureDTOValidator().Validate(input).Errors, error => error.ErrorMessage == DioceseMessages.ImageInvalidType);
        }

        [Fact]
        public void Signature_LargerThanOneMegabyte_FailsWithPriestImageTooLarge()
        {
            byte[] big = new byte[PriestLimits.ImageMaxBytes + 1];
            _png.CopyTo(big, 0);

            var errors = new PriestSignatureDTOValidator().Validate(new PriestSignatureDTO { Id = 3, Image = File(big, "sign.png") }).Errors;

            Assert.Contains(errors, error => error.ErrorMessage == DioceseMessages.PriestImageTooLarge);
        }

        [Theory]
        [InlineData("Text <b>bold</b>")]
        [InlineData("Text<img src=x onerror=alert(1)>")]
        public void FirstName_WithMarkup_FailsWithHasMarkup(string value)
        {
            var input = Valid();
            input.FirstName = value;

            string[] messages = [.. new PriestDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];

            Assert.Contains(DioceseMessages.FirstNameHasMarkup, messages);
        }

        [Theory]
        [InlineData("Text <b>bold</b>")]
        [InlineData("Text<img src=x onerror=alert(1)>")]
        public void MiddleName_WithMarkup_FailsWithHasMarkup(string value)
        {
            var input = Valid();
            input.MiddleName = value;

            string[] messages = [.. new PriestDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];

            Assert.Contains(DioceseMessages.MiddleNameHasMarkup, messages);
        }

        [Theory]
        [InlineData("Text <b>bold</b>")]
        [InlineData("Text<img src=x onerror=alert(1)>")]
        public void LastName_WithMarkup_FailsWithHasMarkup(string value)
        {
            var input = Valid();
            input.LastName = value;

            string[] messages = [.. new PriestDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];

            Assert.Contains(DioceseMessages.LastNameHasMarkup, messages);
        }
    }
}
