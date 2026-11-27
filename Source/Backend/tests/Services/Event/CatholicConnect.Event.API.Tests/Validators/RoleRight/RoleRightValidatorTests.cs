namespace CatholicConnect.Event.API.Tests.Validators.RoleRight
{
    /// <summary>
    /// Tests for the role right validators: a valid request passes and each failing rule gives its catalog message.
    /// </summary>
    public class RoleRightValidatorTests
    {
        private static RoleRightDTO Valid()
        {
            return new RoleRightDTO { RoleId = 2, Rights = [new RoleRightItemDTO { FeatureId = 3, AccessRight = 0 }, new RoleRightItemDTO { FeatureId = 4, AccessRight = 1 }, new RoleRightItemDTO { FeatureId = 5, AccessRight = 2 }] };
        }

        private static string[] Messages(RoleRightDTO input)
        {
            return [.. new RoleRightDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void Dto_ValidRights_IsValid()
        {
            Assert.True(new RoleRightDTOValidator().Validate(Valid()).IsValid);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void Dto_RoleNotPositive_GivesRoleRequired(int roleId)
        {
            var input = Valid();
            input.RoleId = roleId;

            Assert.Equal([EventMessages.RoleRightRoleRequired], Messages(input));
        }

        [Fact]
        public void Dto_NoRights_GivesRightsRequired()
        {
            var input = Valid();
            input.Rights = [];

            Assert.Contains(EventMessages.RoleRightRightsRequired, Messages(input));
        }

        [Theory]
        [InlineData(-1)]
        [InlineData(3)]
        public void Dto_AccessOutOfRange_GivesAccessInvalid(int access)
        {
            var input = Valid();
            input.Rights[0].AccessRight = access;

            Assert.Equal([EventMessages.RoleRightAccessInvalid], Messages(input));
        }

        [Fact]
        public void Dto_FeatureNotPositive_GivesFeatureInvalid()
        {
            var input = Valid();
            input.Rights[0].FeatureId = 0;

            Assert.Equal([EventMessages.RoleRightFeatureInvalid], Messages(input));
        }

        [Fact]
        public void Dto_DuplicateFeature_GivesDuplicate()
        {
            var input = Valid();
            input.Rights[1].FeatureId = 3;

            Assert.Equal([EventMessages.RoleRightDuplicate], Messages(input));
        }

        [Fact]
        public void Query_RoleNotPositive_GivesRoleRequired()
        {
            var errors = new RoleRightQueryDTOValidator().Validate(new RoleRightQueryDTO { RoleId = 0 }).Errors;

            Assert.Equal([EventMessages.RoleRightRoleRequired], errors.Select(error => error.ErrorMessage));
            Assert.True(new RoleRightQueryDTOValidator().Validate(new RoleRightQueryDTO { RoleId = 2 }).IsValid);
        }
    }
}
