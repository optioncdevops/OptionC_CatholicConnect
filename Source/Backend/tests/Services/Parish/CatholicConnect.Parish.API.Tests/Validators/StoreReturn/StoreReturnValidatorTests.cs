namespace CatholicConnect.Parish.API.Tests.Validators.StoreReturn
{
    /// <summary>
    /// Tests for the return validators of the Virtual Store: the required submission key, the sale, the required reason within its column, the refund method of 1 to 4, one to 100
    /// different sale lines with a quantity of 1 to 99,999, the returns list query (paging, sort whitelist, sale and day range) and the return lookup. Every message is the catalog text.
    /// </summary>
    public class StoreReturnValidatorTests
    {
        /// <summary>The messages of the errors of a validation.</summary>
        /// <param name="result">The result.</param>
        /// <returns>The messages.</returns>
        private static string[] Messages(FluentValidation.Results.ValidationResult result)
        {
            return [.. result.Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>A valid return.</summary>
        /// <returns>The form.</returns>
        private static StoreReturnDTO Form()
        {
            return new StoreReturnDTO
            {
                SaleId = 4,
                Reason = "Wrong item",
                RefundMethod = StoreLimits.PaymentMethodCard,
                IdempotencyKey = "6f1c2b0e-0a52-4c0b-9d7e-1f9b3d3a7c11",
                Lines = [new StoreReturnLineDTO { SaleLineId = 2, Quantity = 1, Restock = true }]
            };
        }

        /// <summary>A valid return passes, with notes and a damaged line.</summary>
        [Fact]
        public void Return_Valid_Passes()
        {
            var form = Form();
            form.Notes = "Damaged";
            form.Lines = [new StoreReturnLineDTO { SaleLineId = 2, Quantity = 1, Restock = false }, new StoreReturnLineDTO { SaleLineId = 3, Quantity = 4, Restock = true }];

            Assert.True(new StoreReturnDTOValidator().Validate(form).IsValid);
        }

        /// <summary>The key is required, the sale positive, the reason required and within its column, the method 1 to 4.</summary>
        [Fact]
        public void Return_HeaderFields_AreChecked()
        {
            var validator = new StoreReturnDTOValidator();
            var form = Form();

            form.IdempotencyKey = null;
            Assert.Equal([ParishMessages.StoreIdempotencyKeyInvalid], Messages(validator.Validate(form)));
            form = Form();
            form.SaleId = 0;
            Assert.Equal([ParishMessages.StoreSaleInvalid], Messages(validator.Validate(form)));
            form = Form();
            form.Reason = " ";
            Assert.Equal([ParishMessages.StoreReasonRequired], Messages(validator.Validate(form)));
            form = Form();
            form.Reason = new string('r', StoreLimits.ReturnReasonMaxLength + 1);
            Assert.Equal([ParishMessages.StoreReturnReasonTooLong], Messages(validator.Validate(form)));
            form = Form();
            form.RefundMethod = StoreLimits.PaymentMethodCash;
            Assert.Equal([ParishMessages.StoreMethodInvalid], Messages(validator.Validate(form)));
            form = Form();
            form.RefundMethod = 0;
            Assert.Equal([ParishMessages.StoreMethodInvalid], Messages(validator.Validate(form)));
            form = Form();
            form.Notes = new string('n', StoreLimits.SaleNotesMaxLength + 1);
            Assert.Equal([ParishMessages.StoreSaleNotesTooLong], Messages(validator.Validate(form)));
        }

        /// <summary>A return needs one to 100 different sale lines with a quantity of 1 to 99,999.</summary>
        [Fact]
        public void Return_Lines_AreChecked()
        {
            var validator = new StoreReturnDTOValidator();
            var form = Form();

            form.Lines = [];
            Assert.Equal([ParishMessages.StoreReturnLinesInvalid], Messages(validator.Validate(form)));
            form.Lines = [new StoreReturnLineDTO { SaleLineId = 2, Quantity = 1 }, new StoreReturnLineDTO { SaleLineId = 2, Quantity = 1 }];
            Assert.Equal([ParishMessages.StoreReturnLinesInvalid], Messages(validator.Validate(form)));
            form.Lines = [.. Enumerable.Range(1, StoreLimits.SaleLinesMax + 1).Select(line => new StoreReturnLineDTO { SaleLineId = line, Quantity = 1 })];
            Assert.Equal([ParishMessages.StoreReturnLinesInvalid], Messages(validator.Validate(form)));
            form.Lines = [new StoreReturnLineDTO { SaleLineId = 0, Quantity = 1 }];
            Assert.Equal([ParishMessages.StoreReturnLinesInvalid], Messages(validator.Validate(form)));
            form.Lines = [new StoreReturnLineDTO { SaleLineId = 2, Quantity = 0 }];
            Assert.Equal([ParishMessages.StoreReturnLinesInvalid], Messages(validator.Validate(form)));
            form.Lines = [new StoreReturnLineDTO { SaleLineId = 2, Quantity = StoreLimits.QuantityMax + 1 }];
            Assert.Equal([ParishMessages.StoreReturnLinesInvalid], Messages(validator.Validate(form)));
        }

        /// <summary>The returns list query checks the paging, the sort whitelist, the sale and the day range, and the lookup a positive return.</summary>
        [Fact]
        public void QueryAndLookup_AreChecked()
        {
            var validator = new StoreReturnQueryDTOValidator();

            Assert.True(validator.Validate(new StoreReturnQueryDTO()).IsValid);
            Assert.True(validator.Validate(new StoreReturnQueryDTO { SortBy = StoreLimits.SortByAmount, SaleId = 4 }).IsValid);
            Assert.Equal([ValidationMessages.SortByInvalid], Messages(validator.Validate(new StoreReturnQueryDTO { SortBy = "secret" })));
            Assert.Equal([ParishMessages.StoreSaleInvalid], Messages(validator.Validate(new StoreReturnQueryDTO { SaleId = 0 })));
            Assert.Equal([ParishMessages.StoreDateRangeInvalid], Messages(validator.Validate(new StoreReturnQueryDTO { DateFrom = new DateTime(2026, 11, 2), DateTo = new DateTime(2026, 11, 1) })));
            Assert.False(validator.Validate(new StoreReturnQueryDTO { PageSize = 0 }).IsValid);

            Assert.True(new StoreReturnIdDTOValidator().Validate(new StoreReturnIdDTO { ReturnId = 9 }).IsValid);
            Assert.Equal([ParishMessages.StoreReturnInvalid], Messages(new StoreReturnIdDTOValidator().Validate(new StoreReturnIdDTO())));
        }
    }
}
