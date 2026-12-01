namespace CatholicConnect.ParishAcutis.API.Tests.Validators.UserRight
{
    /// <summary>
    /// Tests for <see cref="UserRightPortalDTOValidator"/>, <see cref="UserRightScopeDTOValidator"/>, <see cref="UserRightItemDTOValidator"/>,
    /// <see cref="UserRightDTOValidator"/> and <see cref="UserRightDioceseQueryDTOValidator"/>: a valid request passes and each failing rule gives its catalog message.
    /// </summary>
    public class UserRightValidatorTests
    {
        private static UserRightDTO Valid()
        {
            return new UserRightDTO { PortalId = 1, RoleId = 37, Rights = [new UserRightItemDTO { FeatureId = 5, AccessRight = 2 }, new UserRightItemDTO { FeatureId = 8, AccessRight = 0 }] };
        }

        private static string[] Messages(UserRightDTO input)
        {
            return [.. new UserRightDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        [Theory]
        [InlineData(1, null)]
        [InlineData(1, 9)]
        [InlineData(2, null)]
        [InlineData(2, 9)]
        [InlineData(3, null)]
        [InlineData(3, 9)]
        public void Portal_ValidPortal_IsValid(int portal, int? diocese)
        {
            Assert.True(new UserRightPortalDTOValidator().Validate(new UserRightPortalDTO { PortalId = portal, DioceseId = diocese }).IsValid);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(4)]
        [InlineData(-1)]
        public void Portal_OutOfRange_FailsWithPortalInvalid(int portal)
        {
            var result = new UserRightPortalDTOValidator().Validate(new UserRightPortalDTO { PortalId = portal });

            Assert.Equal([ParishAcutisMessages.RightPortalInvalid], result.Errors.Select(error => error.ErrorMessage));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-4)]
        public void Portal_DioceseGivenButNotPositive_FailsWithDioceseInvalid(int diocese)
        {
            var result = new UserRightPortalDTOValidator().Validate(new UserRightPortalDTO { PortalId = 2, DioceseId = diocese });

            Assert.Equal([ParishAcutisMessages.RightDioceseValueInvalid], result.Errors.Select(error => error.ErrorMessage));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-2)]
        public void Portal_ParishGivenButNotPositive_FailsWithParishInvalid(int parish)
        {
            var result = new UserRightPortalDTOValidator().Validate(new UserRightPortalDTO { PortalId = 3, ParishId = parish });

            Assert.Equal([ParishAcutisMessages.RightParishValueInvalid], result.Errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void Scope_ParishPortalWithParish_IsValid()
        {
            Assert.True(new UserRightScopeDTOValidator().Validate(new UserRightScopeDTO { PortalId = 3, RoleId = 7, ParishId = 4 }).IsValid);
        }

        [Fact]
        public void Scope_ParishPortalWithoutParish_FailsWithParishRequired()
        {
            var result = new UserRightScopeDTOValidator().Validate(new UserRightScopeDTO { PortalId = 3, RoleId = 7 });

            Assert.Equal([ParishAcutisMessages.RightParishRequired], result.Errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void Scope_AcutisPortalIgnoresTheParish_IsValid()
        {
            Assert.True(new UserRightScopeDTOValidator().Validate(new UserRightScopeDTO { PortalId = 1, RoleId = 2, ParishId = 4 }).IsValid);
        }

        [Fact]
        public void ParishQuery_PagingAndDioceseValid_IsValid()
        {
            Assert.True(new UserRightParishQueryDTOValidator().Validate(new UserRightParishQueryDTO { PageNumber = 1, PageSize = 10, Search = "Sa", DioceseId = 3 }).IsValid);
            Assert.True(new UserRightParishQueryDTOValidator().Validate(new UserRightParishQueryDTO()).IsValid);
        }

        [Fact]
        public void ParishQuery_DioceseNotPositive_FailsWithDioceseInvalid()
        {
            var result = new UserRightParishQueryDTOValidator().Validate(new UserRightParishQueryDTO { DioceseId = 0 });

            Assert.Equal([ParishAcutisMessages.RightDioceseValueInvalid], result.Errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void ParishQuery_PageSizeOverTheLimit_Fails()
        {
            Assert.False(new UserRightParishQueryDTOValidator().Validate(new UserRightParishQueryDTO { PageSize = 101 }).IsValid);
        }

        [Fact]
        public void Scope_AcutisPortalWithoutDiocese_IsValid()
        {
            Assert.True(new UserRightScopeDTOValidator().Validate(new UserRightScopeDTO { PortalId = 1, RoleId = 37 }).IsValid);
        }

        [Fact]
        public void Scope_DiocesePortalWithDiocese_IsValid()
        {
            Assert.True(new UserRightScopeDTOValidator().Validate(new UserRightScopeDTO { PortalId = 2, RoleId = 1, DioceseId = 3 }).IsValid);
        }

        [Fact]
        public void Scope_DiocesePortalWithoutDiocese_FailsWithDioceseRequired()
        {
            var result = new UserRightScopeDTOValidator().Validate(new UserRightScopeDTO { PortalId = 2, RoleId = 1 });

            Assert.Equal([ParishAcutisMessages.RightDioceseRequired], result.Errors.Select(error => error.ErrorMessage));
        }

        [Theory]
        [InlineData(2)]
        [InlineData(3)]
        public void Portal_ApplyToAllForTheDioceseOrParishPortal_IsValid(int portal)
        {
            Assert.True(new UserRightPortalDTOValidator().Validate(new UserRightPortalDTO { PortalId = portal, ApplyToAll = true }).IsValid);
        }

        [Fact]
        public void Portal_ApplyToAllForTheAcutisPortal_FailsWithApplyToAllPortalInvalid()
        {
            var result = new UserRightPortalDTOValidator().Validate(new UserRightPortalDTO { PortalId = 1, ApplyToAll = true });

            Assert.Equal([ParishAcutisMessages.RightApplyToAllPortalInvalid], result.Errors.Select(error => error.ErrorMessage));
            Assert.Equal("All Dioceses Or All Parishes Can Only Be Chosen For The Diocese Or Parish Portal.", ParishAcutisMessages.RightApplyToAllPortalInvalid);
        }

        [Theory]
        [InlineData(2)]
        [InlineData(3)]
        public void Scope_ApplyToAllWithoutDioceseOrParish_IsValid(int portal)
        {
            Assert.True(new UserRightScopeDTOValidator().Validate(new UserRightScopeDTO { PortalId = portal, RoleId = 7, ApplyToAll = true }).IsValid);
        }

        [Fact]
        public void Save_ApplyToAllForAllParishes_IsValid()
        {
            var input = new UserRightDTO { PortalId = 3, RoleId = 7, ApplyToAll = true, Rights = [new UserRightItemDTO { FeatureId = 18, AccessRight = 1 }] };

            Assert.Empty(Messages(input));
        }

        [Fact]
        public void Save_ApplyToAllForTheAcutisPortal_FailsWithApplyToAllPortalInvalid()
        {
            var input = Valid();
            input.ApplyToAll = true;

            Assert.Equal([ParishAcutisMessages.RightApplyToAllPortalInvalid], Messages(input));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void Scope_RoleMissing_FailsWithRoleRequired(int role)
        {
            var result = new UserRightScopeDTOValidator().Validate(new UserRightScopeDTO { PortalId = 1, RoleId = role });

            Assert.Equal([ParishAcutisMessages.RoleRequired], result.Errors.Select(error => error.ErrorMessage));
        }

        [Theory]
        [InlineData(1, 0)]
        [InlineData(7, 1)]
        [InlineData(43, 2)]
        public void Item_ValidRight_IsValid(int feature, int access)
        {
            Assert.True(new UserRightItemDTOValidator().Validate(new UserRightItemDTO { FeatureId = feature, AccessRight = access }).IsValid);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-3)]
        public void Item_FeatureMissing_FailsWithFeatureRequired(int feature)
        {
            var result = new UserRightItemDTOValidator().Validate(new UserRightItemDTO { FeatureId = feature, AccessRight = 1 });

            Assert.Equal([ParishAcutisMessages.RightFeatureRequired], result.Errors.Select(error => error.ErrorMessage));
        }

        [Theory]
        [InlineData(-1)]
        [InlineData(3)]
        [InlineData(255)]
        [InlineData(256)]
        public void Item_AccessRightOutOfRange_FailsWithAccessInvalid(int access)
        {
            var result = new UserRightItemDTOValidator().Validate(new UserRightItemDTO { FeatureId = 5, AccessRight = access });

            Assert.Equal([ParishAcutisMessages.RightAccessInvalid], result.Errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void Save_ValidRequest_IsValid()
        {
            Assert.True(new UserRightDTOValidator().Validate(Valid()).IsValid);
        }

        [Fact]
        public void Save_ExactlyTheMaximumNumberOfRights_IsValid()
        {
            var input = Valid();
            input.Rights = [.. Enumerable.Range(1, UserRightLimits.MaxRights).Select(feature => new UserRightItemDTO { FeatureId = feature, AccessRight = 1 })];

            Assert.True(new UserRightDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Save_OneMoreThanTheMaximum_FailsWithTooMany()
        {
            var input = Valid();
            input.Rights = [.. Enumerable.Range(1, UserRightLimits.MaxRights + 1).Select(feature => new UserRightItemDTO { FeatureId = feature, AccessRight = 1 })];

            Assert.Equal([ParishAcutisMessages.RightsTooMany], Messages(input));
        }

        [Fact]
        public void Save_NoRights_FailsWithRightsRequired()
        {
            var input = Valid();
            input.Rights = [];

            Assert.Equal([ParishAcutisMessages.RightsRequired], Messages(input));
        }

        [Fact]
        public void Save_FeatureTwice_FailsWithDuplicate()
        {
            var input = Valid();
            input.Rights.Add(new UserRightItemDTO { FeatureId = 5, AccessRight = 1 });

            Assert.Equal([ParishAcutisMessages.RightsDuplicate], Messages(input));
        }

        [Fact]
        public void Save_EmptyEntry_FailsWithItemMissing()
        {
            var input = Valid();
            input.Rights.Add(null!);

            Assert.Equal([ParishAcutisMessages.RightsItemMissing], Messages(input));
        }

        [Fact]
        public void Save_AnEntryWithABadAccessRight_FailsWithTheItemMessage()
        {
            var input = Valid();
            input.Rights[1].AccessRight = 7;

            Assert.Equal([ParishAcutisMessages.RightAccessInvalid], Messages(input));
        }

        [Fact]
        public void Save_ScopeRulesApply_DiocesePortalWithoutDioceseFails()
        {
            var input = Valid();
            input.PortalId = 2;

            Assert.Equal([ParishAcutisMessages.RightDioceseRequired], Messages(input));
        }

        [Fact]
        public void Save_InjectionLookingNumbersAreJustNumbers_AreValid()
        {
            var input = Valid();
            input.Rights = [new UserRightItemDTO { FeatureId = int.MaxValue, AccessRight = 2 }];

            Assert.True(new UserRightDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Diocese_ValidQuery_IsValid()
        {
            Assert.True(new UserRightDioceseQueryDTOValidator().Validate(new UserRightDioceseQueryDTO { PageNumber = 1, PageSize = 20, Search = "Spring" }).IsValid);
        }

        [Theory]
        [InlineData(0, 10)]
        [InlineData(1, 0)]
        [InlineData(1, 101)]
        public void Diocese_PagingOutOfRange_Fails(int page, int size)
        {
            Assert.False(new UserRightDioceseQueryDTOValidator().Validate(new UserRightDioceseQueryDTO { PageNumber = page, PageSize = size }).IsValid);
        }

        [Fact]
        public void Diocese_SearchTooLong_Fails()
        {
            var result = new UserRightDioceseQueryDTOValidator().Validate(new UserRightDioceseQueryDTO { Search = new string('a', Constant.Paging.MaxSearchLength + 1) });

            Assert.Equal([ValidationMessages.SearchTooLong], result.Errors.Select(error => error.ErrorMessage));
        }
    }
}
