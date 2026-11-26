namespace CatholicConnect.Parish.API.Tests.Validators.StoreCategory
{
    /// <summary>
    /// Tests for the Virtual Store category validators: the name required, trimmed-empty refused and within 100 characters, the description within 500, the display order 1 to
    /// 999, the identifier of an update, and the list query (the shared paging rules and the sort whitelist name and order). Every message is the catalog text.
    /// </summary>
    public class StoreCategoryValidatorTests
    {
        /// <summary>A valid add form.</summary>
        /// <returns>The form.</returns>
        private static StoreCategoryDTO Form()
        {
            return new StoreCategoryDTO { Name = "Books And Resources", Description = "Prayer books.", DisplayOrder = 2, IsInUse = true };
        }

        /// <summary>The messages of the errors of a validation.</summary>
        /// <param name="result">The result.</param>
        /// <returns>The messages.</returns>
        private static string[] Messages(FluentValidation.Results.ValidationResult result)
        {
            return [.. result.Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>A valid form passes; a form without an order and without a description passes.</summary>
        [Fact]
        public void Add_ValidForm_Passes()
        {
            var validator = new StoreCategoryDTOValidator();

            Assert.True(validator.Validate(Form()).IsValid);
            Assert.True(validator.Validate(new StoreCategoryDTO { Name = "Books" }).IsValid);
        }

        /// <summary>A missing or blank name is refused with the required message.</summary>
        /// <param name="name">The name.</param>
        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void Add_NoName_IsRefused(string name)
        {
            var form = Form();
            form.Name = name;

            Assert.Equal([ParishMessages.StoreCategoryNameRequired], Messages(new StoreCategoryDTOValidator().Validate(form)));
        }

        /// <summary>The name and the description may be as long as their columns and no longer.</summary>
        [Fact]
        public void Add_LengthLimits_AreTheColumns()
        {
            var validator = new StoreCategoryDTOValidator();
            var longest = Form();
            longest.Name = new string('n', StoreLimits.CategoryNameMaxLength);
            longest.Description = new string('d', StoreLimits.CategoryDescriptionMaxLength);

            Assert.True(validator.Validate(longest).IsValid);

            longest.Name += "n";
            longest.Description += "d";
            Assert.Equal([ParishMessages.StoreCategoryNameTooLong], Messages(validator.Validate(longest)).Where(message => message == ParishMessages.StoreCategoryNameTooLong));
            Assert.Contains(ParishMessages.StoreCategoryDescriptionTooLong, Messages(validator.Validate(longest)));
        }

        /// <summary>The display order is 1 to 999 when given.</summary>
        /// <param name="order">The order.</param>
        /// <param name="valid">Whether it is accepted.</param>
        [Theory]
        [InlineData(1, true)]
        [InlineData(999, true)]
        [InlineData(0, false)]
        [InlineData(1000, false)]
        [InlineData(-5, false)]
        public void Add_DisplayOrder_IsOneToNineNineNine(short order, bool valid)
        {
            var form = Form();
            form.DisplayOrder = order;

            var result = new StoreCategoryDTOValidator().Validate(form);

            Assert.Equal(valid, result.IsValid);
            Assert.Equal(valid, !Messages(result).Contains(ParishMessages.StoreDisplayOrderInvalid));
        }

        /// <summary>An update needs a positive identifier and the shared rules.</summary>
        [Fact]
        public void Update_NeedsAnIdentifierAndTheSharedRules()
        {
            var validator = new StoreCategoryUpdateDTOValidator();

            Assert.True(validator.Validate(new StoreCategoryUpdateDTO { Id = 5, Name = "Books" }).IsValid);
            Assert.Equal([ParishMessages.StoreCategoryInvalid], Messages(validator.Validate(new StoreCategoryUpdateDTO { Id = 0, Name = "Books" })));
            Assert.Contains(ParishMessages.StoreCategoryNameRequired, Messages(validator.Validate(new StoreCategoryUpdateDTO { Id = 5, Name = "" })));
        }

        /// <summary>The list accepts the sort keys name and order and refuses any other, and the shared paging rules apply.</summary>
        [Fact]
        public void Query_SortWhitelistAndPaging()
        {
            var validator = new StoreCategoryQueryDTOValidator();

            Assert.True(validator.Validate(new StoreCategoryQueryDTO()).IsValid);
            Assert.True(validator.Validate(new StoreCategoryQueryDTO { SortBy = StoreLimits.SortByName }).IsValid);
            Assert.True(validator.Validate(new StoreCategoryQueryDTO { SortBy = StoreLimits.SortByOrder, SortDescending = true }).IsValid);
            Assert.Contains(ValidationMessages.SortByInvalid, Messages(validator.Validate(new StoreCategoryQueryDTO { SortBy = "description" })));
            Assert.False(validator.Validate(new StoreCategoryQueryDTO { PageNumber = 0 }).IsValid);
            Assert.False(validator.Validate(new StoreCategoryQueryDTO { PageSize = Constant.Paging.MaxPageSize + 1 }).IsValid);
        }
    }
}
