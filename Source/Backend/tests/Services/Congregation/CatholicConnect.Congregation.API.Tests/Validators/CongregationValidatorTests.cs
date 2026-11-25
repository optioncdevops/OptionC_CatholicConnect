namespace CatholicConnect.Congregation.API.Tests.Validators
{
    /// <summary>
    /// Tests for the validators of the Congregation portal: the invite and edit forms of the Users page (names, e-mail, house, id), the id body, and the three queries (paging,
    /// role, presence status, presence of the house options, search length).
    /// </summary>
    public class CongregationValidatorTests
    {
        private static UserBaseDTO ValidInvite()
        {
            return new UserBaseDTO { FirstName = "Anna", LastName = "Lee", Email = "anna@example.org", HouseId = 3 };
        }

        [Fact]
        public void Invite_Valid_Passes()
        {
            Assert.True(new UserBaseDTOValidator().Validate(ValidInvite()).IsValid);
        }

        [Theory]
        [InlineData("", "Lee", "anna@example.org", 3, CongregationMessages.FirstNameRequired)]
        [InlineData("Anna", "", "anna@example.org", 3, CongregationMessages.LastNameRequired)]
        [InlineData("Anna", "Lee", "", 3, CongregationMessages.EmailRequired)]
        [InlineData("Anna", "Lee", "not-an-email", 3, CongregationMessages.EmailInvalid)]
        [InlineData("Anna", "Lee", "anna@example.org", 0, CongregationMessages.HouseRequired)]
        public void Invite_Invalid_FailsWithTheFieldMessage(string firstName, string lastName, string email, int houseId, string message)
        {
            var result = new UserBaseDTOValidator().Validate(new UserBaseDTO { FirstName = firstName, LastName = lastName, Email = email, HouseId = houseId });

            Assert.False(result.IsValid);
            Assert.Contains(result.Errors, error => error.ErrorMessage == message);
        }

        [Fact]
        public void Invite_NamesLongerThanTheColumn_Fail()
        {
            var input = ValidInvite();
            input.FirstName = new string('a', CongregationPortalLimits.NameMaxLength + 1);
            input.LastName = new string('b', CongregationPortalLimits.NameMaxLength + 1);

            var result = new UserBaseDTOValidator().Validate(input);

            Assert.Contains(result.Errors, error => error.ErrorMessage == CongregationMessages.FirstNameTooLong);
            Assert.Contains(result.Errors, error => error.ErrorMessage == CongregationMessages.LastNameTooLong);
        }

        [Fact]
        public void Update_WithoutId_FailsAndIncludesTheInviteRules()
        {
            var result = new UserDTOValidator().Validate(new UserDTO { Id = 0, FirstName = string.Empty, LastName = "Lee", Email = "anna@example.org", HouseId = 3 });

            Assert.Contains(result.Errors, error => error.ErrorMessage == CongregationMessages.UserIdRequired);
            Assert.Contains(result.Errors, error => error.ErrorMessage == CongregationMessages.FirstNameRequired);
        }

        [Fact]
        public void Update_Valid_Passes()
        {
            Assert.True(new UserDTOValidator().Validate(new UserDTO { Id = 7, FirstName = "Anna", LastName = "Lee", Email = "anna@example.org", HouseId = 3 }).IsValid);
        }

        [Theory]
        [InlineData(0, false)]
        [InlineData(-1, false)]
        [InlineData(7, true)]
        public void IdBody_NeedsAPositiveId(int id, bool valid)
        {
            Assert.Equal(valid, new UserIdDTOValidator().Validate(new UserIdDTO { Id = id }).IsValid);
        }

        [Theory]
        [InlineData(null, true)]
        [InlineData((byte)1, true)]
        [InlineData((byte)2, true)]
        [InlineData((byte)3, false)]
        public void UserQuery_RoleFilter(byte? role, bool valid)
        {
            Assert.Equal(valid, new UserQueryDTOValidator().Validate(new UserQueryDTO { Role = role }).IsValid);
        }

        [Fact]
        public void UserQuery_PageSizeAboveTheMaximum_Fails()
        {
            Assert.False(new UserQueryDTOValidator().Validate(new UserQueryDTO { PageSize = Constant.Paging.MaxPageSize + 1 }).IsValid);
        }

        [Theory]
        [InlineData(null, true)]
        [InlineData((byte)1, true)]
        [InlineData((byte)2, true)]
        [InlineData((byte)0, false)]
        public void PresenceQuery_StatusFilter(byte? status, bool valid)
        {
            Assert.Equal(valid, new PresenceQueryDTOValidator().Validate(new PresenceQueryDTO { Status = status }).IsValid);
        }

        [Fact]
        public void PresenceQuery_TheDropDownPageSizeOf100_Passes()
        {
            Assert.True(new PresenceQueryDTOValidator().Validate(new PresenceQueryDTO { PageSize = 100, SortBy = "diocese" }).IsValid);
        }

        [Theory]
        [InlineData(null, true)]
        [InlineData(4, true)]
        [InlineData(0, false)]
        public void HouseOptionQuery_PresenceWhenGivenIsPositive(int? presenceId, bool valid)
        {
            Assert.Equal(valid, new HouseOptionQueryDTOValidator().Validate(new HouseOptionQueryDTO { PresenceId = presenceId }).IsValid);
        }

        [Fact]
        public void HouseOptionQuery_SearchLongerThanTheParameter_Fails()
        {
            Assert.False(new HouseOptionQueryDTOValidator().Validate(new HouseOptionQueryDTO { Search = new string('x', Constant.Paging.MaxSearchLength + 1) }).IsValid);
        }
    }
}
