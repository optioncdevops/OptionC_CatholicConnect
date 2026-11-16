namespace CatholicConnect.Diocese.API.Tests.Validators.UserRight
{
    /// <summary>
    /// Tests for <see cref="UserRightScopeDTOValidator"/>, <see cref="UserRightItemDTOValidator"/> and <see cref="UserRightDTOValidator"/>: a valid request passes
    /// and each failing rule gives its catalog message.
    /// </summary>
    public class UserRightValidatorTests
    {
        private static UserRightDTO Valid()
        {
            return new UserRightDTO { RoleId = 7, Rights = [new UserRightItemDTO { FeatureId = 5, AccessRight = 2 }, new UserRightItemDTO { FeatureId = 6, AccessRight = 0 }] };
        }

        private static string[] Messages(UserRightDTO input)
        {
            return [.. new UserRightDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void Scope_Role_IsValid()
        {
            Assert.True(new UserRightScopeDTOValidator().Validate(new UserRightScopeDTO { RoleId = 7 }).IsValid);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void Scope_RoleMissing_FailsWithRoleRequired(int role)
        {
            var result = new UserRightScopeDTOValidator().Validate(new UserRightScopeDTO { RoleId = role });

            Assert.Equal([DioceseMessages.RoleRequired], result.Errors.Select(error => error.ErrorMessage));
        }

        [Theory]
        [InlineData(1, 0)]
        [InlineData(16, 1)]
        [InlineData(110, 2)]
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

            Assert.Equal([DioceseMessages.RightFeatureRequired], result.Errors.Select(error => error.ErrorMessage));
        }

        [Theory]
        [InlineData(-1)]
        [InlineData(3)]
        [InlineData(255)]
        [InlineData(256)]
        public void Item_AccessRightOutOfRange_FailsWithAccessInvalid(int access)
        {
            var result = new UserRightItemDTOValidator().Validate(new UserRightItemDTO { FeatureId = 5, AccessRight = access });

            Assert.Equal([DioceseMessages.RightAccessInvalid], result.Errors.Select(error => error.ErrorMessage));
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

            Assert.Equal([DioceseMessages.RightsTooMany], Messages(input));
        }

        [Fact]
        public void Save_NoRights_FailsWithRightsRequired()
        {
            var input = Valid();
            input.Rights = [];

            Assert.Equal([DioceseMessages.RightsRequired], Messages(input));
        }

        [Fact]
        public void Save_FeatureTwice_FailsWithDuplicate()
        {
            var input = Valid();
            input.Rights.Add(new UserRightItemDTO { FeatureId = 5, AccessRight = 1 });

            Assert.Equal([DioceseMessages.RightsDuplicate], Messages(input));
        }

        [Fact]
        public void Save_EmptyEntry_FailsWithItemMissing()
        {
            var input = Valid();
            input.Rights.Add(null!);

            Assert.Equal([DioceseMessages.RightsItemMissing], Messages(input));
        }

        [Fact]
        public void Save_AnEntryWithABadAccessRight_FailsWithTheItemMessage()
        {
            var input = Valid();
            input.Rights[1].AccessRight = 7;

            Assert.Equal([DioceseMessages.RightAccessInvalid], Messages(input));
        }

        [Fact]
        public void Save_RoleMissing_FailsWithRoleRequired()
        {
            var input = Valid();
            input.RoleId = 0;

            Assert.Equal([DioceseMessages.RoleRequired], Messages(input));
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
