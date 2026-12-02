namespace CatholicConnect.ParishAcutis.API.Tests.Validators.UserRight
{
    /// <summary>
    /// Tests for <see cref="UserRightPortalDTOValidator"/>, <see cref="UserRightScopeDTOValidator"/>, <see cref="UserRightItemDTOValidator"/> and
    /// <see cref="UserRightDTOValidator"/>: a valid request passes and each failing rule gives its catalog message. The Diocese and Parish portals are common places, so no
    /// request carries a diocese or a parish.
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
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(3)]
        public void Portal_ValidPortal_IsValid(int portal)
        {
            Assert.True(new UserRightPortalDTOValidator().Validate(new UserRightPortalDTO { PortalId = portal }).IsValid);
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

        [Fact]
        public void Portal_DtoHasNoDioceseOrParish_TheCommonPlaceTakesNeither()
        {
            string[] names = [.. typeof(UserRightPortalDTO).GetProperties().Select(property => property.Name)];

            Assert.DoesNotContain("DioceseId", names);
            Assert.DoesNotContain("ParishId", names);
        }

        [Theory]
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(3)]
        public void Scope_EveryPortalWithARole_IsValid(int portal)
        {
            Assert.True(new UserRightScopeDTOValidator().Validate(new UserRightScopeDTO { PortalId = portal, RoleId = 37 }).IsValid);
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

        [Theory]
        [InlineData(2)]
        [InlineData(3)]
        public void Save_DioceseOrParishPortalWithNoDioceseOrParish_IsValid(int portal)
        {
            var input = Valid();
            input.PortalId = portal;

            Assert.True(new UserRightDTOValidator().Validate(input).IsValid);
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
        public void Save_ScopeRulesApply_PortalOutOfRangeFails()
        {
            var input = Valid();
            input.PortalId = 4;

            Assert.Equal([ParishAcutisMessages.RightPortalInvalid], Messages(input));
        }

        [Fact]
        public void Save_InjectionLookingNumbersAreJustNumbers_AreValid()
        {
            var input = Valid();
            input.Rights = [new UserRightItemDTO { FeatureId = int.MaxValue, AccessRight = 2 }];

            Assert.True(new UserRightDTOValidator().Validate(input).IsValid);
        }
    }
}
