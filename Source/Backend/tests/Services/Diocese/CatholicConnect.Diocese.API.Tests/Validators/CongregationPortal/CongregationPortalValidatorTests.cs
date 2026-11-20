namespace CatholicConnect.Diocese.API.Tests.Validators.CongregationPortal
{
    /// <summary>
    /// Tests for the validators of the Congregation portal: the invite and edit forms of the Users page (names, e-mail, house, id), the id body, and the three queries (paging,
    /// role, presence status, presence of the house options, search length).
    /// </summary>
    public class CongregationPortalValidatorTests
    {
        private static PortalUserBaseDTO ValidInvite()
        {
            return new PortalUserBaseDTO { FirstName = "Anna", LastName = "Lee", Email = "anna@example.org", HouseId = 3 };
        }

        [Fact]
        public void Invite_Valid_Passes()
        {
            Assert.True(new PortalUserBaseDTOValidator().Validate(ValidInvite()).IsValid);
        }

        [Theory]
        [InlineData("", "Lee", "anna@example.org", 3, CongregationPortalMessages.FirstNameRequired)]
        [InlineData("Anna", "", "anna@example.org", 3, CongregationPortalMessages.LastNameRequired)]
        [InlineData("Anna", "Lee", "", 3, DioceseMessages.EmailRequired)]
        [InlineData("Anna", "Lee", "not-an-email", 3, DioceseMessages.EmailInvalid)]
        [InlineData("Anna", "Lee", "anna@example.org", 0, CongregationPortalMessages.HouseRequired)]
        public void Invite_Invalid_FailsWithTheFieldMessage(string firstName, string lastName, string email, int houseId, string message)
        {
            var result = new PortalUserBaseDTOValidator().Validate(new PortalUserBaseDTO { FirstName = firstName, LastName = lastName, Email = email, HouseId = houseId });

            Assert.False(result.IsValid);
            Assert.Contains(result.Errors, error => error.ErrorMessage == message);
        }

        [Fact]
        public void Invite_NamesLongerThanTheColumn_Fail()
        {
            var input = ValidInvite();
            input.FirstName = new string('a', CongregationPortalLimits.NameMaxLength + 1);
            input.LastName = new string('b', CongregationPortalLimits.NameMaxLength + 1);

            var result = new PortalUserBaseDTOValidator().Validate(input);

            Assert.Contains(result.Errors, error => error.ErrorMessage == CongregationPortalMessages.FirstNameTooLong);
            Assert.Contains(result.Errors, error => error.ErrorMessage == CongregationPortalMessages.LastNameTooLong);
        }

        [Fact]
        public void Update_WithoutId_FailsAndIncludesTheInviteRules()
        {
            var result = new PortalUserDTOValidator().Validate(new PortalUserDTO { Id = 0, FirstName = string.Empty, LastName = "Lee", Email = "anna@example.org", HouseId = 3 });

            Assert.Contains(result.Errors, error => error.ErrorMessage == CongregationPortalMessages.UserIdRequired);
            Assert.Contains(result.Errors, error => error.ErrorMessage == CongregationPortalMessages.FirstNameRequired);
        }

        [Fact]
        public void Update_Valid_Passes()
        {
            Assert.True(new PortalUserDTOValidator().Validate(new PortalUserDTO { Id = 7, FirstName = "Anna", LastName = "Lee", Email = "anna@example.org", HouseId = 3 }).IsValid);
        }

        [Theory]
        [InlineData(0, false)]
        [InlineData(-1, false)]
        [InlineData(7, true)]
        public void IdBody_NeedsAPositiveId(int id, bool valid)
        {
            Assert.Equal(valid, new PortalUserIdDTOValidator().Validate(new PortalUserIdDTO { Id = id }).IsValid);
        }

        [Theory]
        [InlineData(null, true)]
        [InlineData((byte)1, true)]
        [InlineData((byte)2, true)]
        [InlineData((byte)3, false)]
        public void UserQuery_RoleFilter(byte? role, bool valid)
        {
            Assert.Equal(valid, new PortalUserQueryDTOValidator().Validate(new PortalUserQueryDTO { Role = role }).IsValid);
        }

        [Fact]
        public void UserQuery_PageSizeAboveTheMaximum_Fails()
        {
            Assert.False(new PortalUserQueryDTOValidator().Validate(new PortalUserQueryDTO { PageSize = Constant.Paging.MaxPageSize + 1 }).IsValid);
        }

        [Theory]
        [InlineData(null, true)]
        [InlineData((byte)1, true)]
        [InlineData((byte)2, true)]
        [InlineData((byte)0, false)]
        public void PresenceQuery_StatusFilter(byte? status, bool valid)
        {
            Assert.Equal(valid, new PortalPresenceQueryDTOValidator().Validate(new PortalPresenceQueryDTO { Status = status }).IsValid);
        }

        [Fact]
        public void PresenceQuery_TheDropDownPageSizeOf100_Passes()
        {
            Assert.True(new PortalPresenceQueryDTOValidator().Validate(new PortalPresenceQueryDTO { PageSize = 100, SortBy = "diocese" }).IsValid);
        }

        [Theory]
        [InlineData(null, true)]
        [InlineData(4, true)]
        [InlineData(0, false)]
        public void HouseOptionQuery_PresenceWhenGivenIsPositive(int? presenceId, bool valid)
        {
            Assert.Equal(valid, new PortalHouseOptionQueryDTOValidator().Validate(new PortalHouseOptionQueryDTO { PresenceId = presenceId }).IsValid);
        }

        [Fact]
        public void HouseOptionQuery_SearchLongerThanTheParameter_Fails()
        {
            Assert.False(new PortalHouseOptionQueryDTOValidator().Validate(new PortalHouseOptionQueryDTO { Search = new string('x', Constant.Paging.MaxSearchLength + 1) }).IsValid);
        }
    }
}
