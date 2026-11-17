namespace CatholicConnect.Donor.API.Tests.Validators.Category
{
    /// <summary>
    /// Tests for the category validators (<see cref="CategoryCreateDTOValidator"/>, <see cref="CategoryUpdateDTOValidator"/>,
    /// <see cref="CategoryQueryDTOValidator"/>): a valid input passes (spaces, digits and symbols included: the legacy letters-only rule is not
    /// kept) and each failing rule gives its catalog message.
    /// </summary>
    public class CategoryValidatorTests
    {
        [Theory]
        [InlineData("Books")]
        [InlineData("Building Fund 2026")]
        [InlineData("Category Name*")]
        public void Create_ValidName_IsValid(string name)
        {
            Assert.True(new CategoryCreateDTOValidator().Validate(new CategoryCreateDTO { CategoryName = name }).IsValid);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void Create_MissingName_FailsWithCategoryNameRequired(string name)
        {
            Assert.Equal(DonorMessages.CategoryNameRequired, Assert.Single(new CategoryCreateDTOValidator().Validate(new CategoryCreateDTO { CategoryName = name }).Errors).ErrorMessage);
        }

        [Fact]
        public void Create_TooLong_FailsWithCategoryNameTooLong()
        {
            Assert.Equal(DonorMessages.CategoryNameTooLong, Assert.Single(new CategoryCreateDTOValidator().Validate(new CategoryCreateDTO { CategoryName = new string('a', CategoryLimits.NameMaxLength + 1) }).Errors).ErrorMessage);
        }

        [Fact]
        public void Create_PaddedToTheLimit_IsValid()
        {
            Assert.True(new CategoryCreateDTOValidator().Validate(new CategoryCreateDTO { CategoryName = $"  {new string('a', CategoryLimits.NameMaxLength)}  " }).IsValid);
        }

        [Fact]
        public void Update_Rules_FailWithTheirMessages()
        {
            var validator = new CategoryUpdateDTOValidator();

            Assert.True(validator.Validate(new CategoryUpdateDTO { CategoryId = 28, CategoryName = "Books" }).IsValid);
            Assert.Equal(DonorMessages.CategoryRequired, Assert.Single(validator.Validate(new CategoryUpdateDTO { CategoryId = 0, CategoryName = "Books" }).Errors).ErrorMessage);
            Assert.Equal(DonorMessages.CategoryNameRequired, Assert.Single(validator.Validate(new CategoryUpdateDTO { CategoryId = 28 }).Errors).ErrorMessage);
        }

        [Fact]
        public void Query_PagingRules_Apply()
        {
            var validator = new CategoryQueryDTOValidator();

            Assert.True(validator.Validate(new CategoryQueryDTO { IncludeDeleted = true }).IsValid);
            Assert.False(validator.Validate(new CategoryQueryDTO { PageNumber = 0 }).IsValid);
        }
    }
}
