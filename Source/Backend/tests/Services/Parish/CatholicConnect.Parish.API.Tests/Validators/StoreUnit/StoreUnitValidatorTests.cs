namespace CatholicConnect.Parish.API.Tests.Validators.StoreUnit
{
    /// <summary>
    /// Tests for the Virtual Store unit validators: the name required, blank refused and within 30 characters, the identifier of an update, and the list query (the shared paging
    /// rules and the sort whitelist name, items and status). Every message is the catalog text.
    /// </summary>
    public class StoreUnitValidatorTests
    {
        /// <summary>The messages of the errors of a validation.</summary>
        /// <param name="result">The result.</param>
        /// <returns>The messages.</returns>
        private static string[] Messages(FluentValidation.Results.ValidationResult result)
        {
            return [.. result.Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>A valid form passes, active or not.</summary>
        [Fact]
        public void Add_ValidForm_Passes()
        {
            var validator = new StoreUnitDTOValidator();

            Assert.True(validator.Validate(new StoreUnitDTO { Name = "Bottle" }).IsValid);
            Assert.True(validator.Validate(new StoreUnitDTO { Name = "Bottle", IsActive = false }).IsValid);
        }

        /// <summary>A missing or blank name is refused with the required message.</summary>
        /// <param name="name">The name.</param>
        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void Add_NoName_IsRefused(string name)
        {
            Assert.Equal([ParishMessages.StoreUnitNameRequired], Messages(new StoreUnitDTOValidator().Validate(new StoreUnitDTO { Name = name })));
        }

        /// <summary>The name may be as long as its column and no longer.</summary>
        [Fact]
        public void Add_NameLimit_IsTheColumn()
        {
            var validator = new StoreUnitDTOValidator();

            Assert.True(validator.Validate(new StoreUnitDTO { Name = new string('n', StoreLimits.UnitNameMaxLength) }).IsValid);
            Assert.Equal([ParishMessages.StoreUnitNameTooLong], Messages(validator.Validate(new StoreUnitDTO { Name = new string('n', StoreLimits.UnitNameMaxLength + 1) })));
            Assert.Equal(30, StoreLimits.UnitNameMaxLength);
        }

        /// <summary>An update needs a positive identifier and the shared rules.</summary>
        [Fact]
        public void Update_NeedsAnIdentifierAndTheSharedRules()
        {
            var validator = new StoreUnitUpdateDTOValidator();

            Assert.True(validator.Validate(new StoreUnitUpdateDTO { Id = 105, Name = "Bottle" }).IsValid);
            Assert.Equal([ParishMessages.StoreUnitInvalid], Messages(validator.Validate(new StoreUnitUpdateDTO { Id = 0, Name = "Bottle" })));
            Assert.Contains(ParishMessages.StoreUnitNameRequired, Messages(validator.Validate(new StoreUnitUpdateDTO { Id = 105, Name = "" })));
        }

        /// <summary>The list accepts the sort keys name, items and status and refuses any other, and the shared paging rules apply.</summary>
        [Fact]
        public void Query_SortWhitelistAndPaging()
        {
            var validator = new StoreUnitQueryDTOValidator();

            Assert.True(validator.Validate(new StoreUnitQueryDTO()).IsValid);
            Assert.True(validator.Validate(new StoreUnitQueryDTO { SortBy = StoreLimits.SortByName }).IsValid);
            Assert.True(validator.Validate(new StoreUnitQueryDTO { SortBy = StoreLimits.SortByItems, SortDescending = true }).IsValid);
            Assert.True(validator.Validate(new StoreUnitQueryDTO { SortBy = StoreLimits.SortByStatus }).IsValid);
            Assert.Contains(ValidationMessages.SortByInvalid, Messages(validator.Validate(new StoreUnitQueryDTO { SortBy = "order" })));
            Assert.False(validator.Validate(new StoreUnitQueryDTO { PageNumber = 0 }).IsValid);
            Assert.False(validator.Validate(new StoreUnitQueryDTO { PageSize = Constant.Paging.MaxPageSize + 1 }).IsValid);
        }
    }
}
