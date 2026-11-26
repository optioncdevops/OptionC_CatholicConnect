namespace CatholicConnect.Parish.API.Tests.Validators.StoreCatalog
{
    /// <summary>
    /// Tests for the member catalogue query validator: the shared paging rules, the sort whitelist (featured, name, recent, newest, price), a positive category and an availability 1 to 3.
    /// </summary>
    public class StoreCatalogValidatorTests
    {
        /// <summary>The messages of the errors of a validation.</summary>
        /// <param name="result">The result.</param>
        /// <returns>The messages.</returns>
        private static string[] Messages(FluentValidation.Results.ValidationResult result)
        {
            return [.. result.Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>A query without values passes, and every allowed sort key passes.</summary>
        [Fact]
        public void Query_Defaults_AndEverySortKeyPass()
        {
            var validator = new StoreCatalogQueryDTOValidator();

            Assert.True(validator.Validate(new StoreCatalogQueryDTO()).IsValid);
            foreach (string sortBy in new[] { StoreLimits.SortByFeatured, StoreLimits.SortByName, StoreLimits.SortByRecent, StoreLimits.SortByNewest, StoreLimits.SortByPrice })
            {
                Assert.True(validator.Validate(new StoreCatalogQueryDTO { SortBy = sortBy }).IsValid);
            }
        }

        /// <summary>A sort key outside the whitelist, including the staff keys, is refused.</summary>
        /// <param name="sortBy">The sort key.</param>
        [Theory]
        [InlineData("code")]
        [InlineData("status")]
        [InlineData("quantity")]
        [InlineData("NotesForOffice")]
        public void Query_UnknownSort_IsRefused(string sortBy)
        {
            Assert.Contains(ValidationMessages.SortByInvalid, Messages(new StoreCatalogQueryDTOValidator().Validate(new StoreCatalogQueryDTO { SortBy = sortBy })));
        }

        /// <summary>The category must be positive and the availability 1 to 3 when given.</summary>
        [Fact]
        public void Query_Filters_AreChecked()
        {
            var validator = new StoreCatalogQueryDTOValidator();

            Assert.True(validator.Validate(new StoreCatalogQueryDTO { CategoryId = 5, AvailabilityId = StoreLimits.AvailabilityOutOfStock }).IsValid);
            Assert.Contains(ParishMessages.StoreCategoryInvalid, Messages(validator.Validate(new StoreCatalogQueryDTO { CategoryId = 0 })));
            Assert.Contains(ParishMessages.StoreAvailabilityInvalid, Messages(validator.Validate(new StoreCatalogQueryDTO { AvailabilityId = 0 })));
            Assert.Contains(ParishMessages.StoreAvailabilityInvalid, Messages(validator.Validate(new StoreCatalogQueryDTO { AvailabilityId = 4 })));
        }

        /// <summary>The shared paging rules apply: the page from 1 and the page size within the limit.</summary>
        [Fact]
        public void Query_PagingRules_Apply()
        {
            var validator = new StoreCatalogQueryDTOValidator();

            Assert.False(validator.Validate(new StoreCatalogQueryDTO { PageNumber = 0 }).IsValid);
            Assert.False(validator.Validate(new StoreCatalogQueryDTO { PageSize = 0 }).IsValid);
            Assert.False(validator.Validate(new StoreCatalogQueryDTO { PageSize = Constant.Paging.MaxPageSize + 1 }).IsValid);
            Assert.False(validator.Validate(new StoreCatalogQueryDTO { Search = new string('s', Constant.Paging.MaxSearchLength + 1) }).IsValid);
            Assert.True(validator.Validate(new StoreCatalogQueryDTO { PageSize = Constant.Paging.MaxPageSize }).IsValid);
        }
    }
}
