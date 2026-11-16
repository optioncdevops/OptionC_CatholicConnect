namespace CatholicConnect.Diocese.API.Tests.Validators.MinistryGroup
{
    /// <summary>
    /// Tests for the Groups validators: the shared paging, search and sort rules, and the group of a details page.
    /// </summary>
    public class MinistryGroupValidatorTests
    {
        [Fact]
        public void MyGroupsQuery_PagingRulesAreTheSharedOnes()
        {
            Assert.True(new MinistryGroupQueryDTOValidator().Validate(new MinistryGroupQueryDTO { PageNumber = 1, PageSize = 10 }).IsValid);
            Assert.False(new MinistryGroupQueryDTOValidator().Validate(new MinistryGroupQueryDTO { PageNumber = 0, PageSize = 10 }).IsValid);
            Assert.False(new MinistryGroupQueryDTOValidator().Validate(new MinistryGroupQueryDTO { PageNumber = 1, PageSize = Constant.Paging.MaxPageSize + 1 }).IsValid);
            Assert.False(new MinistryGroupQueryDTOValidator().Validate(new MinistryGroupQueryDTO { PageNumber = 1, PageSize = 10, Search = new string('x', Constant.Paging.MaxSearchLength + 1) }).IsValid);
        }

        [Fact]
        public void DetailQuery_NeedsTheGroup()
        {
            var valid = new MinistryGroupDetailQueryDTO { MinistryId = 5, PageNumber = 1, PageSize = 10 };
            var none = new MinistryGroupDetailQueryDTO { PageNumber = 1, PageSize = 10 };

            Assert.True(new MinistryGroupDetailQueryDTOValidator().Validate(valid).IsValid);
            Assert.Equal([DioceseMessages.GroupIdRequired], new MinistryGroupDetailQueryDTOValidator().Validate(none).Errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void DetailQuery_PagingRulesAreTheSharedOnes()
        {
            Assert.False(new MinistryGroupDetailQueryDTOValidator().Validate(new MinistryGroupDetailQueryDTO { MinistryId = 5, PageNumber = 0, PageSize = 10 }).IsValid);
            Assert.False(new MinistryGroupDetailQueryDTOValidator().Validate(new MinistryGroupDetailQueryDTO { MinistryId = 5, PageNumber = 1, PageSize = Constant.Paging.MaxPageSize + 1 }).IsValid);
        }
    }
}
