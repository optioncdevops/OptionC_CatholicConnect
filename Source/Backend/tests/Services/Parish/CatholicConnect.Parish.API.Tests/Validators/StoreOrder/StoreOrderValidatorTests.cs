namespace CatholicConnect.Parish.API.Tests.Validators.StoreOrder
{
    /// <summary>
    /// Tests for the order queue validators of the Virtual Store: the order identifier, the queue query (paging, the sort whitelist, the status, member and expiring filters and the day
    /// range), the status change (Confirmed, Packed or Ready For Pickup, the note), the completion (the submission key, the payments), the cancellation (a required reason) and the
    /// extension of a hold (1 to 720 hours). Every message is the catalog text.
    /// </summary>
    public class StoreOrderValidatorTests
    {
        /// <summary>The messages of the errors of a validation.</summary>
        /// <param name="result">The result.</param>
        /// <returns>The messages.</returns>
        private static string[] Messages(FluentValidation.Results.ValidationResult result)
        {
            return [.. result.Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>A valid completion: one cash payment.</summary>
        /// <returns>The form.</returns>
        private static StoreOrderCompleteDTO Complete()
        {
            return new StoreOrderCompleteDTO { OrderId = 7, IdempotencyKey = "6f1c2b0e-0a52-4c0b-9d7e-1f9b3d3a7c11", Payments = [new StoreSalePaymentDTO { Method = StoreLimits.PaymentMethodCash, Amount = 20m }] };
        }

        /// <summary>The order identifier must be above 0.</summary>
        /// <param name="orderId">The identifier.</param>
        [Theory]
        [InlineData(0L)]
        [InlineData(-3L)]
        public void OrderId_NotPositive_IsRefused(long orderId)
        {
            Assert.Equal([ParishMessages.StoreOrderInvalid], Messages(new StoreOrderIdDTOValidator().Validate(new StoreOrderIdDTO { OrderId = orderId })));
            Assert.True(new StoreOrderIdDTOValidator().Validate(new StoreOrderIdDTO { OrderId = 1 }).IsValid);
        }

        /// <summary>A query with every filter and a known sort passes.</summary>
        [Fact]
        public void Query_ValidFilters_Pass()
        {
            var query = new StoreOrderQueryDTO { SortBy = StoreLimits.SortByExpires, OrderStatus = StoreLimits.OrderStatusReady, MemberId = 3, ExpiringHours = 24, DateFrom = new DateTime(2026, 11, 1), DateTo = new DateTime(2026, 11, 30) };

            Assert.True(new StoreOrderQueryDTOValidator().Validate(query).IsValid);
            Assert.True(new StoreOrderQueryDTOValidator().Validate(new StoreOrderQueryDTO()).IsValid);
        }

        /// <summary>The sort must be one of the whitelist, the filters must be in range and the day range must be in order.</summary>
        [Fact]
        public void Query_BadValues_AreRefused()
        {
            var validator = new StoreOrderQueryDTOValidator();

            Assert.Equal([ValidationMessages.SortByInvalid], Messages(validator.Validate(new StoreOrderQueryDTO { SortBy = "member" })));
            Assert.Equal([ParishMessages.StoreOrderStatusInvalid], Messages(validator.Validate(new StoreOrderQueryDTO { OrderStatus = 0 })));
            Assert.Equal([ParishMessages.StoreOrderStatusInvalid], Messages(validator.Validate(new StoreOrderQueryDTO { OrderStatus = 13 })));
            Assert.Equal([ParishMessages.StoreMemberInvalid], Messages(validator.Validate(new StoreOrderQueryDTO { MemberId = 0 })));
            Assert.Equal([ParishMessages.StoreExpiringHoursInvalid], Messages(validator.Validate(new StoreOrderQueryDTO { ExpiringHours = 0 })));
            Assert.Equal([ParishMessages.StoreExpiringHoursInvalid], Messages(validator.Validate(new StoreOrderQueryDTO { ExpiringHours = StoreLimits.ExpiringHoursMax + 1 })));
            Assert.Equal([ParishMessages.StoreDateRangeInvalid], Messages(validator.Validate(new StoreOrderQueryDTO { DateFrom = new DateTime(2026, 11, 30), DateTo = new DateTime(2026, 11, 1) })));
        }

        /// <summary>The status change accepts Confirmed, Packed and Ready For Pickup only, and a note within its column.</summary>
        /// <param name="toStatus">The status.</param>
        /// <param name="valid">Whether the form is valid.</param>
        [Theory]
        [InlineData((byte)1, false)]
        [InlineData((byte)2, true)]
        [InlineData((byte)3, true)]
        [InlineData((byte)4, true)]
        [InlineData((byte)5, false)]
        [InlineData((byte)6, false)]
        public void Status_OnlyTheForwardStepsAreAccepted(byte toStatus, bool valid)
        {
            var validator = new StoreOrderStatusDTOValidator();
            var result = validator.Validate(new StoreOrderStatusDTO { OrderId = 7, ToStatus = toStatus });

            Assert.Equal(valid, result.IsValid);
            if (!valid)
            {
                Assert.Equal([ParishMessages.StoreOrderToStatusInvalid], Messages(result));
            }

            Assert.Equal([ParishMessages.StoreOrderNoteTooLong], Messages(validator.Validate(new StoreOrderStatusDTO { OrderId = 7, ToStatus = 2, Note = new string('n', StoreLimits.OrderReasonMaxLength + 1) })));
            Assert.Equal([ParishMessages.StoreOrderInvalid], Messages(validator.Validate(new StoreOrderStatusDTO { OrderId = 0, ToStatus = 2 })));
        }

        /// <summary>A valid completion passes, with no payment too (the procedure decides whether they cover the total); the notes stay within 250 characters (the column of the receipt note).</summary>
        [Fact]
        public void Complete_ValidForm_Passes()
        {
            var validator = new StoreOrderCompleteDTOValidator();
            var form = Complete();

            Assert.True(validator.Validate(form).IsValid);
            form.Payments = [];
            Assert.True(validator.Validate(form).IsValid);
            form.Notes = new string('n', StoreLimits.OrderReasonMaxLength);
            Assert.True(validator.Validate(form).IsValid);
            form.Notes = new string('n', StoreLimits.OrderReasonMaxLength + 1);
            Assert.Equal([ParishMessages.StoreOrderCompleteNotesTooLong], Messages(validator.Validate(form)));
        }

        /// <summary>The key is required and made of letters, digits, hyphens and underscores up to 64 characters.</summary>
        /// <param name="key">The key.</param>
        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("has space")]
        public void Complete_BadKey_IsRefused(string? key)
        {
            var form = Complete();
            form.IdempotencyKey = key;

            Assert.Equal([ParishMessages.StoreIdempotencyKeyInvalid], Messages(new StoreOrderCompleteDTOValidator().Validate(form)));

            form.IdempotencyKey = new string('k', StoreLimits.IdempotencyKeyMaxLength + 1);
            Assert.Equal([ParishMessages.StoreIdempotencyKeyInvalid], Messages(new StoreOrderCompleteDTOValidator().Validate(form)));
        }

        /// <summary>The order is required and each payment is checked: each method once, a method of 1 to 4, an amount above 0, a reference within its column.</summary>
        [Fact]
        public void Complete_OrderAndPayments_AreChecked()
        {
            var validator = new StoreOrderCompleteDTOValidator();
            var form = Complete();

            form.OrderId = 0;
            Assert.Equal([ParishMessages.StoreOrderInvalid], Messages(validator.Validate(form)));

            form = Complete();
            form.Payments = [new StoreSalePaymentDTO { Method = StoreLimits.PaymentMethodCash, Amount = 5m }, new StoreSalePaymentDTO { Method = StoreLimits.PaymentMethodCash, Amount = 5m }];
            Assert.Equal([ParishMessages.StorePaymentsInvalid], Messages(validator.Validate(form)));

            form = Complete();
            form.Payments = [new StoreSalePaymentDTO { Method = 9, Amount = 5m }];
            Assert.Equal([ParishMessages.StoreMethodInvalid], Messages(validator.Validate(form)));

            form = Complete();
            form.Payments = [new StoreSalePaymentDTO { Method = StoreLimits.PaymentMethodCash, Amount = 0m }];
            Assert.Equal([ParishMessages.StorePaymentAmountInvalid], Messages(validator.Validate(form)));

            form = Complete();
            form.Payments = [new StoreSalePaymentDTO { Method = StoreLimits.PaymentMethodCheck, Amount = 5m, Reference = new string('r', StoreLimits.PaymentReferenceMaxLength + 1) }];
            Assert.Equal([ParishMessages.StorePaymentReferenceTooLong], Messages(validator.Validate(form)));

            form = Complete();
            form.Payments = [.. Enumerable.Range(1, StoreLimits.SalePaymentsMax + 1).Select(method => new StoreSalePaymentDTO { Method = (byte)method, Amount = 1m })];
            Assert.Contains(ParishMessages.StorePaymentsInvalid, Messages(validator.Validate(form)));
        }

        /// <summary>The cancellation needs a reason within its column.</summary>
        [Fact]
        public void Cancel_ReasonIsRequired()
        {
            var validator = new StoreOrderCancelDTOValidator();

            Assert.True(validator.Validate(new StoreOrderCancelDTO { OrderId = 7, Reason = "Out Of Stock" }).IsValid);
            Assert.Equal([ParishMessages.StoreOrderReasonRequired], Messages(validator.Validate(new StoreOrderCancelDTO { OrderId = 7, Reason = "" })));
            Assert.Equal([ParishMessages.StoreOrderReasonTooLong], Messages(validator.Validate(new StoreOrderCancelDTO { OrderId = 7, Reason = new string('r', StoreLimits.OrderReasonMaxLength + 1) })));
            Assert.Equal([ParishMessages.StoreOrderInvalid], Messages(validator.Validate(new StoreOrderCancelDTO { OrderId = 0, Reason = "Out Of Stock" })));
        }

        /// <summary>The extension takes 1 to 720 hours.</summary>
        /// <param name="hours">The hours.</param>
        /// <param name="valid">Whether the form is valid.</param>
        [Theory]
        [InlineData(0, false)]
        [InlineData(1, true)]
        [InlineData(720, true)]
        [InlineData(721, false)]
        public void Extend_HoursAreInRange(int hours, bool valid)
        {
            var result = new StoreOrderExtendDTOValidator().Validate(new StoreOrderExtendDTO { OrderId = 7, Hours = hours });

            Assert.Equal(valid, result.IsValid);
            if (!valid)
            {
                Assert.Equal([ParishMessages.StoreOrderHoursInvalid], Messages(result));
            }
        }
    }
}
