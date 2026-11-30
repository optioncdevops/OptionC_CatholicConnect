namespace CatholicConnect.Parish.API.Tests.Validators.StoreItem
{
    /// <summary>
    /// Tests for the Virtual Store item validators: the category and the name required, every text within its column, the quantity 0 to 99,999, the unit 1 to 5, the low stock
    /// level, the price 0.00 to 999,999.99 with two decimals, the identifier and the row version of an update; the list query (paging, the sort whitelist and the filters); the
    /// quantity change (a number, or an adjustment), the quantity grid, the status change (one to 200 different items, an operation 1 to 6), the photo upload (2 MB, JPEG or
    /// PNG extension) and the main photo. Every message is the catalog text.
    /// </summary>
    public class StoreItemValidatorTests
    {
        /// <summary>A valid add form.</summary>
        /// <returns>The form.</returns>
        private static StoreItemDTO Form()
        {
            return new StoreItemDTO { CategoryId = 5, Name = "Wooden Rosary", Code = "R-1", ShortDescription = "Olive wood.", Quantity = 4, UnitId = 1, LowStockLevel = 2, Price = 12.50m, PriceNote = "Each", NewUntil = new DateTime(2026, 12, 31), NotesForOffice = "Shelf 2" };
        }

        /// <summary>The messages of the errors of a validation.</summary>
        /// <param name="result">The result.</param>
        /// <returns>The messages.</returns>
        private static string[] Messages(FluentValidation.Results.ValidationResult result)
        {
            return [.. result.Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>An upload of a file.</summary>
        /// <param name="length">The size.</param>
        /// <param name="name">The file name.</param>
        /// <returns>The file.</returns>
        private static FormFile Upload(int length, string name)
        {
            return new FormFile(new MemoryStream(new byte[length]), 0, length, "file", name);
        }

        /// <summary>A valid form passes, and a form with only the required fields passes.</summary>
        [Fact]
        public void Add_ValidForm_Passes()
        {
            var validator = new StoreItemDTOValidator();

            Assert.True(validator.Validate(Form()).IsValid);
            Assert.True(validator.Validate(new StoreItemDTO { CategoryId = 5, Name = "Wooden Rosary", Quantity = 0 }).IsValid);
        }

        /// <summary>A missing category and a missing or blank name are refused with their messages.</summary>
        [Fact]
        public void Add_NoCategoryOrName_IsRefused()
        {
            var validator = new StoreItemDTOValidator();
            var form = Form();
            form.CategoryId = 0;
            Assert.Equal([ParishMessages.StoreItemCategoryRequired], Messages(validator.Validate(form)));

            form = Form();
            form.Name = "  ";
            Assert.Equal([ParishMessages.StoreItemNameRequired], Messages(validator.Validate(form)));
        }

        /// <summary>The texts may be as long as their columns and no longer.</summary>
        [Fact]
        public void Add_LengthLimits_AreTheColumns()
        {
            var validator = new StoreItemDTOValidator();
            var longest = Form();
            longest.Name = new string('n', StoreLimits.ItemNameMaxLength);
            longest.Code = new string('c', StoreLimits.ItemCodeMaxLength);
            longest.ShortDescription = new string('s', StoreLimits.ShortDescriptionMaxLength);
            longest.FullDescription = new string('f', StoreLimits.FullDescriptionMaxLength);
            longest.PriceNote = new string('p', StoreLimits.PriceNoteMaxLength);
            longest.NotesForOffice = new string('o', StoreLimits.NotesForOfficeMaxLength);
            Assert.True(validator.Validate(longest).IsValid);

            var too = Form();
            too.Name = new string('n', StoreLimits.ItemNameMaxLength + 1);
            Assert.Equal([ParishMessages.StoreItemNameTooLong], Messages(validator.Validate(too)));
            too = Form();
            too.Code = new string('c', StoreLimits.ItemCodeMaxLength + 1);
            Assert.Equal([ParishMessages.StoreItemCodeTooLong], Messages(validator.Validate(too)));
            too = Form();
            too.ShortDescription = new string('s', StoreLimits.ShortDescriptionMaxLength + 1);
            Assert.Equal([ParishMessages.StoreShortDescriptionTooLong], Messages(validator.Validate(too)));
            too = Form();
            too.FullDescription = new string('f', StoreLimits.FullDescriptionMaxLength + 1);
            Assert.Equal([ParishMessages.StoreFullDescriptionTooLong], Messages(validator.Validate(too)));
            too = Form();
            too.PriceNote = new string('p', StoreLimits.PriceNoteMaxLength + 1);
            Assert.Equal([ParishMessages.StorePriceNoteTooLong], Messages(validator.Validate(too)));
            too = Form();
            too.NotesForOffice = new string('o', StoreLimits.NotesForOfficeMaxLength + 1);
            Assert.Equal([ParishMessages.StoreNotesTooLong], Messages(validator.Validate(too)));
        }

        /// <summary>The quantity is a whole number from 0 to 99,999: a negative one has its own message.</summary>
        /// <param name="quantity">The quantity.</param>
        /// <param name="message">The message of the refusal, or null when it passes.</param>
        [Theory]
        [InlineData(0, null)]
        [InlineData(99999, null)]
        [InlineData(-1, "Quantity Cannot Be Less Than Zero.")]
        [InlineData(100000, "Quantity Must Be 99999 Or Fewer.")]
        public void Add_Quantity_IsZeroToNinetyNineThousand(int quantity, string? message)
        {
            var form = Form();
            form.Quantity = quantity;

            var result = new StoreItemDTOValidator().Validate(form);

            Assert.Equal(message is null, result.IsValid);
            Assert.Equal(message is null ? [] : [message], Messages(result));
        }

        /// <summary>The unit is 1 to 5 and the low stock level 0 to 99,998 when given.</summary>
        [Fact]
        public void Add_UnitAndLowStockLevel_AreChecked()
        {
            var validator = new StoreItemDTOValidator();
            var form = Form();
            form.UnitId = 0;
            Assert.Equal([ParishMessages.StoreUnitInvalid], Messages(validator.Validate(form)));
            form.UnitId = 6;
            Assert.Equal([ParishMessages.StoreUnitInvalid], Messages(validator.Validate(form)));
            form.UnitId = StoreLimits.UnitMax;
            Assert.True(validator.Validate(form).IsValid);
            form.UnitId = null;
            form.LowStockLevel = -1;
            Assert.Equal([ParishMessages.StoreLowStockLevelInvalid], Messages(validator.Validate(form)));
            form.LowStockLevel = StoreLimits.LowStockLevelMax + 1;
            Assert.Equal([ParishMessages.StoreLowStockLevelInvalid], Messages(validator.Validate(form)));
            form.LowStockLevel = StoreLimits.LowStockLevelMax;
            Assert.True(validator.Validate(form).IsValid);
        }

        /// <summary>The price is 0.00 to 999,999.99 with at most two decimals when given.</summary>
        /// <param name="price">The price text.</param>
        /// <param name="valid">Whether it is accepted.</param>
        [Theory]
        [InlineData("0", true)]
        [InlineData("12.5", true)]
        [InlineData("999999.99", true)]
        [InlineData("-0.01", false)]
        [InlineData("1000000", false)]
        [InlineData("1.005", false)]
        public void Add_Price_IsInRangeWithTwoDecimals(string price, bool valid)
        {
            var form = Form();
            form.Price = decimal.Parse(price, System.Globalization.CultureInfo.InvariantCulture);

            var result = new StoreItemDTOValidator().Validate(form);

            Assert.Equal(valid, result.IsValid);
            Assert.Equal(valid, !Messages(result).Contains(ParishMessages.StorePriceInvalid));
        }

        /// <summary>An update needs a positive identifier and a positive row version besides the shared rules.</summary>
        [Fact]
        public void Update_NeedsTheIdentifierAndTheRowVersion()
        {
            var validator = new StoreItemUpdateDTOValidator();
            var update = new StoreItemUpdateDTO { Id = 5, RowVersion = 3, CategoryId = 5, Name = "Wooden Rosary" };

            Assert.True(validator.Validate(update).IsValid);
            update.Id = 0;
            Assert.Equal([ParishMessages.StoreItemInvalid], Messages(validator.Validate(update)));
            update.Id = 5;
            update.RowVersion = 0;
            Assert.Equal([ParishMessages.StoreItemInvalid], Messages(validator.Validate(update)));
            update.RowVersion = 3;
            update.Name = "";
            Assert.Equal([ParishMessages.StoreItemNameRequired], Messages(validator.Validate(update)));
        }

        /// <summary>The list accepts every staff sort key and refuses any other.</summary>
        [Fact]
        public void Query_SortWhitelist()
        {
            var validator = new StoreItemQueryDTOValidator();

            foreach (string sortBy in new[] { StoreLimits.SortByName, StoreLimits.SortByCode, StoreLimits.SortByCategory, StoreLimits.SortByQuantity, StoreLimits.SortByStatus, StoreLimits.SortByUpdated })
            {
                Assert.True(validator.Validate(new StoreItemQueryDTO { SortBy = sortBy }).IsValid);
            }

            Assert.Contains(ValidationMessages.SortByInvalid, Messages(validator.Validate(new StoreItemQueryDTO { SortBy = "price" })));
            Assert.Contains(ValidationMessages.SortByInvalid, Messages(validator.Validate(new StoreItemQueryDTO { SortBy = "NotesForOffice" })));
        }

        /// <summary>The filters are checked: a positive category, an availability 1 to 3 and a publish status 1 to 4.</summary>
        [Fact]
        public void Query_Filters_AreChecked()
        {
            var validator = new StoreItemQueryDTOValidator();

            Assert.True(validator.Validate(new StoreItemQueryDTO { CategoryId = 5, AvailabilityId = 2, PublishStatus = StoreLimits.PublishStatusArchived, FeaturedOnly = true, StaleOnly = true }).IsValid);
            Assert.Contains(ParishMessages.StoreCategoryInvalid, Messages(validator.Validate(new StoreItemQueryDTO { CategoryId = -1 })));
            Assert.Contains(ParishMessages.StoreAvailabilityInvalid, Messages(validator.Validate(new StoreItemQueryDTO { AvailabilityId = 4 })));
            Assert.Contains(ParishMessages.StorePublishStatusInvalid, Messages(validator.Validate(new StoreItemQueryDTO { PublishStatus = 0 })));
            Assert.Contains(ParishMessages.StorePublishStatusInvalid, Messages(validator.Validate(new StoreItemQueryDTO { PublishStatus = 5 })));
            Assert.False(validator.Validate(new StoreItemQueryDTO { PageSize = Constant.Paging.MaxPageSize + 1 }).IsValid);
        }

        /// <summary>A quantity change is a number from 0 to 99,999, or an adjustment from -99,999 to 99,999, and the reason is within its column.</summary>
        [Fact]
        public void Quantity_NumberOrAdjustment()
        {
            var validator = new StoreItemQuantityDTOValidator();

            Assert.True(validator.Validate(new StoreItemQuantityDTO { Id = 5, Quantity = 0, Reason = "Count" }).IsValid);
            Assert.Equal([ParishMessages.StoreQuantityNegative], Messages(validator.Validate(new StoreItemQuantityDTO { Id = 5, Quantity = -1, Reason = "Count" })));
            Assert.Equal([ParishMessages.StoreQuantityTooLarge], Messages(validator.Validate(new StoreItemQuantityDTO { Id = 5, Quantity = 100000, Reason = "Count" })));
            Assert.True(validator.Validate(new StoreItemQuantityDTO { Id = 5, Quantity = -3, IsAdjustment = true, Reason = "Gift" }).IsValid);
            Assert.Equal([ParishMessages.StoreQuantityOutOfRange], Messages(validator.Validate(new StoreItemQuantityDTO { Id = 5, Quantity = 100000, IsAdjustment = true, Reason = "Gift" })));
            Assert.Equal([ParishMessages.StoreItemInvalid], Messages(validator.Validate(new StoreItemQuantityDTO { Id = 0, Quantity = 1, Reason = "Count" })));
            Assert.Equal([ParishMessages.StoreReasonRequired], Messages(validator.Validate(new StoreItemQuantityDTO { Id = 5, Quantity = 4 })));
            Assert.Equal([ParishMessages.StoreReasonRequired], Messages(validator.Validate(new StoreItemQuantityDTO { Id = 5, Quantity = 4, Reason = "  " })));
            Assert.Equal([ParishMessages.StoreReasonTooLong], Messages(validator.Validate(new StoreItemQuantityDTO { Id = 5, Quantity = 1, Reason = new string('r', StoreLimits.ReasonMaxLength + 1) })));
        }

        /// <summary>The quantity grid needs one to 200 different positive items with quantities in range.</summary>
        [Fact]
        public void Quantities_Rules()
        {
            var validator = new StoreItemQuantitiesDTOValidator();
            var rows = Enumerable.Range(1, StoreLimits.BulkMax).Select(id => new StoreItemQuantityRowDTO { ItemId = id, Quantity = 1 }).ToList();

            Assert.True(validator.Validate(new StoreItemQuantitiesDTO { Rows = rows, Reason = "Grid count" }).IsValid);
            Assert.Equal([ParishMessages.StoreReasonRequired], Messages(validator.Validate(new StoreItemQuantitiesDTO { Rows = rows })));
            Assert.Equal([ParishMessages.StoreItemsRequired], Messages(validator.Validate(new StoreItemQuantitiesDTO { Reason = "Grid count" })));
            rows.Add(new StoreItemQuantityRowDTO { ItemId = 999, Quantity = 1 });
            Assert.Equal([ParishMessages.StoreItemsTooMany], Messages(validator.Validate(new StoreItemQuantitiesDTO { Rows = rows, Reason = "Grid count" })));
            Assert.Equal([ParishMessages.StoreItemsTooMany], Messages(validator.Validate(new StoreItemQuantitiesDTO { Reason = "Grid count", Rows = [new StoreItemQuantityRowDTO { ItemId = 5 }, new StoreItemQuantityRowDTO { ItemId = 5 }] })));
            Assert.Contains(ParishMessages.StoreItemInvalid, Messages(validator.Validate(new StoreItemQuantitiesDTO { Reason = "Grid count", Rows = [new StoreItemQuantityRowDTO { ItemId = 0, Quantity = 1 }] })));
            Assert.Contains(ParishMessages.StoreQuantityNegative, Messages(validator.Validate(new StoreItemQuantitiesDTO { Reason = "Grid count", Rows = [new StoreItemQuantityRowDTO { ItemId = 5, Quantity = -1 }] })));
            Assert.Contains(ParishMessages.StoreQuantityTooLarge, Messages(validator.Validate(new StoreItemQuantitiesDTO { Reason = "Grid count", Rows = [new StoreItemQuantityRowDTO { ItemId = 5, Quantity = 100000 }] })));
        }

        /// <summary>A status change needs one to 200 different positive items and an operation from 1 to 6.</summary>
        [Fact]
        public void Status_Rules()
        {
            var validator = new StoreItemStatusDTOValidator();

            Assert.True(validator.Validate(new StoreItemStatusDTO { Ids = [5], Operation = StoreLimits.OperationPublish }).IsValid);
            Assert.True(validator.Validate(new StoreItemStatusDTO { Ids = [.. Enumerable.Range(1, StoreLimits.BulkMax)], Operation = StoreLimits.OperationUnfeature }).IsValid);
            Assert.Equal([ParishMessages.StoreItemsRequired], Messages(validator.Validate(new StoreItemStatusDTO { Operation = StoreLimits.OperationPublish })));
            Assert.Equal([ParishMessages.StoreItemsTooMany], Messages(validator.Validate(new StoreItemStatusDTO { Ids = [.. Enumerable.Range(1, StoreLimits.BulkMax + 1)], Operation = StoreLimits.OperationPublish })));
            Assert.Equal([ParishMessages.StoreItemsTooMany], Messages(validator.Validate(new StoreItemStatusDTO { Ids = [5, 5], Operation = StoreLimits.OperationPublish })));
            Assert.Contains(ParishMessages.StoreItemInvalid, Messages(validator.Validate(new StoreItemStatusDTO { Ids = [0], Operation = StoreLimits.OperationPublish })));
            Assert.Equal([ParishMessages.StoreOperationInvalid], Messages(validator.Validate(new StoreItemStatusDTO { Ids = [5], Operation = 0 })));
            Assert.Equal([ParishMessages.StoreOperationInvalid], Messages(validator.Validate(new StoreItemStatusDTO { Ids = [5], Operation = 7 })));
        }

        /// <summary>A photo upload needs an item and a JPEG or PNG file of at most 2 MB whose name fits its column.</summary>
        [Fact]
        public void Image_Rules()
        {
            var validator = new StoreItemImageDTOValidator();

            Assert.True(validator.Validate(new StoreItemImageDTO { ItemId = 5, File = Upload(10, "a.png") }).IsValid);
            Assert.True(validator.Validate(new StoreItemImageDTO { ItemId = 5, File = Upload(StoreLimits.MaxImageBytes, "A.JPG") }).IsValid);
            Assert.True(validator.Validate(new StoreItemImageDTO { ItemId = 5, File = Upload(10, "a.jpeg") }).IsValid);
            Assert.Equal([ParishMessages.StoreItemInvalid], Messages(validator.Validate(new StoreItemImageDTO { ItemId = 0, File = Upload(10, "a.png") })));
            Assert.Equal([ParishMessages.StoreImageRequired], Messages(validator.Validate(new StoreItemImageDTO { ItemId = 5 })));
            Assert.Equal([ParishMessages.StoreImageRequired], Messages(validator.Validate(new StoreItemImageDTO { ItemId = 5, File = Upload(0, "a.png") })));
            Assert.Equal([ParishMessages.StoreImageTooLarge], Messages(validator.Validate(new StoreItemImageDTO { ItemId = 5, File = Upload(StoreLimits.MaxImageBytes + 1, "a.png") })));
            Assert.Equal([ParishMessages.StoreImageNameTooLong], Messages(validator.Validate(new StoreItemImageDTO { ItemId = 5, File = Upload(10, new string('a', StoreLimits.OriginalFileNameMaxLength) + ".png") })));
            Assert.Equal([ParishMessages.StoreImageInvalid], Messages(validator.Validate(new StoreItemImageDTO { ItemId = 5, File = Upload(10, "a.gif") })));
            Assert.Equal([ParishMessages.StoreImageInvalid], Messages(validator.Validate(new StoreItemImageDTO { ItemId = 5, File = Upload(10, "a.svg") })));
            Assert.Equal([ParishMessages.StoreImageInvalid], Messages(validator.Validate(new StoreItemImageDTO { ItemId = 5, File = Upload(10, "noextension") })));
        }

        /// <summary>The main photo needs a positive item and a positive photo.</summary>
        [Fact]
        public void MainImage_Rules()
        {
            var validator = new StoreItemMainImageDTOValidator();

            Assert.True(validator.Validate(new StoreItemMainImageDTO { ItemId = 5, ImageId = 9 }).IsValid);
            Assert.Equal([ParishMessages.StoreItemInvalid], Messages(validator.Validate(new StoreItemMainImageDTO { ItemId = 0, ImageId = 9 })));
            Assert.Equal([ParishMessages.StoreImageIdInvalid], Messages(validator.Validate(new StoreItemMainImageDTO { ItemId = 5, ImageId = 0 })));
        }
    }
}
