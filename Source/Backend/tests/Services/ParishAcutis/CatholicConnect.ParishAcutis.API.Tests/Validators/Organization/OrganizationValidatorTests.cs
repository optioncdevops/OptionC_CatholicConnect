namespace CatholicConnect.ParishAcutis.API.Tests.Validators.Organization
{
    /// <summary>
    /// Tests for <see cref="OrganizationQueryDTOValidator"/>: the defaults and a full valid query pass; each failing paging, search and sort rule gives its catalog
    /// message.
    /// </summary>
    public class OrganizationValidatorTests
    {
        private static string[] Errors(OrganizationQueryDTO query)
        {
            return [.. new OrganizationQueryDTOValidator().Validate(query).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void Query_Defaults_IsValid()
        {
            Assert.Empty(Errors(new OrganizationQueryDTO()));
        }

        [Fact]
        public void Query_FullValidValues_IsValid()
        {
            Assert.Empty(Errors(new OrganizationQueryDTO { PageNumber = 3, PageSize = Constant.Paging.MaxPageSize, Search = "Yes", SortBy = "endDate", SortDescending = true }));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void Query_PageNumberBelowOne_FailsWithItsMessage(int pageNumber)
        {
            Assert.Contains(ValidationMessages.PageNumberInvalid, Errors(new OrganizationQueryDTO { PageNumber = pageNumber }));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(Constant.Paging.MaxPageSize + 1)]
        public void Query_PageSizeOutOfRange_FailsWithItsMessage(int pageSize)
        {
            Assert.Contains(ValidationMessages.PageSizeInvalid, Errors(new OrganizationQueryDTO { PageSize = pageSize }));
        }

        [Fact]
        public void Query_SearchTooLong_FailsWithItsMessage()
        {
            Assert.Contains(ValidationMessages.SearchTooLong, Errors(new OrganizationQueryDTO { Search = new string('a', Constant.Paging.MaxSearchLength + 1) }));
        }

        [Fact]
        public void Query_SortByNotAName_FailsWithItsMessage()
        {
            Assert.Contains(ValidationMessages.SortByInvalid, Errors(new OrganizationQueryDTO { SortBy = "name; DROP" }));
        }

        private static OrganizationCreateDTO ValidCreate()
        {
            return new OrganizationCreateDTO
            {
                OrganizationName = "Saint Test Parish",
                Address = "1 Test Street",
                City = "Testville",
                State = "AL",
                ZipCode = "12345",
                Country = "United States",
                PhoneNumber = "5550000000",
                Fax = "5550000001",
                IsDmsAccess = true,
                IsEventAccess = false,
                DmsStartDate = DateTime.Today,
                DmsEndDate = DateTime.Today.AddYears(1),
                Email = "admin@example.org",
                AdminPassword = "Strong#Pass1"
            };
        }

        private static OrganizationUpdateDTO ValidUpdate()
        {
            var create = ValidCreate();
            return new OrganizationUpdateDTO
            {
                OrganizationId = 1005,
                OrganizationName = create.OrganizationName,
                Address = create.Address,
                City = create.City,
                State = create.State,
                ZipCode = create.ZipCode,
                Country = create.Country,
                PhoneNumber = create.PhoneNumber,
                Fax = create.Fax,
                DmsStartDate = DateTime.Today.AddYears(-2),
                DmsEndDate = DateTime.Today.AddYears(-1)
            };
        }

        private static string[] CreateErrors(Action<OrganizationCreateDTO> change)
        {
            var input = ValidCreate();
            change(input);
            return [.. new OrganizationCreateDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void Create_ValidForm_IsValid()
        {
            Assert.True(new OrganizationCreateDTOValidator().Validate(ValidCreate()).IsValid);
        }

        [Fact]
        public void Update_ValidFormWithPastDates_IsValid()
        {
            Assert.True(new OrganizationUpdateDTOValidator().Validate(ValidUpdate()).IsValid);
        }

        [Theory]
        [InlineData(nameof(OrganizationCreateDTO.OrganizationName), "Organization Name Is Required.")]
        [InlineData(nameof(OrganizationCreateDTO.Address), "Address Is Required.")]
        [InlineData(nameof(OrganizationCreateDTO.City), "City Is Required.")]
        [InlineData(nameof(OrganizationCreateDTO.State), "State Is Required.")]
        [InlineData(nameof(OrganizationCreateDTO.ZipCode), "Zip Code Is Required.")]
        [InlineData(nameof(OrganizationCreateDTO.Country), "Country Is Required.")]
        [InlineData(nameof(OrganizationCreateDTO.PhoneNumber), "Phone Number Is Required.")]
        [InlineData(nameof(OrganizationCreateDTO.Fax), "Fax Is Required.")]
        [InlineData(nameof(OrganizationCreateDTO.Email), "Email Is Required.")]
        [InlineData(nameof(OrganizationCreateDTO.AdminPassword), "Password Is Required.")]
        public void Create_EmptyRequiredText_FailsWithOnlyItsRequiredMessage(string property, string message)
        {
            string[] errors = CreateErrors(input => typeof(OrganizationCreateDTO).GetProperty(property)!.SetValue(input, string.Empty));

            Assert.Equal([message], errors);
        }

        [Fact]
        public void Create_TooLongName_FailsWithItsMessage()
        {
            Assert.Equal(["Organization Name Must Be At Most 250 Characters."], CreateErrors(input => input.OrganizationName = new string('a', OrganizationLimits.NameMaxLength + 1)));
        }

        [Fact]
        public void Create_CityWithDigits_FailsWithItsMessage()
        {
            Assert.Equal(["City Cannot Contain Numbers."], CreateErrors(input => input.City = "Town 9"));
        }

        [Fact]
        public void Create_StateNotTwoLetters_FailsWithItsMessage()
        {
            Assert.Equal(["State Is Required."], CreateErrors(input => input.State = "ALA"));
        }

        [Theory]
        [InlineData("1234")]
        [InlineData("12345-12")]
        public void Create_BadZipCode_FailsWithItsMessage(string zipCode)
        {
            Assert.Equal(["Zip Code Must Be 5 Digits Or In The Format Of Zip+4."], CreateErrors(input => input.ZipCode = zipCode));
        }

        [Fact]
        public void Create_ZipPlusFour_IsValid()
        {
            Assert.Empty(CreateErrors(input => input.ZipCode = "12345-6789"));
        }

        [Fact]
        public void Create_PhoneOrFaxNotTenDigits_FailsWithItsMessage()
        {
            Assert.Equal(["Phone Number Must Be 10 Digits."], CreateErrors(input => input.PhoneNumber = "555-000"));
            Assert.Equal(["Fax Must Be 10 Digits."], CreateErrors(input => input.Fax = "55500000001"));
        }

        [Fact]
        public void Create_MissingDates_FailWithTheirMessages()
        {
            Assert.Equal(["Start Date Is Required."], CreateErrors(input => input.DmsStartDate = null));
            Assert.Equal(["End Date Is Required."], CreateErrors(input => input.DmsEndDate = null));
        }

        [Fact]
        public void Create_EndBeforeStart_FailsWithItsMessage()
        {
            Assert.Equal(["End Date Cannot Be Less Than Start Date."], CreateErrors(input => input.DmsEndDate = DateTime.Today.AddDays(-1)));
        }

        [Fact]
        public void Create_StartInThePast_FailsWithItsMessage()
        {
            string[] errors = CreateErrors(input =>
            {
                input.DmsStartDate = DateTime.Today.AddDays(-1);
                input.DmsEndDate = DateTime.Today;
            });

            Assert.Equal(["Start Date Cannot Be Before Today."], errors);
        }

        [Fact]
        public void Create_BadEmail_FailsWithItsMessage()
        {
            Assert.Equal(["Enter A Valid Email Address."], CreateErrors(input => input.Email = "not-an-email"));
            Assert.Equal(["Email Must Be At Most 50 Characters."], CreateErrors(input => input.Email = new string('a', 45) + "@x.org"));
        }

        [Theory]
        [InlineData("Ab1#", "Password Must Be At Least 8 Characters.")]
        [InlineData("abcdefg1#", "Password Must Contain An Upper-Case Letter, A Lower-Case Letter, A Number And One Of !@#$%&.")]
        [InlineData("Abcdefg1*", "Password Must Contain An Upper-Case Letter, A Lower-Case Letter, A Number And One Of !@#$%&.")]
        public void Create_WeakPassword_FailsWithDonorsMessage(string password, string message)
        {
            Assert.Equal([message], CreateErrors(input => input.AdminPassword = password));
        }

        [Fact]
        public void Create_PasswordTooLong_FailsWithItsMessage()
        {
            Assert.Equal(["Password Must Be At Most 50 Characters."], CreateErrors(input => input.AdminPassword = "Aa1#" + new string('x', OrganizationLimits.PasswordMaxLength)));
        }

        [Fact]
        public void Update_NoOrganizationId_FailsWithItsMessage()
        {
            var input = ValidUpdate();
            input.OrganizationId = 0;

            Assert.Equal(["Organization Is Required."], new OrganizationUpdateDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage));
        }

        private static string[] LogoErrors(int organizationId, string? name, byte[]? content)
        {
            var input = new OrganizationLogoDTO { OrganizationId = organizationId, Image = name is null || content is null ? null : new FormFile(new MemoryStream(content), 0, content.Length, "image", name) };
            return [.. new OrganizationLogoDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void Logo_PngWithPngName_IsValid()
        {
            Assert.Empty(LogoErrors(1005, "crest.png", [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1]));
        }

        [Fact]
        public void Logo_JpegWithJpgName_IsValid()
        {
            Assert.Empty(LogoErrors(1005, "crest.jpg", [0xFF, 0xD8, 0xFF, 0xE0, 0, 0x10, 0x4A, 0x46, 0x49]));
        }

        [Fact]
        public void Logo_PngContentWithJpgName_FailsWithItsMessage()
        {
            Assert.Equal([ParishAcutisMessages.LogoInvalidType], LogoErrors(1005, "crest.jpg", [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1]));
        }

        [Fact]
        public void Logo_NoImage_FailsWithItsMessage()
        {
            Assert.Equal([ParishAcutisMessages.LogoRequired], LogoErrors(1005, null, null));
        }

        [Fact]
        public void Logo_NotAnImage_FailsWithItsMessage()
        {
            Assert.Equal([ParishAcutisMessages.LogoInvalidType], LogoErrors(1005, "crest.png", [1, 2, 3, 4, 5, 6, 7, 8, 9]));
        }

        [Fact]
        public void Logo_TooLarge_FailsWithItsMessage()
        {
            Assert.Equal([ParishAcutisMessages.LogoTooLarge], LogoErrors(1005, "crest.png", new byte[OrganizationLimits.LogoMaxBytes + 1]));
        }

        [Fact]
        public void Logo_NoOrganization_FailsWithItsMessage()
        {
            Assert.Equal(["Organization Is Required."], LogoErrors(0, "crest.png", [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1]));
        }

        private static string[] AccessErrors(List<OrganizationAccessItemDTO> items)
        {
            return [.. new OrganizationAccessDTOValidator().Validate(new OrganizationAccessDTO { Items = items }).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void Access_OneValidRow_IsValid()
        {
            Assert.Empty(AccessErrors([new OrganizationAccessItemDTO { OrganizationId = 1005, IsDmsAccess = true }]));
        }

        [Fact]
        public void Access_NoRow_FailsWithItsMessage()
        {
            Assert.Equal(["Select At Least One Row To Save."], AccessErrors([]));
        }

        [Fact]
        public void Access_MoreThanOnePage_FailsWithItsMessage()
        {
            Assert.Equal(["At Most 100 Rows Can Be Saved At Once."], AccessErrors([.. Enumerable.Range(1, OrganizationLimits.AccessItemsMax + 1).Select(id => new OrganizationAccessItemDTO { OrganizationId = id })]));
        }

        [Fact]
        public void Access_SameOrganisationTwice_FailsWithItsMessage()
        {
            Assert.Equal(["Each Row Can Be Saved Only Once."], AccessErrors([new OrganizationAccessItemDTO { OrganizationId = 7 }, new OrganizationAccessItemDTO { OrganizationId = 7 }]));
        }

        [Fact]
        public void Access_RowWithoutId_FailsWithItsMessage()
        {
            Assert.Equal(["Organization Is Required."], AccessErrors([new OrganizationAccessItemDTO { OrganizationId = 0 }]));
        }
    }
}
