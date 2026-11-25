namespace CatholicConnect.Event.API.Tests.Validators.Role
{
    /// <summary>
    /// Tests for the role validators (script 161): the name rule with valid and failing values and the shared paging rules of the list.
    /// </summary>
    public class RoleValidatorTests
    {
        private static string[] Messages(string name)
        {
            return [.. new RoleDTOValidator().Validate(new RoleDTO { RoleName = name }).Errors.Select(error => error.ErrorMessage)];
        }

        [Theory]
        [InlineData("Coordinator")]
        [InlineData("Front Desk (Volunteer) & Guest-Relations")]
        [InlineData("O'Brien Team 2.0")]
        public void Name_Valid_HasNoError(string name)
        {
            Assert.Empty(Messages(name));
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void Name_Missing_FailsWithRequired(string name)
        {
            Assert.Equal([EventMessages.RoleNameRequired], Messages(name));
        }

        [Fact]
        public void Name_Of51_FailsWithRequired()
        {
            Assert.Equal([EventMessages.RoleNameRequired], Messages(new string('a', RoleLimits.NameMaxLength + 1)));
        }

        [Fact]
        public void Name_Of50_IsValid()
        {
            Assert.Empty(Messages(new string('a', RoleLimits.NameMaxLength)));
        }

        [Theory]
        [InlineData("Role<script>")]
        [InlineData("Role;DROP")]
        [InlineData("Role/Admin")]
        public void Name_WithAForbiddenCharacter_FailsWithInvalid(string name)
        {
            Assert.Equal([EventMessages.RoleNameInvalid], Messages(name));
        }

        [Fact]
        public void Query_DefaultPaging_IsValid()
        {
            Assert.True(new RoleQueryDTOValidator().Validate(new RoleQueryDTO()).IsValid);
        }

        [Fact]
        public void Query_PageZero_IsNotValid()
        {
            Assert.False(new RoleQueryDTOValidator().Validate(new RoleQueryDTO { PageNumber = 0 }).IsValid);
        }
    }
}
