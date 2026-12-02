namespace CatholicConnect.Donor.API.Tests.Validators.Donor
{
    /// <summary>
    /// Tests for the donor validators (<see cref="DonorCreateDTOValidator"/>, <see cref="DonorUpdateDTOValidator"/>,
    /// <see cref="DonorPasswordDTOValidator"/>, <see cref="DonorRoleDTOValidator"/>, <see cref="DonorStatusDTOValidator"/>, <see cref="DonorListQueryDTOValidator"/>,
    /// <see cref="DonorQueryDTOValidator"/>, <see cref="DonorPhotoDTOValidator"/>): a valid input passes
    /// and each failing rule gives its catalog message.
    /// </summary>
    public class DonorValidatorTests
    {
        private static DonorCreateDTO Create(string email = "user@example.org", string password = "N3w!Password")
        {
            return new DonorCreateDTO { FirstName = "First", LastName = "Last", PhoneNumber = "5551234567", Email = email, Password = password, RoleId = (int)DonorRole.Donor };
        }

        [Fact]
        public void Create_ValidInput_IsValid()
        {
            Assert.True(new DonorCreateDTOValidator().Validate(Create()).IsValid);
        }

        [Theory]
        [InlineData("", DonorMessages.EmailRequired)]
        [InlineData("nope", DonorMessages.EmailInvalid)]
        [InlineData("donor@example.c", DonorMessages.EmailInvalid)]
        [InlineData("do nor@example.org", DonorMessages.EmailInvalid)]
        public void Create_InvalidEmail_FailsWithTheMessage(string email, string message)
        {
            Assert.Equal(message, Assert.Single(new DonorCreateDTOValidator().Validate(Create(email: email)).Errors).ErrorMessage);
        }

        [Theory]
        [InlineData("", DonorMessages.PasswordRequired)]
        [InlineData("Sh0rt!", DonorMessages.NewPasswordTooShort)]
        [InlineData("weakpassword", DonorMessages.NewPasswordWeak)]
        public void Create_InvalidPassword_FailsWithTheMessage(string password, string message)
        {
            Assert.Equal(message, Assert.Single(new DonorCreateDTOValidator().Validate(Create(password: password)).Errors).ErrorMessage);
        }

        [Theory]
        [InlineData(2, true)]
        [InlineData(3, true)]
        [InlineData(0, false)]
        [InlineData(1, false)]
        [InlineData(4, false)]
        public void Create_Role_MustBeAdminOrDonor(int roleId, bool valid)
        {
            var input = Create();
            input.RoleId = roleId;

            var result = new DonorCreateDTOValidator().Validate(input);

            Assert.Equal(valid, result.IsValid);
            if (!valid)
            {
                Assert.Equal(DonorMessages.RoleInvalid, Assert.Single(result.Errors).ErrorMessage);
            }
        }

        [Theory]
        [InlineData(0, false)]
        [InlineData(-1, false)]
        [InlineData(5, true)]
        public void Status_Donor_MustBeGiven(int donorId, bool valid)
        {
            var result = new DonorStatusDTOValidator().Validate(new DonorStatusDTO { DonorId = donorId, IsActive = false });

            Assert.Equal(valid, result.IsValid);
            if (!valid)
            {
                Assert.Equal(DonorMessages.DonorRequired, Assert.Single(result.Errors).ErrorMessage);
            }
        }

        [Fact]
        public void Create_ProfileRules_AreIncluded()
        {
            var input = Create();
            input.PhoneNumber = string.Empty;

            Assert.Equal(DonorMessages.PhoneNumberRequired, Assert.Single(new DonorCreateDTOValidator().Validate(input).Errors).ErrorMessage);
        }

        [Fact]
        public void Update_NoDonor_FailsWithDonorRequired()
        {
            var input = new DonorUpdateDTO { FirstName = "First", LastName = "Last", PhoneNumber = "5551234567" };

            Assert.Equal(DonorMessages.DonorRequired, Assert.Single(new DonorUpdateDTOValidator().Validate(input).Errors).ErrorMessage);
            input.DonorId = 5;
            Assert.True(new DonorUpdateDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Password_ValidAndInvalid_FollowTheStrengthRule()
        {
            Assert.True(new DonorPasswordDTOValidator().Validate(new DonorPasswordDTO { DonorId = 5, NewPassword = "N3w!Password" }).IsValid);
            Assert.Equal(DonorMessages.NewPasswordWeak, Assert.Single(new DonorPasswordDTOValidator().Validate(new DonorPasswordDTO { DonorId = 5, NewPassword = "weakpassword" }).Errors).ErrorMessage);
            Assert.Equal(DonorMessages.DonorRequired, Assert.Single(new DonorPasswordDTOValidator().Validate(new DonorPasswordDTO { NewPassword = "N3w!Password" }).Errors).ErrorMessage);
        }

        [Theory]
        [InlineData(2, true)]
        [InlineData(3, true)]
        [InlineData(1, false)]
        [InlineData(4, false)]
        public void Role_OnlyAdminOrDonor_IsValid(int roleId, bool valid)
        {
            var result = new DonorRoleDTOValidator().Validate(new DonorRoleDTO { DonorId = 5, RoleId = roleId });

            Assert.Equal(valid, result.IsValid);
            if (!valid)
            {
                Assert.Equal(DonorMessages.RoleInvalid, Assert.Single(result.Errors).ErrorMessage);
            }
        }

        [Fact]
        public void ListQuery_DateToBeforeDateFrom_FailsWithDateRangeInvalid()
        {
            var input = new DonorListQueryDTO { DateFrom = DateTime.Today, DateTo = DateTime.Today.AddDays(-1) };

            Assert.Equal(DonorMessages.DateRangeInvalid, Assert.Single(new DonorListQueryDTOValidator().Validate(input).Errors).ErrorMessage);
            Assert.True(new DonorListQueryDTOValidator().Validate(new DonorListQueryDTO { DateFrom = DateTime.Today, DateTo = DateTime.Today }).IsValid);
        }

        [Fact]
        public void Query_PagingRules_AreIncluded()
        {
            Assert.False(new DonorQueryDTOValidator().Validate(new DonorQueryDTO { PageNumber = 0 }).IsValid);
            Assert.False(new DonorListQueryDTOValidator().Validate(new DonorListQueryDTO { SortBy = "name; drop" }).IsValid);
        }

        [Fact]
        public void Photo_NoDonorAndNoFile_FailWithTheirMessages()
        {
            var messages = new DonorPhotoDTOValidator().Validate(new DonorPhotoDTO()).Errors.Select(error => error.ErrorMessage).ToList();

            Assert.Contains(DonorMessages.DonorRequired, messages);
            Assert.Contains(DonorMessages.ImageRequired, messages);
        }
    }
}
