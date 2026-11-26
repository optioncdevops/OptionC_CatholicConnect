namespace CatholicConnect.Parish.API.Tests.Validators.BaseCommunity
{
    /// <summary>
    /// Tests for the base community validators: a valid form, update and query pass, and each failing rule gives its catalog message (the name, the area covered,
    /// the establishment date, the description, the identifier, the president and the community of the members query).
    /// </summary>
    public class BaseCommunityValidatorTests
    {
        private static BaseCommunityDTO Community()
        {
            return new BaseCommunityDTO { Name = "St Jude", AreaCovered = "North Ward", EstablishedOn = new DateTime(2010, 1, 1), IsActive = true };
        }

        private static BaseCommunityUpdateDTO Update()
        {
            return new BaseCommunityUpdateDTO { Id = 3, Name = "St Jude", AreaCovered = "North Ward", EstablishedOn = new DateTime(2010, 1, 1), IsActive = true };
        }

        private static string[] Messages(BaseCommunityDTO input)
        {
            return [.. new BaseCommunityDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        private static string[] Messages(BaseCommunityUpdateDTO input)
        {
            return [.. new BaseCommunityUpdateDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void Community_Valid_IsValid()
        {
            Assert.Empty(Messages(Community()));
        }

        [Fact]
        public void Community_NoNameAreaOrDate_GivesTheirMessages()
        {
            var input = Community();
            input.Name = string.Empty;
            input.AreaCovered = string.Empty;
            input.EstablishedOn = null;

            Assert.Equal([ParishMessages.BaseCommunityNameRequired, ParishMessages.AreaCoveredRequired, ParishMessages.EstablishmentDateRequired], Messages(input));
        }

        [Fact]
        public void Community_TooLongAndFuture_GiveTheirMessages()
        {
            var input = Community();
            input.Name = new string('a', BaseCommunityLimits.NameMaxLength + 1);
            input.AreaCovered = new string('a', BaseCommunityLimits.AreaMaxLength + 1);
            input.EstablishedOn = DateTime.UtcNow.AddDays(3);
            input.Description = new string('a', BaseCommunityLimits.DescriptionMaxLength + 1);

            Assert.Equal([ParishMessages.BaseCommunityNameTooLong, ParishMessages.AreaCoveredTooLong, ParishMessages.EstablishmentDateInFuture, ParishMessages.DescriptionTooLong], Messages(input));
        }

        [Fact]
        public void Community_AtTheColumnSizes_IsValid()
        {
            var input = Community();
            input.Name = new string('a', BaseCommunityLimits.NameMaxLength);
            input.AreaCovered = new string('a', BaseCommunityLimits.AreaMaxLength);
            input.Description = new string('a', BaseCommunityLimits.DescriptionMaxLength);
            input.EstablishedOn = DateTime.UtcNow.Date;

            Assert.Empty(Messages(input));
        }

        [Fact]
        public void Update_Valid_IsValid()
        {
            Assert.Empty(Messages(Update()));
        }

        [Fact]
        public void Update_NoId_GivesTheCommunityMessage()
        {
            var input = Update();
            input.Id = 0;

            Assert.Equal([ParishMessages.BaseCommunityInvalid], Messages(input));
        }

        [Fact]
        public void Update_SharedRuleFails_GivesItsMessage()
        {
            var input = Update();
            input.Name = string.Empty;

            Assert.Equal([ParishMessages.BaseCommunityNameRequired], Messages(input));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void Update_PresidentNotPositive_GivesThePresidentMessage(int presidentMemberId)
        {
            var input = Update();
            input.PresidentMemberId = presidentMemberId;

            Assert.Equal([ParishMessages.BaseCommunityPresidentInvalid], Messages(input));
        }

        [Fact]
        public void Update_PresidentNullOrPositive_IsValid()
        {
            var none = Update();
            var president = Update();
            president.PresidentMemberId = 9;

            Assert.Empty(Messages(none));
            Assert.Empty(Messages(president));
        }

        [Fact]
        public void Query_PageSizeAboveTheMaximum_IsRefused()
        {
            Assert.False(new BaseCommunityQueryDTOValidator().Validate(new BaseCommunityQueryDTO { PageSize = Constant.Paging.MaxPageSize + 1 }).IsValid);
            Assert.True(new BaseCommunityQueryDTOValidator().Validate(new BaseCommunityQueryDTO()).IsValid);
        }

        [Fact]
        public void FamilyQuery_ACommunity_IsValid()
        {
            Assert.True(new BaseCommunityFamilyQueryDTOValidator().Validate(new BaseCommunityFamilyQueryDTO { BaseCommunityId = 3 }).IsValid);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-2)]
        public void FamilyQuery_NoCommunity_GivesTheCommunityMessage(int baseCommunityId)
        {
            var errors = new BaseCommunityFamilyQueryDTOValidator().Validate(new BaseCommunityFamilyQueryDTO { BaseCommunityId = baseCommunityId }).Errors;

            Assert.Equal(ParishMessages.BaseCommunityInvalid, Assert.Single(errors).ErrorMessage);
        }

        [Fact]
        public void FamilyQuery_PageSizeAboveTheMaximum_IsRefused()
        {
            Assert.False(new BaseCommunityFamilyQueryDTOValidator().Validate(new BaseCommunityFamilyQueryDTO { BaseCommunityId = 3, PageSize = Constant.Paging.MaxPageSize + 1 }).IsValid);
        }

        [Fact]
        public void MemberQuery_ACommunity_IsValid()
        {
            Assert.True(new BaseCommunityMemberQueryDTOValidator().Validate(new BaseCommunityMemberQueryDTO { BaseCommunityId = 3 }).IsValid);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-2)]
        public void MemberQuery_NoCommunity_GivesTheCommunityMessage(int baseCommunityId)
        {
            var errors = new BaseCommunityMemberQueryDTOValidator().Validate(new BaseCommunityMemberQueryDTO { BaseCommunityId = baseCommunityId }).Errors;

            Assert.Equal(ParishMessages.BaseCommunityInvalid, Assert.Single(errors).ErrorMessage);
        }

        [Fact]
        public void MemberQuery_PageSizeAboveTheMaximum_IsRefused()
        {
            Assert.False(new BaseCommunityMemberQueryDTOValidator().Validate(new BaseCommunityMemberQueryDTO { BaseCommunityId = 3, PageSize = Constant.Paging.MaxPageSize + 1 }).IsValid);
        }
    }
}
