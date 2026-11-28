namespace CatholicConnect.Parish.API.Tests.Validators.StoreSale
{
    /// <summary>
    /// Tests for the sales validators of the Virtual Store: the submission key (required, letters, digits, hyphens and underscores), the notes, the member, the customer name, the
    /// discount (a type of 1 or 2 with a value, a percent of at most 100), the lines (one to 100 different items, a quantity of 1 to 99,999), the payments (each method once, a method of
    /// 1 to 4, an amount above 0, a reference within its column), the sales history query (paging, the sort whitelist, the filters and the day range), the period, the item and member
    /// searches and the sale lookup. Every message is the catalog text.
    /// </summary>
    public class StoreSaleValidatorTests
    {
        /// <summary>The messages of the errors of a validation.</summary>
        /// <param name="result">The result.</param>
        /// <returns>The messages.</returns>
        private static string[] Messages(FluentValidation.Results.ValidationResult result)
        {
            return [.. result.Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>A valid sale: one line paid in cash.</summary>
        /// <returns>The form.</returns>
        private static StoreSaleDTO Sale()
        {
            return new StoreSaleDTO
            {
                IdempotencyKey = "6f1c2b0e-0a52-4c0b-9d7e-1f9b3d3a7c11",
                Lines = [new StoreSaleLineDTO { ItemId = 5, Quantity = 2 }],
                Payments = [new StoreSalePaymentDTO { Method = StoreLimits.PaymentMethodCash, Amount = 20m }]
            };
        }

        /// <summary>A valid sale passes, with a member, a discount and two payments.</summary>
        [Fact]
        public void Sale_ValidForm_Passes()
        {
            var validator = new StoreSaleDTOValidator();
            var form = Sale();
            form.MemberId = 3;
            form.CustomerName = "Walk In";
            form.Notes = "Gift";
            form.DiscountType = StoreLimits.DiscountPercent;
            form.DiscountValue = 10m;
            form.Payments = [new StoreSalePaymentDTO { Method = StoreLimits.PaymentMethodCash, Amount = 10m }, new StoreSalePaymentDTO { Method = StoreLimits.PaymentMethodCheck, Amount = 10m, Reference = "1042" }];

            Assert.True(validator.Validate(form).IsValid);
        }

        /// <summary>The key is required and made of letters, digits, hyphens and underscores up to 64 characters.</summary>
        /// <param name="key">The key.</param>
        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("has space")]
        [InlineData("semi;colon")]
        public void Sale_BadKey_IsRefused(string? key)
        {
            var form = Sale();
            form.IdempotencyKey = key;

            Assert.Equal([ParishMessages.StoreIdempotencyKeyInvalid], Messages(new StoreSaleDTOValidator().Validate(form)));

            form.IdempotencyKey = new string('k', StoreLimits.IdempotencyKeyMaxLength + 1);
            Assert.Equal([ParishMessages.StoreIdempotencyKeyInvalid], Messages(new StoreSaleDTOValidator().Validate(form)));
        }

        /// <summary>The member, the customer name and the notes are checked.</summary>
        [Fact]
        public void Sale_CustomerFields_AreChecked()
        {
            var validator = new StoreSaleDTOValidator();
            var form = Sale();

            form.MemberId = 0;
            Assert.Equal([ParishMessages.StoreMemberInvalid], Messages(validator.Validate(form)));
            form = Sale();
            form.CustomerName = new string('c', StoreLimits.CustomerNameMaxLength + 1);
            Assert.Equal([ParishMessages.StoreCustomerNameTooLong], Messages(validator.Validate(form)));
            form = Sale();
            form.Notes = new string('n', StoreLimits.SaleNotesMaxLength + 1);
            Assert.Equal([ParishMessages.StoreSaleNotesTooLong], Messages(validator.Validate(form)));
        }

        /// <summary>The discount needs its type and its value together, a known type and a value in range.</summary>
        [Fact]
        public void Sale_Discount_IsChecked()
        {
            var validator = new StoreSaleDTOValidator();
            var form = Sale();

            form.DiscountValue = 5m;
            Assert.Equal([ParishMessages.StoreDiscountTypeInvalid], Messages(validator.Validate(form)));
            form = Sale();
            form.DiscountType = StoreLimits.DiscountAmount;
            Assert.Equal([ParishMessages.StoreDiscountTypeInvalid], Messages(validator.Validate(form)));
            form = Sale();
            form.DiscountType = 3;
            form.DiscountValue = 5m;
            Assert.Equal([ParishMessages.StoreDiscountTypeInvalid], Messages(validator.Validate(form)));
            form = Sale();
            form.DiscountType = StoreLimits.DiscountPercent;
            form.DiscountValue = 100.01m;
            Assert.Equal([ParishMessages.StoreDiscountValueInvalid], Messages(validator.Validate(form)));
            form = Sale();
            form.DiscountType = StoreLimits.DiscountAmount;
            form.DiscountValue = -1m;
            Assert.Equal([ParishMessages.StoreDiscountValueInvalid], Messages(validator.Validate(form)));
            form = Sale();
            form.DiscountType = StoreLimits.DiscountAmount;
            form.DiscountValue = 250m;
            Assert.True(validator.Validate(form).IsValid);
        }

        /// <summary>A sale needs one to 100 different items, each with a positive item and a quantity of 1 to 99,999.</summary>
        [Fact]
        public void Sale_Lines_AreChecked()
        {
            var validator = new StoreSaleDTOValidator();
            var form = Sale();

            form.Lines = [];
            Assert.Equal([ParishMessages.StoreSaleLinesInvalid], Messages(validator.Validate(form)));
            form.Lines = [.. Enumerable.Range(1, StoreLimits.SaleLinesMax + 1).Select(item => new StoreSaleLineDTO { ItemId = item, Quantity = 1 })];
            Assert.Equal([ParishMessages.StoreSaleLinesInvalid], Messages(validator.Validate(form)));
            form.Lines = [new StoreSaleLineDTO { ItemId = 5, Quantity = 1 }, new StoreSaleLineDTO { ItemId = 5, Quantity = 2 }];
            Assert.Equal([ParishMessages.StoreSaleLinesInvalid], Messages(validator.Validate(form)));
            form.Lines = [new StoreSaleLineDTO { ItemId = 0, Quantity = 1 }];
            Assert.Equal([ParishMessages.StoreItemInvalid], Messages(validator.Validate(form)));
            form.Lines = [new StoreSaleLineDTO { ItemId = 5, Quantity = 0 }];
            Assert.Equal([ParishMessages.StoreStockQuantityInvalid], Messages(validator.Validate(form)));
            form.Lines = [new StoreSaleLineDTO { ItemId = 5, Quantity = StoreLimits.QuantityMax + 1 }];
            Assert.Equal([ParishMessages.StoreStockQuantityInvalid], Messages(validator.Validate(form)));
            form.Lines = [.. Enumerable.Range(1, StoreLimits.SaleLinesMax).Select(item => new StoreSaleLineDTO { ItemId = item, Quantity = StoreLimits.QuantityMax })];
            Assert.True(validator.Validate(form).IsValid);
        }

        /// <summary>Each payment method is used once, with a method of 1 to 4, an amount above 0 and a reference within its column.</summary>
        [Fact]
        public void Sale_Payments_AreChecked()
        {
            var validator = new StoreSaleDTOValidator();
            var form = Sale();

            form.Payments = [new StoreSalePaymentDTO { Method = 1, Amount = 5m }, new StoreSalePaymentDTO { Method = 1, Amount = 5m }];
            Assert.Equal([ParishMessages.StorePaymentsInvalid], Messages(validator.Validate(form)));
            form.Payments = [new StoreSalePaymentDTO { Method = 5, Amount = 5m }];
            Assert.Equal([ParishMessages.StoreMethodInvalid], Messages(validator.Validate(form)));
            form.Payments = [new StoreSalePaymentDTO { Method = 1, Amount = 0m }];
            Assert.Equal([ParishMessages.StorePaymentAmountInvalid], Messages(validator.Validate(form)));
            form.Payments = [new StoreSalePaymentDTO { Method = 1, Amount = StoreLimits.SaleAmountMax + 0.01m }];
            Assert.Equal([ParishMessages.StorePaymentAmountInvalid], Messages(validator.Validate(form)));
            form.Payments = [new StoreSalePaymentDTO { Method = 2, Amount = 5m, Reference = new string('r', StoreLimits.PaymentReferenceMaxLength + 1) }];
            Assert.Equal([ParishMessages.StorePaymentReferenceTooLong], Messages(validator.Validate(form)));
            form.Payments = [];
            Assert.True(validator.Validate(form).IsValid);
        }

        /// <summary>The sales history query checks the paging, the sort whitelist, the filters and the day range.</summary>
        [Fact]
        public void SaleQuery_IsChecked()
        {
            var validator = new StoreSaleQueryDTOValidator();

            Assert.True(validator.Validate(new StoreSaleQueryDTO()).IsValid);
            Assert.True(validator.Validate(new StoreSaleQueryDTO { SortBy = StoreLimits.SortByReceipt, PaymentMethod = 4, SaleStatus = 3, MemberId = 2, DateFrom = new DateTime(2026, 11, 1), DateTo = new DateTime(2026, 11, 1) }).IsValid);
            Assert.Equal([ValidationMessages.SortByInvalid], Messages(validator.Validate(new StoreSaleQueryDTO { SortBy = "secret" })));
            Assert.Equal([ParishMessages.StorePaymentMethodInvalid], Messages(validator.Validate(new StoreSaleQueryDTO { PaymentMethod = 0 })));
            Assert.Equal([ParishMessages.StoreSaleStatusInvalid], Messages(validator.Validate(new StoreSaleQueryDTO { SaleStatus = 4 })));
            Assert.Equal([ParishMessages.StoreMemberInvalid], Messages(validator.Validate(new StoreSaleQueryDTO { MemberId = 0 })));
            Assert.Equal([ParishMessages.StoreDateRangeInvalid], Messages(validator.Validate(new StoreSaleQueryDTO { DateFrom = new DateTime(2026, 11, 2), DateTo = new DateTime(2026, 11, 1) })));
            Assert.False(validator.Validate(new StoreSaleQueryDTO { PageNumber = 0 }).IsValid);
        }

        /// <summary>The period, the item search, the member search and the sale lookup are checked.</summary>
        [Fact]
        public void PeriodSearchesAndLookup_AreChecked()
        {
            Assert.True(new StoreSalesPeriodQueryDTOValidator().Validate(new StoreSalesPeriodQueryDTO()).IsValid);
            Assert.Equal([ParishMessages.StoreDateRangeInvalid], Messages(new StoreSalesPeriodQueryDTOValidator().Validate(new StoreSalesPeriodQueryDTO { DateFrom = new DateTime(2026, 11, 2), DateTo = new DateTime(2026, 11, 1) })));

            var items = new StoreSaleItemQueryDTOValidator();
            Assert.True(items.Validate(new StoreSaleItemQueryDTO { Search = "ro", CategoryId = 1 }).IsValid);
            Assert.Equal([ParishMessages.StoreCategoryInvalid], Messages(items.Validate(new StoreSaleItemQueryDTO { CategoryId = 0 })));
            Assert.Equal([ValidationMessages.SearchTooLong], Messages(items.Validate(new StoreSaleItemQueryDTO { Search = new string('s', Constant.Paging.MaxSearchLength + 1) })));
            Assert.Equal([ValidationMessages.SearchTooLong], Messages(new StoreSaleMemberQueryDTOValidator().Validate(new StoreSaleMemberQueryDTO { Search = new string('s', Constant.Paging.MaxSearchLength + 1) })));

            var lookup = new StoreSaleLookupDTOValidator();
            Assert.True(lookup.Validate(new StoreSaleLookupDTO { SaleId = 4 }).IsValid);
            Assert.True(lookup.Validate(new StoreSaleLookupDTO { ReceiptNumber = "R-000001" }).IsValid);
            Assert.Equal([ParishMessages.StoreSaleInvalid], Messages(lookup.Validate(new StoreSaleLookupDTO())));
            Assert.Equal([ParishMessages.StoreSaleInvalid], Messages(lookup.Validate(new StoreSaleLookupDTO { SaleId = 0 })));
            Assert.Equal([ParishMessages.StoreSaleInvalid], Messages(lookup.Validate(new StoreSaleLookupDTO { ReceiptNumber = new string('r', StoreLimits.ReceiptNumberMaxLength + 1) })));
        }
    }
}
