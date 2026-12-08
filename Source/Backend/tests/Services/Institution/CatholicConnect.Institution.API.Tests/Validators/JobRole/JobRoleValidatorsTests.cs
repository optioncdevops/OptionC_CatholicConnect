namespace CatholicConnect.Institution.API.Tests.Validators.JobRole
{
    /// <summary>
    /// Tests for <see cref="JobRoleBaseDTOValidator"/>, <see cref="JobRoleDTOValidator"/> and <see cref="JobRoleQueryDTOValidator"/>: valid inputs pass, each failing rule answers
    /// its message.
    /// </summary>
    public class JobRoleValidatorsTests
    {
        [Fact]
        public void Base_Valid_IsValid()
        {
            Assert.True(new JobRoleBaseDTOValidator().Validate(new JobRoleBaseDTO { Name = "Librarian", RoleCategoryId = 9, DisplayOrder = 30 }).IsValid);
        }

        [Theory]
        [InlineData(" ", 9, 0, JobRoleMessages.NameRequired)]
        [InlineData("x", 0, 0, JobRoleMessages.CategoryRequired)]
        [InlineData("x", 9, -1, JobRoleMessages.DisplayOrderInvalid)]
        [InlineData("x", 9, JobRoleLimits.DisplayOrderMax + 1, JobRoleMessages.DisplayOrderInvalid)]
        public void Base_InvalidField_AnswersItsMessage(string name, int category, int order, string message)
        {
            var result = new JobRoleBaseDTOValidator().Validate(new JobRoleBaseDTO { Name = name, RoleCategoryId = category, DisplayOrder = order });

            Assert.Contains(result.Errors, error => error.ErrorMessage == message);
        }

        [Fact]
        public void Base_NameTooLong_AnswersItsMessage()
        {
            var result = new JobRoleBaseDTOValidator().Validate(new JobRoleBaseDTO { Name = new string('n', JobRoleLimits.NameMaxLength + 1), RoleCategoryId = 9 });

            Assert.Contains(result.Errors, error => error.ErrorMessage == JobRoleMessages.NameTooLong);
        }

        [Fact]
        public void Edit_NoId_IsRefused_AndValidEditPasses()
        {
            var refused = new JobRoleDTOValidator().Validate(new JobRoleDTO { Id = 0, Name = "Teacher", RoleCategoryId = 3 });
            var valid = new JobRoleDTOValidator().Validate(new JobRoleDTO { Id = 4, Name = "Teacher", RoleCategoryId = 3 });

            Assert.Contains(refused.Errors, error => error.ErrorMessage == JobRoleMessages.JobRoleRequired);
            Assert.True(valid.IsValid);
        }

        [Theory]
        [InlineData("name", true)]
        [InlineData("category", true)]
        [InlineData("displayOrder", true)]
        [InlineData("status", true)]
        [InlineData("systemCode", false)]
        public void Query_SortColumn_FollowsTheWhitelist(string sortBy, bool valid)
        {
            var result = new JobRoleQueryDTOValidator().Validate(new JobRoleQueryDTO { SortBy = sortBy });

            Assert.Equal(valid, result.IsValid);
        }

        [Fact]
        public void Query_PageSizeOverTheMaximum_IsRefused()
        {
            Assert.False(new JobRoleQueryDTOValidator().Validate(new JobRoleQueryDTO { PageSize = Constant.Paging.MaxPageSize + 1 }).IsValid);
        }
    }
}
