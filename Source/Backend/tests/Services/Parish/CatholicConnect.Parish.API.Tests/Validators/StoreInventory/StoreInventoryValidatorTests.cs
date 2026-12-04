namespace CatholicConnect.Parish.API.Tests.Validators.StoreInventory
{
    /// <summary>
    /// Tests for the stock ledger validators of the Virtual Store: the item, the reference, the notes and the submission key of every single posting; the quantity 1 to 99,999 and
    /// the source of a Stock In; the quantity and the reason code of a Stock Out; the counted quantity 0 to 99,999 and the required reason of an Adjustment; the bulk adjustment
    /// (one to 200 different items, a reason for every row or for the batch); the reversal; and the five list queries (paging, the sort whitelist, the filters and the day range).
    /// Every message is the catalog text.
    /// </summary>
    public class StoreInventoryValidatorTests
    {
        /// <summary>The messages of the errors of a validation.</summary>
        /// <param name="result">The result.</param>
        /// <returns>The messages.</returns>
        private static string[] Messages(FluentValidation.Results.ValidationResult result)
        {
            return [.. result.Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>A valid Stock In.</summary>
        /// <returns>The form.</returns>
        private static StoreStockInDTO StockIn()
        {
            return new StoreStockInDTO { ItemId = 5, Quantity = 10, SourceType = StoreLimits.SourcePurchase, Reference = "PO-1", Notes = "Delivery", IdempotencyKey = "6f1c2b0e-0a52-4c0b-9d7e-1f9b3d3a7c11" };
        }

        /// <summary>A valid Stock In passes, and one with only the required fields passes.</summary>
        [Fact]
        public void StockIn_ValidForm_Passes()
        {
            var validator = new StoreStockInDTOValidator();

            Assert.True(validator.Validate(StockIn()).IsValid);
            Assert.True(validator.Validate(new StoreStockInDTO { ItemId = 5, Quantity = 1, SourceType = StoreLimits.SourceDonation }).IsValid);
        }

        /// <summary>The item must be positive, and the reference, the notes and the key are checked.</summary>
        [Fact]
        public void StockIn_SharedRules_AreChecked()
        {
            var validator = new StoreStockInDTOValidator();
            var form = StockIn();

            form.ItemId = 0;
            Assert.Equal([ParishMessages.StoreItemInvalid], Messages(validator.Validate(form)));
            form = StockIn();
            form.Reference = new string('r', StoreLimits.StockReferenceMaxLength + 1);
            Assert.Equal([ParishMessages.StoreReferenceTooLong], Messages(validator.Validate(form)));
            form = StockIn();
            form.Notes = new string('n', StoreLimits.StockNotesMaxLength + 1);
            Assert.Equal([ParishMessages.StoreStockNotesTooLong], Messages(validator.Validate(form)));
        }

        /// <summary>The submission key is 1 to 64 letters, digits, hyphens and underscores.</summary>
        /// <param name="key">The key.</param>
        /// <param name="valid">Whether it is accepted.</param>
        [Theory]
        [InlineData("a", true)]
        [InlineData("6f1c2b0e-0a52-4c0b-9d7e-1f9b3d3a7c11", true)]
        [InlineData("key_1-2", true)]
        [InlineData("", false)]
        [InlineData("has space", false)]
        [InlineData("semi;colon", false)]
        [InlineData("quote'", false)]
        public void SubmissionKey_Characters(string key, bool valid)
        {
            var form = StockIn();
            form.IdempotencyKey = key;

            var result = new StoreStockInDTOValidator().Validate(form);

            Assert.Equal(valid, result.IsValid);
            Assert.Equal(valid, !Messages(result).Contains(ParishMessages.StoreIdempotencyKeyInvalid));
        }

        /// <summary>A key of 65 characters is refused and one of 64 passes.</summary>
        [Fact]
        public void SubmissionKey_Length()
        {
            var validator = new StoreStockInDTOValidator();
            var form = StockIn();

            form.IdempotencyKey = new string('k', StoreLimits.IdempotencyKeyMaxLength);
            Assert.True(validator.Validate(form).IsValid);
            form.IdempotencyKey = new string('k', StoreLimits.IdempotencyKeyMaxLength + 1);
            Assert.Equal([ParishMessages.StoreIdempotencyKeyInvalid], Messages(validator.Validate(form)));
            form.IdempotencyKey = null;
            Assert.True(validator.Validate(form).IsValid);
        }

        /// <summary>A Stock In quantity is 1 to 99,999 and the source is 1 or 2.</summary>
        [Fact]
        public void StockIn_QuantityAndSource()
        {
            var validator = new StoreStockInDTOValidator();
            var form = StockIn();

            foreach (int quantity in new[] { 0, -1, 100000 })
            {
                form.Quantity = quantity;
                Assert.Equal([ParishMessages.StoreStockQuantityInvalid], Messages(validator.Validate(form)));
            }

            form.Quantity = StoreLimits.QuantityMax;
            Assert.True(validator.Validate(form).IsValid);
            foreach (byte source in new byte[] { 0, 3, 9 })
            {
                form.SourceType = source;
                Assert.Equal([ParishMessages.StoreSourceInvalid], Messages(validator.Validate(form)));
            }
        }

        /// <summary>A Stock Out quantity is 1 to 99,999 and the reason code is 1 to 4.</summary>
        [Fact]
        public void StockOut_QuantityAndReason()
        {
            var validator = new StoreStockOutDTOValidator();

            foreach (byte reason in new[] { StoreLimits.ReasonDamage, StoreLimits.ReasonLoss, StoreLimits.ReasonInternalUse, StoreLimits.ReasonFreeDistribution })
            {
                Assert.True(validator.Validate(new StoreStockOutDTO { ItemId = 5, Quantity = 2, ReasonCode = reason }).IsValid);
            }

            Assert.Equal([ParishMessages.StoreReasonCodeInvalid], Messages(validator.Validate(new StoreStockOutDTO { ItemId = 5, Quantity = 2, ReasonCode = 0 })));
            Assert.Equal([ParishMessages.StoreReasonCodeInvalid], Messages(validator.Validate(new StoreStockOutDTO { ItemId = 5, Quantity = 2, ReasonCode = 5 })));
            Assert.Equal([ParishMessages.StoreStockQuantityInvalid], Messages(validator.Validate(new StoreStockOutDTO { ItemId = 5, Quantity = 0, ReasonCode = 1 })));
            Assert.Equal([ParishMessages.StoreItemInvalid], Messages(validator.Validate(new StoreStockOutDTO { ItemId = 0, Quantity = 1, ReasonCode = 1 })));
        }

        /// <summary>An adjustment needs a counted quantity 0 to 99,999 and a reason within its column.</summary>
        [Fact]
        public void Adjustment_CountAndReason()
        {
            var validator = new StoreAdjustmentDTOValidator();

            Assert.True(validator.Validate(new StoreAdjustmentDTO { ItemId = 5, CountedQuantity = 0, Reason = "Annual count" }).IsValid);
            Assert.True(validator.Validate(new StoreAdjustmentDTO { ItemId = 5, CountedQuantity = StoreLimits.QuantityMax, Reason = "Annual count" }).IsValid);
            Assert.Equal([ParishMessages.StoreCountedQuantityInvalid], Messages(validator.Validate(new StoreAdjustmentDTO { ItemId = 5, CountedQuantity = -1, Reason = "x" })));
            Assert.Equal([ParishMessages.StoreCountedQuantityInvalid], Messages(validator.Validate(new StoreAdjustmentDTO { ItemId = 5, CountedQuantity = 100000, Reason = "x" })));
            Assert.Equal([ParishMessages.StoreReasonRequired], Messages(validator.Validate(new StoreAdjustmentDTO { ItemId = 5, CountedQuantity = 1 })));
            Assert.Equal([ParishMessages.StoreReasonRequired], Messages(validator.Validate(new StoreAdjustmentDTO { ItemId = 5, CountedQuantity = 1, Reason = "   " })));
            Assert.Equal([ParishMessages.StoreStockReasonTooLong], Messages(validator.Validate(new StoreAdjustmentDTO { ItemId = 5, CountedQuantity = 1, Reason = new string('r', StoreLimits.StockReasonMaxLength + 1) })));
        }

        /// <summary>A bulk adjustment needs one to 200 different positive items, counts in range and a reason for every row or the batch.</summary>
        [Fact]
        public void Bulk_Rules()
        {
            var validator = new StoreBulkAdjustmentDTOValidator();
            var rows = Enumerable.Range(1, StoreLimits.AdjustmentRowsMax).Select(id => new StoreAdjustmentRowDTO { ItemId = id, CountedQuantity = 1 }).ToList();

            Assert.True(validator.Validate(new StoreBulkAdjustmentDTO { Rows = rows, Reason = "Quarterly count" }).IsValid);
            Assert.True(validator.Validate(new StoreBulkAdjustmentDTO { Rows = rows, Reason = "x", IdempotencyKey = new string('k', StoreLimits.BulkIdempotencyKeyMaxLength) }).IsValid);
            Assert.Equal([ParishMessages.StoreIdempotencyKeyInvalid], Messages(validator.Validate(new StoreBulkAdjustmentDTO { Rows = rows, Reason = "x", IdempotencyKey = new string('k', StoreLimits.BulkIdempotencyKeyMaxLength + 1) })));
            Assert.Equal([ParishMessages.StoreAdjustmentRowsInvalid], Messages(validator.Validate(new StoreBulkAdjustmentDTO { Reason = "x" })));
            rows.Add(new StoreAdjustmentRowDTO { ItemId = 999, CountedQuantity = 1 });
            Assert.Equal([ParishMessages.StoreAdjustmentRowsInvalid], Messages(validator.Validate(new StoreBulkAdjustmentDTO { Rows = rows, Reason = "x" })));
            Assert.Equal(
                [ParishMessages.StoreAdjustmentRowsInvalid],
                Messages(validator.Validate(new StoreBulkAdjustmentDTO { Reason = "x", Rows = [new StoreAdjustmentRowDTO { ItemId = 5 }, new StoreAdjustmentRowDTO { ItemId = 5 }] })));
            Assert.Contains(ParishMessages.StoreItemInvalid, Messages(validator.Validate(new StoreBulkAdjustmentDTO { Reason = "x", Rows = [new StoreAdjustmentRowDTO { ItemId = 0, CountedQuantity = 1 }] })));
            Assert.Contains(ParishMessages.StoreCountedQuantityInvalid, Messages(validator.Validate(new StoreBulkAdjustmentDTO { Reason = "x", Rows = [new StoreAdjustmentRowDTO { ItemId = 5, CountedQuantity = -1 }] })));
            Assert.Contains(ParishMessages.StoreCountedQuantityInvalid, Messages(validator.Validate(new StoreBulkAdjustmentDTO { Reason = "x", Rows = [new StoreAdjustmentRowDTO { ItemId = 5, CountedQuantity = 100000 }] })));
        }

        /// <summary>The Stock In grid takes one to 200 different items with a quantity of 1 to 99,999, a source of 1 or 2 and a valid key.</summary>
        [Fact]
        public void BulkStockIn_Rules()
        {
            var validator = new StoreBulkStockInDTOValidator();
            var rows = Enumerable.Range(1, StoreLimits.AdjustmentRowsMax).Select(id => new StoreStockInRowDTO { ItemId = id, Quantity = 1 }).ToList();

            Assert.True(validator.Validate(new StoreBulkStockInDTO { Rows = rows, SourceType = StoreLimits.SourcePurchase }).IsValid);
            Assert.True(validator.Validate(new StoreBulkStockInDTO { Rows = rows, SourceType = StoreLimits.SourceDonation, IdempotencyKey = new string('k', StoreLimits.BulkIdempotencyKeyMaxLength) }).IsValid);
            Assert.Equal([ParishMessages.StoreAdjustmentRowsInvalid], Messages(validator.Validate(new StoreBulkStockInDTO { SourceType = StoreLimits.SourcePurchase })));
            Assert.Equal(
                [ParishMessages.StoreAdjustmentRowsInvalid],
                Messages(validator.Validate(new StoreBulkStockInDTO { SourceType = StoreLimits.SourcePurchase, Rows = [new StoreStockInRowDTO { ItemId = 5, Quantity = 1 }, new StoreStockInRowDTO { ItemId = 5, Quantity = 2 }] })));
            Assert.Contains(ParishMessages.StoreStockQuantityInvalid, Messages(validator.Validate(new StoreBulkStockInDTO { SourceType = StoreLimits.SourcePurchase, Rows = [new StoreStockInRowDTO { ItemId = 5, Quantity = 0 }] })));
            Assert.Contains(ParishMessages.StoreStockQuantityInvalid, Messages(validator.Validate(new StoreBulkStockInDTO { SourceType = StoreLimits.SourcePurchase, Rows = [new StoreStockInRowDTO { ItemId = 5, Quantity = 100000 }] })));
            Assert.Contains(ParishMessages.StoreItemInvalid, Messages(validator.Validate(new StoreBulkStockInDTO { SourceType = StoreLimits.SourcePurchase, Rows = [new StoreStockInRowDTO { ItemId = 0, Quantity = 1 }] })));
            Assert.Contains(ParishMessages.StoreSourceInvalid, Messages(validator.Validate(new StoreBulkStockInDTO { SourceType = 3, Rows = [new StoreStockInRowDTO { ItemId = 5, Quantity = 1 }] })));
            Assert.Contains(ParishMessages.StoreIdempotencyKeyInvalid, Messages(validator.Validate(new StoreBulkStockInDTO { SourceType = StoreLimits.SourcePurchase, IdempotencyKey = "bad key", Rows = [new StoreStockInRowDTO { ItemId = 5, Quantity = 1 }] })));
        }

        /// <summary>Every row needs a reason of its own or the reason of the batch.</summary>
        [Fact]
        public void Bulk_EveryRowNeedsAReason()
        {
            var validator = new StoreBulkAdjustmentDTOValidator();

            Assert.Equal([ParishMessages.StoreReasonRequired], Messages(validator.Validate(new StoreBulkAdjustmentDTO { Rows = [new StoreAdjustmentRowDTO { ItemId = 5, CountedQuantity = 1 }] })));
            Assert.True(validator.Validate(new StoreBulkAdjustmentDTO { Rows = [new StoreAdjustmentRowDTO { ItemId = 5, CountedQuantity = 1, Reason = "Shelf count" }] }).IsValid);
            Assert.True(validator.Validate(new StoreBulkAdjustmentDTO { Reason = "Quarterly count", Rows = [new StoreAdjustmentRowDTO { ItemId = 5, CountedQuantity = 1 }] }).IsValid);
            Assert.Equal(
                [ParishMessages.StoreReasonRequired],
                Messages(validator.Validate(new StoreBulkAdjustmentDTO { Rows = [new StoreAdjustmentRowDTO { ItemId = 5, CountedQuantity = 1, Reason = "Shelf count" }, new StoreAdjustmentRowDTO { ItemId = 6, CountedQuantity = 2 }] })));
            Assert.Contains(ParishMessages.StoreStockReasonTooLong, Messages(validator.Validate(new StoreBulkAdjustmentDTO { Reason = new string('r', StoreLimits.StockReasonMaxLength + 1), Rows = [new StoreAdjustmentRowDTO { ItemId = 5 }] })));
            Assert.Contains(ParishMessages.StoreIdempotencyKeyInvalid, Messages(validator.Validate(new StoreBulkAdjustmentDTO { Reason = "x", IdempotencyKey = "bad key", Rows = [new StoreAdjustmentRowDTO { ItemId = 5 }] })));
        }

        /// <summary>A reversal needs a positive movement and a reason within its column.</summary>
        [Fact]
        public void Reversal_Rules()
        {
            var validator = new StoreReversalDTOValidator();

            Assert.True(validator.Validate(new StoreReversalDTO { MovementId = 9, Reason = "Entered by mistake", IdempotencyKey = "k-1" }).IsValid);
            Assert.Equal([ParishMessages.StoreMovementInvalid], Messages(validator.Validate(new StoreReversalDTO { MovementId = 0, Reason = "x" })));
            Assert.Equal([ParishMessages.StoreReasonRequired], Messages(validator.Validate(new StoreReversalDTO { MovementId = 9 })));
            Assert.Equal([ParishMessages.StoreStockReasonTooLong], Messages(validator.Validate(new StoreReversalDTO { MovementId = 9, Reason = new string('r', StoreLimits.StockReasonMaxLength + 1) })));
            Assert.Equal([ParishMessages.StoreIdempotencyKeyInvalid], Messages(validator.Validate(new StoreReversalDTO { MovementId = 9, Reason = "x", IdempotencyKey = "bad key" })));
        }

        /// <summary>The stock balance accepts its sort keys and refuses any other; the filters are checked.</summary>
        [Fact]
        public void Balance_SortAndFilters()
        {
            var validator = new StoreStockBalanceQueryDTOValidator();

            foreach (string sortBy in new[] { StoreLimits.SortByName, StoreLimits.SortByCode, StoreLimits.SortByCategory, StoreLimits.SortByQuantity })
            {
                Assert.True(validator.Validate(new StoreStockBalanceQueryDTO { SortBy = sortBy }).IsValid);
            }

            Assert.Contains(ValidationMessages.SortByInvalid, Messages(validator.Validate(new StoreStockBalanceQueryDTO { SortBy = "price" })));
            Assert.Contains(ParishMessages.StoreCategoryInvalid, Messages(validator.Validate(new StoreStockBalanceQueryDTO { CategoryId = 0 })));
            Assert.Contains(ParishMessages.StoreAvailabilityInvalid, Messages(validator.Validate(new StoreStockBalanceQueryDTO { AvailabilityId = 4 })));
            Assert.True(validator.Validate(new StoreStockBalanceQueryDTO { CategoryId = 3, AvailabilityId = 2 }).IsValid);
            Assert.False(validator.Validate(new StoreStockBalanceQueryDTO { PageSize = Constant.Paging.MaxPageSize + 1 }).IsValid);
        }

        /// <summary>The low stock list accepts name and quantity and refuses any other sort.</summary>
        [Fact]
        public void LowStock_SortAndCategory()
        {
            var validator = new StoreLowStockQueryDTOValidator();

            Assert.True(validator.Validate(new StoreLowStockQueryDTO { SortBy = StoreLimits.SortByName, CategoryId = 3 }).IsValid);
            Assert.True(validator.Validate(new StoreLowStockQueryDTO { SortBy = StoreLimits.SortByQuantity }).IsValid);
            Assert.Contains(ValidationMessages.SortByInvalid, Messages(validator.Validate(new StoreLowStockQueryDTO { SortBy = StoreLimits.SortByCode })));
            Assert.Contains(ParishMessages.StoreCategoryInvalid, Messages(validator.Validate(new StoreLowStockQueryDTO { CategoryId = -2 })));
        }

        /// <summary>The history accepts its sort keys, checks the filters and refuses a day range that ends before it starts.</summary>
        [Fact]
        public void Movements_SortFiltersAndDays()
        {
            var validator = new StoreStockMovementQueryDTOValidator();

            foreach (string sortBy in new[] { StoreLimits.SortByDate, StoreLimits.SortByItem, StoreLimits.SortByType, StoreLimits.SortByQuantity })
            {
                Assert.True(validator.Validate(new StoreStockMovementQueryDTO { SortBy = sortBy }).IsValid);
            }

            Assert.Contains(ValidationMessages.SortByInvalid, Messages(validator.Validate(new StoreStockMovementQueryDTO { SortBy = "reason" })));
            Assert.Contains(ParishMessages.StoreItemInvalid, Messages(validator.Validate(new StoreStockMovementQueryDTO { ItemId = 0 })));
            Assert.Contains(ParishMessages.StoreCategoryInvalid, Messages(validator.Validate(new StoreStockMovementQueryDTO { CategoryId = 0 })));
            Assert.Contains(ParishMessages.StoreMovementTypeInvalid, Messages(validator.Validate(new StoreStockMovementQueryDTO { MovementType = 0 })));
            Assert.Contains(ParishMessages.StoreMovementTypeInvalid, Messages(validator.Validate(new StoreStockMovementQueryDTO { MovementType = 6 })));
            Assert.True(validator.Validate(new StoreStockMovementQueryDTO { MovementType = StoreLimits.MovementReversal, ItemId = 5, CategoryId = 3 }).IsValid);
            Assert.True(validator.Validate(new StoreStockMovementQueryDTO { DateFrom = new DateTime(2026, 11, 1), DateTo = new DateTime(2026, 11, 1) }).IsValid);
            Assert.Contains(ParishMessages.StoreDateRangeInvalid, Messages(validator.Validate(new StoreStockMovementQueryDTO { DateFrom = new DateTime(2026, 11, 2), DateTo = new DateTime(2026, 11, 1) })));
        }

        /// <summary>The movement report accepts name, code and closing, checks the filters and the period.</summary>
        [Fact]
        public void Report_SortFiltersAndPeriod()
        {
            var validator = new StoreMovementReportQueryDTOValidator();

            foreach (string sortBy in new[] { StoreLimits.SortByName, StoreLimits.SortByCode, StoreLimits.SortByClosing })
            {
                Assert.True(validator.Validate(new StoreMovementReportQueryDTO { SortBy = sortBy }).IsValid);
            }

            Assert.Contains(ValidationMessages.SortByInvalid, Messages(validator.Validate(new StoreMovementReportQueryDTO { SortBy = "date" })));
            Assert.Contains(ParishMessages.StoreItemInvalid, Messages(validator.Validate(new StoreMovementReportQueryDTO { ItemId = -1 })));
            Assert.Contains(ParishMessages.StoreCategoryInvalid, Messages(validator.Validate(new StoreMovementReportQueryDTO { CategoryId = -1 })));
            Assert.Contains(ParishMessages.StoreDateRangeInvalid, Messages(validator.Validate(new StoreMovementReportQueryDTO { DateFrom = new DateTime(2026, 12, 1), DateTo = new DateTime(2026, 11, 1) })));
            Assert.True(validator.Validate(new StoreMovementReportQueryDTO()).IsValid);
        }

        /// <summary>The item options query checks the search length and the positive ids.</summary>
        [Fact]
        public void ItemOptions_Rules()
        {
            var validator = new StoreStockItemOptionsQueryDTOValidator();

            Assert.True(validator.Validate(new StoreStockItemOptionsQueryDTO { Search = "ro", CategoryId = 3, ItemId = 5 }).IsValid);
            Assert.Contains(ValidationMessages.SearchTooLong, Messages(validator.Validate(new StoreStockItemOptionsQueryDTO { Search = new string('s', Constant.Paging.MaxSearchLength + 1) })));
            Assert.Contains(ParishMessages.StoreCategoryInvalid, Messages(validator.Validate(new StoreStockItemOptionsQueryDTO { CategoryId = 0 })));
            Assert.Contains(ParishMessages.StoreItemInvalid, Messages(validator.Validate(new StoreStockItemOptionsQueryDTO { ItemId = 0 })));
        }
    }
}
