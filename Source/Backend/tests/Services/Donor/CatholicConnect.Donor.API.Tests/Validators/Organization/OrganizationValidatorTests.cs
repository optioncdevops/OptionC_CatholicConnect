namespace CatholicConnect.Donor.API.Tests.Validators.Organization
{
    /// <summary>
    /// Tests for the organisation validators (<see cref="OrganizationCreateDTOValidator"/>, <see cref="OrganizationUpdateDTOValidator"/>,
    /// <see cref="OrganizationQueryDTOValidator"/>, <see cref="OrganizationAccessDTOValidator"/>, <see cref="OrganizationLogoDTOValidator"/>):
    /// a valid input passes and each failing rule gives its catalog message.
    /// </summary>
    public class OrganizationValidatorTests
    {
        private static OrganizationCreateDTO Create()
        {
            return new OrganizationCreateDTO
            {
                OrganizationName = "St Mary",
                Address = "1 Main St",
                City = "Albany",
                State = "NY",
                ZipCode = "12207",
                Country = "United States",
                PhoneNumber = "5551234567",
                Fax = "5551234568",
                IsDmsAccess = true,
                DmsStartDate = DateTime.Today,
                DmsEndDate = DateTime.Today.AddYears(1),
                Email = "office@example.org",
                AdminPassword = "N3w!Password"
            };
        }

        [Fact]
        public void Create_ValidInput_IsValid()
        {
            Assert.True(new OrganizationCreateDTOValidator().Validate(Create()).IsValid);
        }

        [Fact]
        public void Create_EventAccessOnOrOff_IsValid()
        {
            var input = Create();
            Assert.False(input.IsEventAccess);
            Assert.True(new OrganizationCreateDTOValidator().Validate(input).IsValid);

            input.IsEventAccess = true;
            Assert.True(new OrganizationCreateDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Update_EventAccessOn_IsValid()
        {
            var input = new OrganizationUpdateDTO
            {
                OrganizationId = 1104,
                OrganizationName = "St Mary",
                Address = "1 Main St",
                City = "Albany",
                State = "NY",
                ZipCode = "12207",
                Country = "United States",
                PhoneNumber = "5551234567",
                Fax = "5551234568",
                IsDmsAccess = true,
                IsEventAccess = true,
                DmsStartDate = DateTime.Today,
                DmsEndDate = DateTime.Today.AddYears(1)
            };

            Assert.True(new OrganizationUpdateDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Create_EmptyForm_FailsWithEveryRequiredMessage()
        {
            var messages = new OrganizationCreateDTOValidator().Validate(new OrganizationCreateDTO()).Errors.Select(error => error.ErrorMessage).ToList();

            Assert.Contains(DonorMessages.OrganizationNameRequired, messages);
            Assert.Contains(DonorMessages.AddressRequired, messages);
            Assert.Contains(DonorMessages.CityRequired, messages);
            Assert.Contains(DonorMessages.StateRequired, messages);
            Assert.Contains(DonorMessages.ZipCodeRequired, messages);
            Assert.Contains(DonorMessages.CountryRequired, messages);
            Assert.Contains(DonorMessages.PhoneNumberRequired, messages);
            Assert.Contains(DonorMessages.FaxRequired, messages);
            Assert.Contains(DonorMessages.StartDateRequired, messages);
            Assert.Contains(DonorMessages.EndDateRequired, messages);
            Assert.Contains(DonorMessages.EmailRequired, messages);
            Assert.Contains(DonorMessages.PasswordRequired, messages);
        }

        [Fact]
        public void Create_InvalidValues_FailWithTheirMessages()
        {
            var input = Create();
            input.OrganizationName = new string('a', OrganizationLimits.NameMaxLength + 1);
            input.Address = new string('a', OrganizationLimits.AddressMaxLength + 1);
            input.City = new string('a', OrganizationLimits.CityMaxLength + 1);
            input.State = "New York";
            input.ZipCode = "1220";
            input.PhoneNumber = "555";
            input.Fax = "(555) 123-4567";
            input.Email = "nope";
            input.AdminPassword = "weakpassword";

            var messages = new OrganizationCreateDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage).ToList();

            Assert.Contains(DonorMessages.OrganizationNameTooLong, messages);
            Assert.Contains(DonorMessages.OrganizationAddressTooLong, messages);
            Assert.Contains(DonorMessages.OrganizationCityTooLong, messages);
            Assert.Contains(DonorMessages.StateRequired, messages);
            Assert.Contains(DonorMessages.ZipCodeInvalid, messages);
            Assert.Contains(DonorMessages.PhoneNumberInvalid, messages);
            Assert.Contains(DonorMessages.FaxInvalid, messages);
            Assert.Contains(DonorMessages.EmailInvalid, messages);
            Assert.Contains(DonorMessages.NewPasswordWeak, messages);
        }

        [Theory]
        [InlineData("Albany 2", DonorMessages.CityNoDigits)]
        [InlineData("1st Town", DonorMessages.CityNoDigits)]
        [InlineData("St. Louis", null)]
        [InlineData("Winston-Salem", null)]
        [InlineData("Coeur d'Alene", null)]
        public void Create_CityWithoutDigits_IsChecked(string city, string? message)
        {
            var input = Create();
            input.City = city;

            var messages = new OrganizationCreateDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage).ToList();

            Assert.Equal(message is null ? [] : [message], messages);
        }

        [Theory]
        [InlineData("admin@example")]
        [InlineData("admin@exam ple.org")]
        public void Create_EmailNotInTheSharedFormat_FailsWithEmailInvalid(string email)
        {
            var input = Create();
            input.Email = email;

            Assert.Equal([DonorMessages.EmailInvalid], new OrganizationCreateDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void Create_StartDateInThePast_FailsWithStartDateInPast()
        {
            var input = Create();
            input.DmsStartDate = DateTime.Today.AddDays(-1);

            Assert.Equal(DonorMessages.StartDateInPast, Assert.Single(new OrganizationCreateDTOValidator().Validate(input).Errors).ErrorMessage);
        }

        [Fact]
        public void Create_EndBeforeStart_FailsWithEndDateBeforeStartDate()
        {
            var input = Create();
            input.DmsEndDate = DateTime.Today.AddDays(-1);

            Assert.Equal(DonorMessages.EndDateBeforeStartDate, Assert.Single(new OrganizationCreateDTOValidator().Validate(input).Errors).ErrorMessage);
        }

        [Fact]
        public void Update_PastStartDate_IsValid()
        {
            var input = new OrganizationUpdateDTO { OrganizationId = 1104, OrganizationName = "St Mary", Address = "1 Main St", City = "Albany", State = "NY", ZipCode = "12207", Country = "United States", PhoneNumber = "5551234567", Fax = "5551234568", DmsStartDate = DateTime.Today.AddYears(-2), DmsEndDate = DateTime.Today };

            Assert.True(new OrganizationUpdateDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Update_NoOrganization_FailsWithOrganizationRequired()
        {
            var input = new OrganizationUpdateDTO { OrganizationName = "St Mary", Address = "1 Main St", City = "Albany", State = "NY", ZipCode = "12207", Country = "United States", PhoneNumber = "5551234567", Fax = "5551234568", DmsStartDate = DateTime.Today, DmsEndDate = DateTime.Today };

            Assert.Equal(DonorMessages.OrganizationRequired, Assert.Single(new OrganizationUpdateDTOValidator().Validate(input).Errors).ErrorMessage);
        }

        [Fact]
        public void Query_PageSizeTooLarge_Fails()
        {
            Assert.False(new OrganizationQueryDTOValidator().Validate(new OrganizationQueryDTO { PageSize = 101 }).IsValid);
            Assert.True(new OrganizationQueryDTOValidator().Validate(new OrganizationQueryDTO { SortBy = "endDate" }).IsValid);
        }

        [Theory]
        [InlineData(true, true)]
        [InlineData(true, false)]
        [InlineData(false, true)]
        [InlineData(false, false)]
        public void Create_AnyAccessSwitches_IsValid(bool isDmsAccess, bool isEventAccess)
        {
            var input = Create();
            input.IsDmsAccess = isDmsAccess;
            input.IsEventAccess = isEventAccess;

            Assert.True(new OrganizationCreateDTOValidator().Validate(input).IsValid);
        }

        [Theory]
        [InlineData(true, true)]
        [InlineData(true, false)]
        [InlineData(false, true)]
        [InlineData(false, false)]
        public void Access_AnyAccessSwitches_AreValid(bool isDmsAccess, bool isEventAccess)
        {
            var input = new OrganizationAccessDTO { Items = [new OrganizationAccessItemDTO { OrganizationId = 1104, IsDmsAccess = isDmsAccess, IsEventAccess = isEventAccess }] };

            Assert.True(new OrganizationAccessDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Access_ValidRows_AreValid()
        {
            Assert.True(new OrganizationAccessDTOValidator().Validate(new OrganizationAccessDTO { Items = [new OrganizationAccessItemDTO { OrganizationId = 1104, IsDmsAccess = true, IsEventAccess = true }] }).IsValid);
        }

        [Fact]
        public void Access_NoRows_FailsWithAccessItemsRequired()
        {
            Assert.Equal(DonorMessages.AccessItemsRequired, Assert.Single(new OrganizationAccessDTOValidator().Validate(new OrganizationAccessDTO()).Errors).ErrorMessage);
        }

        [Fact]
        public void Access_TooManyRows_FailsWithAccessItemsTooMany()
        {
            var input = new OrganizationAccessDTO { Items = [.. Enumerable.Range(1, DirectoryLimits.AccessItemsMax + 1).Select(id => new OrganizationAccessItemDTO { OrganizationId = id })] };

            Assert.Equal(DonorMessages.AccessItemsTooMany, Assert.Single(new OrganizationAccessDTOValidator().Validate(input).Errors).ErrorMessage);
        }

        [Fact]
        public void Access_DuplicateOrZeroRows_Fail()
        {
            var duplicate = new OrganizationAccessDTO { Items = [new OrganizationAccessItemDTO { OrganizationId = 5 }, new OrganizationAccessItemDTO { OrganizationId = 5 }] };
            var zero = new OrganizationAccessDTO { Items = [new OrganizationAccessItemDTO { OrganizationId = 0 }] };

            Assert.Equal(DonorMessages.AccessItemsDuplicate, Assert.Single(new OrganizationAccessDTOValidator().Validate(duplicate).Errors).ErrorMessage);
            Assert.Equal(DonorMessages.OrganizationRequired, Assert.Single(new OrganizationAccessDTOValidator().Validate(zero).Errors).ErrorMessage);
        }

        [Fact]
        public void Logo_NoOrganizationAndNoFile_FailWithTheirMessages()
        {
            var messages = new OrganizationLogoDTOValidator().Validate(new OrganizationLogoDTO()).Errors.Select(error => error.ErrorMessage).ToList();

            Assert.Contains(DonorMessages.OrganizationRequired, messages);
            Assert.Contains(DonorMessages.ImageRequired, messages);
        }
    }
}
