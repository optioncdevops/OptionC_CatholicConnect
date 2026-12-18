namespace CatholicConnect.Parish.API.Tests.Validators.Family
{
    /// <summary>
    /// Tests for <see cref="PhysicalAddressDTOValidator"/>, <see cref="FamilyBaseDTOValidator"/> (through the forms that include it), <see cref="FamilyMemberDTOValidator"/>,
    /// <see cref="FamilyDTOValidator"/>, <see cref="FamilyUpdateDTOValidator"/>, <see cref="FamilyBulkUpdateDTOValidator"/>, <see cref="FamilyContactDTOValidator"/>,
    /// <see cref="FamilyAddressDTOValidator"/> and <see cref="FamilyHouseholdQueryDTOValidator"/>: a valid form passes and each failing rule gives its catalog message.
    /// </summary>
    public class FamilyValidatorTests
    {
        private static void Fill(FamilyContactDTO input)
        {
            input.Name = "The Smiths";
            input.HomePhone = "(555) 123-4567";
            input.Email = "smiths@example.org";
            input.AddressLine1 = "1 Main St";
            input.City = "Springfield";
            input.StateId = 5;
            input.ZipCode = "12345";
            input.CountryId = 1;
        }

        private static FamilyMemberDTO Member()
        {
            return new FamilyMemberDTO
            {
                FirstName = "John",
                LastName = "Smith",
                DateOfBirth = new DateTime(1980, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                Gender = 0,
                EthnicityId = 1,
                RelationshipTypeId = 1,
                Mobile = "(555) 123-4567",
                BloodGroupId = 1
            };
        }

        private static FamilyDTO Family()
        {
            var input = new FamilyDTO { Members = [Member()] };
            Fill(input);
            return input;
        }

        private static FamilyUpdateDTO Update()
        {
            var input = new FamilyUpdateDTO { Id = 4 };
            Fill(input);
            return input;
        }

        private static string[] Messages(FamilyDTO input)
        {
            return [.. new FamilyDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        private static string[] Messages(FamilyUpdateDTO input)
        {
            return [.. new FamilyUpdateDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        private static string[] Messages(FamilyBulkUpdateDTO input)
        {
            return [.. new FamilyBulkUpdateDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void Family_ValidFormWithOneMember_IsValid()
        {
            Assert.Empty(Messages(Family()));
        }

        [Fact]
        public void Update_ValidForm_IsValid()
        {
            Assert.Empty(Messages(Update()));
        }

        [Fact]
        public void PhysicalAddress_ValidAddress_IsValid()
        {
            var input = Update();

            Assert.True(new PhysicalAddressDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void PhysicalAddress_EmptyAddress_ReportsOnlyTheAddressFields()
        {
            var errors = new PhysicalAddressDTOValidator().Validate(new FamilyUpdateDTO()).Errors.Select(error => error.ErrorMessage);

            Assert.Equal([ParishMessages.Address1Required, ParishMessages.CityRequired, ParishMessages.CountryRequired, ParishMessages.ZipRequired], errors);
        }

        [Fact]
        public void Update_RequiredFieldsMissing_ReportEachOne()
        {
            var input = new FamilyUpdateDTO();

            Assert.Equal([ParishMessages.FamilyNameRequired, ParishMessages.HomePhoneRequired, ParishMessages.ParishEmailRequired, ParishMessages.Address1Required, ParishMessages.CityRequired, ParishMessages.CountryRequired, ParishMessages.ZipRequired, ParishMessages.FamilyInvalid], Messages(input));
        }

        [Fact]
        public void Update_MailingAddressDiffersAndIsEmpty_ReportsTheMailingFields()
        {
            var input = Update();
            input.IsMailingSameAsPhysical = false;

            Assert.Equal([ParishMessages.Address1Required, ParishMessages.CityRequired, ParishMessages.CountryRequired, ParishMessages.ZipRequired], Messages(input));
        }

        [Fact]
        public void Update_MailingAddressSameAsPhysical_IgnoresTheMailingFields()
        {
            var input = Update();
            input.MailingZipCode = new string('1', 11);

            Assert.Empty(Messages(input));
        }

        [Theory]
        [InlineData("1234")]
        [InlineData("12345-67")]
        public void Update_UnitedStatesZipInTheWrongFormat_FailsWithZipInvalid(string zip)
        {
            var input = Update();
            input.ZipCode = zip;

            Assert.Equal([ParishMessages.ZipInvalidUnitedStates], Messages(input));
        }

        [Fact]
        public void Update_HomePhoneWithTooFewDigits_FailsWithPhoneInvalid()
        {
            var input = Update();
            input.HomePhone = "555-1234";

            Assert.Equal([ParishMessages.HomePhoneInvalid], Messages(input));
        }

        [Fact]
        public void Family_NoMember_FailsWithNoMember()
        {
            var input = Family();
            input.Members = [];

            Assert.Equal([ParishMessages.NoMember], Messages(input));
        }

        [Fact]
        public void Family_TwoHeads_FailsWithOneHeadOnly()
        {
            var input = Family();
            var second = Member();
            input.Members[0].IsHead = true;
            second.IsHead = true;
            input.Members.Add(second);

            Assert.Equal([ParishMessages.OneHeadOnly], Messages(input));
        }

        [Fact]
        public void Family_SameSignInEmailTwice_FailsWithLoginEmailExists()
        {
            var input = Family();
            var second = Member();
            input.Members[0].HasPortalAccess = true;
            input.Members[0].LoginEmail = "John@Example.org";
            input.Members[0].Password = "Secret@123";
            second.HasPortalAccess = true;
            second.LoginEmail = "john@example.org";
            second.Password = "Secret@123";
            input.Members.Add(second);

            Assert.Equal([ParishMessages.LoginEmailExists], Messages(input));
        }

        [Fact]
        public void Family_MemberRowMissingItsFields_ReportsEachOne()
        {
            var input = Family();
            input.Members = [new FamilyMemberDTO()];

            Assert.Equal([ParishMessages.FirstNameRequired, ParishMessages.LastNameRequired, ParishMessages.DateOfBirthRequired, ParishMessages.GenderRequired, ParishMessages.EthnicityRequired, ParishMessages.RelationshipRequired, ParishMessages.MobileRequired], Messages(input));
        }

        /// <summary>The blood group of a family member is optional (script 894): none is valid, a given one must be a list id.</summary>
        [Fact]
        public void Family_MemberBloodGroup_IsOptionalButMustBeAListId()
        {
            var input = Family();
            input.Members[0].BloodGroupId = null;
            Assert.Empty(Messages(input));

            input.Members[0].BloodGroupId = 0;
            Assert.Equal([ParishMessages.ParishSelectionInvalid], Messages(input));
        }

        [Fact]
        public void Family_MemberWithAccessAndNoSignInData_FailsWithSignInDataRequired()
        {
            var input = Family();
            input.Members[0].HasPortalAccess = true;

            Assert.Equal([ParishMessages.SignInDataRequired, ParishMessages.SignInDataRequired], Messages(input));
        }

        /// <summary>A member row under 18 cannot have sign-in access.</summary>
        [Fact]
        public void Family_MemberUnder18WithAccess_FailsWithSignInUnderAge()
        {
            var input = Family();
            input.Members[0].DateOfBirth = DateTime.UtcNow.Date.AddYears(-MemberLimits.SignInMinimumAge).AddDays(1);
            input.Members[0].HasPortalAccess = true;
            input.Members[0].LoginEmail = "john@example.org";
            input.Members[0].Password = "Secret@123";

            Assert.Equal([ParishMessages.SignInUnderAge], Messages(input));
        }

        [Fact]
        public void Family_MemberWithAWeakPassword_FailsWithPasswordInvalid()
        {
            var input = Family();
            input.Members[0].HasPortalAccess = true;
            input.Members[0].LoginEmail = "john@example.org";
            input.Members[0].Password = "weak";

            Assert.Equal([ParishMessages.PasswordInvalid], Messages(input));
        }

        [Fact]
        public void Bulk_ValidForm_IsValid()
        {
            Assert.Empty(Messages(new FamilyBulkUpdateDTO { FamilyIds = [1, 2], IsActive = false }));
        }

        [Fact]
        public void Bulk_EmptyForm_FailsWithNoFamilyAndNoField()
        {
            Assert.Equal([ParishMessages.BulkNoFamily, ParishMessages.BulkNoField], Messages(new FamilyBulkUpdateDTO()));
        }

        [Fact]
        public void Bulk_MoreThanFiveHundredFamilies_FailsWithTooMany()
        {
            var input = new FamilyBulkUpdateDTO { FamilyIds = [.. Enumerable.Range(1, FamilyLimits.BulkMaxFamilies + 1)], IsActive = true };

            Assert.Equal([ParishMessages.BulkTooManyFamilies], Messages(input));
        }

        [Fact]
        public void Bulk_CopyPhysicalToMailingAlone_CountsAsAField()
        {
            Assert.True(FamilyBulkUpdateDTOValidator.HasAField(new FamilyBulkUpdateDTO { CopyPhysicalToMailing = true }));
            Assert.False(FamilyBulkUpdateDTOValidator.HasAField(new FamilyBulkUpdateDTO()));
        }

        [Fact]
        public void Family_FiftyMembers_IsValid()
        {
            var input = Family();
            input.Members = [.. Enumerable.Range(0, FamilyLimits.NewFamilyMaxMembers).Select(_ => Member())];

            Assert.Empty(Messages(input));
        }

        [Fact]
        public void Family_MoreThanFiftyMembers_FailsWithTooManyMembers()
        {
            var input = Family();
            input.Members = [.. Enumerable.Range(0, FamilyLimits.NewFamilyMaxMembers + 1).Select(_ => Member())];

            Assert.Equal([ParishMessages.TooManyMembers], Messages(input));
        }

        [Fact]
        public void Family_CodeLongerThanTheColumn_FailsWithFamilyCodeTooLong()
        {
            var input = Family();
            input.Code = new string('C', FamilyLimits.CodeMaxLength + 1);

            Assert.Equal([ParishMessages.FamilyCodeTooLong], Messages(input));
        }

        [Fact]
        public void Family_MemberWithAnInvalidEmail_FailsWithParishEmailInvalid()
        {
            var input = Family();
            input.Members[0].Email = "not-an-email";

            Assert.Equal([ParishMessages.ParishEmailInvalid], Messages(input));
        }

        [Theory]
        [InlineData("abc")]
        [InlineData("555-1234")]
        public void Family_MemberWithAnInvalidMobile_FailsWithMobileInvalid(string mobile)
        {
            var input = Family();
            input.Members[0].Mobile = mobile;

            Assert.Equal([ParishMessages.MobileInvalid], Messages(input));
        }

        [Fact]
        public void Family_MemberBornInTheFuture_FailsWithDateOfBirthInFuture()
        {
            var input = Family();
            input.Members[0].DateOfBirth = DateTime.UtcNow.AddDays(3);

            Assert.Equal([ParishMessages.DateOfBirthInFuture], Messages(input));
        }

        [Theory]
        [InlineData("abc")]
        [InlineData("555-1234")]
        public void Bulk_HomePhoneInvalid_FailsWithHomePhoneInvalid(string phone)
        {
            var input = new FamilyBulkUpdateDTO { FamilyIds = [1], HomePhone = phone };

            Assert.Equal([ParishMessages.HomePhoneInvalid], Messages(input));
        }

        [Fact]
        public void Bulk_FamilyIdNotPositive_FailsWithParishSelectionInvalid()
        {
            var input = new FamilyBulkUpdateDTO { FamilyIds = [1, 0, -2], IsActive = true };

            Assert.Equal([ParishMessages.ParishSelectionInvalid], Messages(input));
        }

        [Fact]
        public void Bulk_MailingCountryZero_FailsWithCountryRequired()
        {
            var input = new FamilyBulkUpdateDTO { FamilyIds = [1], MailingCountryId = 0 };

            Assert.Equal([ParishMessages.CountryRequired], Messages(input));
        }

        [Fact]
        public void Contact_ValidForm_IsValid()
        {
            var input = new FamilyContactDTO();
            Fill(input);

            Assert.True(new FamilyContactDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Contact_InvalidEmail_FailsWithParishEmailInvalid()
        {
            var input = new FamilyContactDTO();
            Fill(input);
            input.Email = "not-an-email";

            var errors = new FamilyContactDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage);

            Assert.Equal([ParishMessages.ParishEmailInvalid], errors);
        }

        /// <summary>A new family is created as its own household by default and then needs no household.</summary>
        [Fact]
        public void Family_CreatedAsHouseholdByDefault_NeedsNoHousehold()
        {
            var input = Family();

            Assert.True(input.CreateAsHousehold);
            Assert.Null(input.HouseholdId);
            Assert.Empty(Messages(input));
        }

        /// <summary>A family added to an existing household with a household chosen passes.</summary>
        [Fact]
        public void Family_AddedToAHousehold_IsValid()
        {
            var input = Family();
            input.CreateAsHousehold = false;
            input.HouseholdId = 3;

            Assert.Empty(Messages(input));
        }

        /// <summary>A family added to an existing household without a household fails with FamilyHouseholdRequired.</summary>
        [Fact]
        public void Family_AddedToAHouseholdWithoutOne_FailsWithFamilyHouseholdRequired()
        {
            var input = Family();
            input.CreateAsHousehold = false;

            Assert.Equal([ParishMessages.FamilyHouseholdRequired], Messages(input));
        }

        /// <summary>A household identifier that is not positive fails with HouseholdInvalid.</summary>
        /// <param name="householdId">The household identifier.</param>
        [Theory]
        [InlineData(0)]
        [InlineData(-4)]
        public void Family_AddedToAHouseholdNotPositive_FailsWithHouseholdInvalid(int householdId)
        {
            var input = Family();
            input.CreateAsHousehold = false;
            input.HouseholdId = householdId;

            Assert.Equal([ParishMessages.HouseholdInvalid], Messages(input));
        }

        /// <summary>A household sent while the family is created as its own household fails with FamilyHouseholdNotExpected.</summary>
        [Fact]
        public void Family_CreatedAsHouseholdWithAHousehold_FailsWithFamilyHouseholdNotExpected()
        {
            var input = Family();
            input.HouseholdId = 3;

            Assert.Equal([ParishMessages.FamilyHouseholdNotExpected], Messages(input));
        }

        /// <summary>The contact form still requires the family name, on top of the address rules.</summary>
        [Fact]
        public void Contact_NameMissing_FailsWithFamilyNameRequired()
        {
            var input = new FamilyContactDTO();
            Fill(input);
            input.Name = string.Empty;

            var errors = new FamilyContactDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage);

            Assert.Equal([ParishMessages.FamilyNameRequired], errors);
        }

        /// <summary>The address validator checks the phone, e-mail and addresses and never the name.</summary>
        [Fact]
        public void Address_ValidAddressWithoutAName_IsValid()
        {
            var input = new FamilyContactDTO();
            Fill(input);
            input.Name = string.Empty;

            Assert.True(new FamilyAddressDTOValidator().Validate(input).IsValid);
        }

        /// <summary>An empty address form reports the phone, e-mail and physical address fields in order.</summary>
        [Fact]
        public void Address_EmptyForm_ReportsEachRequiredField()
        {
            var errors = new FamilyAddressDTOValidator().Validate(new FamilyContactDTO()).Errors.Select(error => error.ErrorMessage);

            Assert.Equal([ParishMessages.HomePhoneRequired, ParishMessages.ParishEmailRequired, ParishMessages.Address1Required, ParishMessages.CityRequired, ParishMessages.CountryRequired, ParishMessages.ZipRequired], errors);
        }

        /// <summary>The household choices accept the default paging and a search at the limit.</summary>
        [Fact]
        public void HouseholdQuery_DefaultPagingAndSearchAtTheLimit_IsValid()
        {
            Assert.True(new FamilyHouseholdQueryDTOValidator().Validate(new FamilyHouseholdQueryDTO { Search = new string('a', Constant.Paging.MaxSearchLength) }).IsValid);
        }

        /// <summary>The shared paging and search rules apply to the household choices.</summary>
        [Fact]
        public void HouseholdQuery_PagingOrSearchOutOfRange_FailsWithTheSharedMessages()
        {
            var validator = new FamilyHouseholdQueryDTOValidator();

            Assert.Equal([ValidationMessages.PageSizeInvalid], validator.Validate(new FamilyHouseholdQueryDTO { PageSize = 0 }).Errors.Select(error => error.ErrorMessage));
            Assert.Equal([ValidationMessages.SearchTooLong], validator.Validate(new FamilyHouseholdQueryDTO { Search = new string('a', Constant.Paging.MaxSearchLength + 1) }).Errors.Select(error => error.ErrorMessage));
        }
    }
}
