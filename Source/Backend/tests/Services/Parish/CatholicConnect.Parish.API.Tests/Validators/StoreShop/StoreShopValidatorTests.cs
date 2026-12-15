namespace CatholicConnect.Parish.API.Tests.Validators.StoreShop
{
    /// <summary>
    /// Tests for the member shopping validators of the Virtual Store: the cart line (a positive item, a quantity of 0 to 99,999), placing an order (the submission key, the note), the
    /// cancellation of an own order (a positive order, an optional reason) and the My Orders, My Receipts and My Returns queries (paging, the sort whitelists, the status filter).
    /// Every message is the catalog text.
    /// </summary>
    public class StoreShopValidatorTests
    {
        /// <summary>The messages of the errors of a validation.</summary>
        /// <param name="result">The result.</param>
        /// <returns>The messages.</returns>
        private static string[] Messages(FluentValidation.Results.ValidationResult result)
        {
            return [.. result.Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>The cart line needs a positive item and a quantity of 0 to 99,999 (0 removes the line).</summary>
        [Fact]
        public void CartLine_IsChecked()
        {
            var validator = new StoreCartLineDTOValidator();

            Assert.True(validator.Validate(new StoreCartLineDTO { ItemId = 5, Quantity = 0 }).IsValid);
            Assert.True(validator.Validate(new StoreCartLineDTO { ItemId = 5, Quantity = StoreLimits.QuantityMax }).IsValid);
            Assert.Equal([ParishMessages.StoreItemInvalid], Messages(validator.Validate(new StoreCartLineDTO { ItemId = 0, Quantity = 1 })));
            Assert.Equal([ParishMessages.StoreCartQuantityInvalid], Messages(validator.Validate(new StoreCartLineDTO { ItemId = 5, Quantity = -1 })));
            Assert.Equal([ParishMessages.StoreCartQuantityInvalid], Messages(validator.Validate(new StoreCartLineDTO { ItemId = 5, Quantity = StoreLimits.QuantityMax + 1 })));
        }

        /// <summary>Placing an order needs a key made of letters, digits, hyphens and underscores up to 64 characters, and a note within its column.</summary>
        [Fact]
        public void PlaceOrder_KeyAndNote_AreChecked()
        {
            var validator = new StoreOrderPlaceDTOValidator();

            Assert.True(validator.Validate(new StoreOrderPlaceDTO { IdempotencyKey = "6f1c2b0e-0a52", Notes = "After Mass" }).IsValid);
            Assert.Equal([ParishMessages.StoreIdempotencyKeyInvalid], Messages(validator.Validate(new StoreOrderPlaceDTO { IdempotencyKey = null })));
            Assert.Equal([ParishMessages.StoreIdempotencyKeyInvalid], Messages(validator.Validate(new StoreOrderPlaceDTO { IdempotencyKey = "has space" })));
            Assert.Equal([ParishMessages.StoreIdempotencyKeyInvalid], Messages(validator.Validate(new StoreOrderPlaceDTO { IdempotencyKey = new string('k', StoreLimits.IdempotencyKeyMaxLength + 1) })));
            Assert.Equal([ParishMessages.StoreSaleNotesTooLong], Messages(validator.Validate(new StoreOrderPlaceDTO { IdempotencyKey = "k1", Notes = new string('n', StoreLimits.SaleNotesMaxLength + 1) })));
        }

        /// <summary>The cancellation of an own order needs a positive order and an optional reason within its column.</summary>
        [Fact]
        public void CancelMyOrder_IsChecked()
        {
            var validator = new StoreMyOrderCancelDTOValidator();

            Assert.True(validator.Validate(new StoreMyOrderCancelDTO { OrderId = 7 }).IsValid);
            Assert.True(validator.Validate(new StoreMyOrderCancelDTO { OrderId = 7, Reason = "Changed My Mind" }).IsValid);
            Assert.Equal([ParishMessages.StoreOrderInvalid], Messages(validator.Validate(new StoreMyOrderCancelDTO { OrderId = 0 })));
            Assert.Equal([ParishMessages.StoreOrderReasonTooLong], Messages(validator.Validate(new StoreMyOrderCancelDTO { OrderId = 7, Reason = new string('r', StoreLimits.OrderReasonMaxLength + 1) })));
        }

        /// <summary>The My Orders query takes the sorts date, number and total and a status of 1 to 12 (12 is Awaiting Payment).</summary>
        [Fact]
        public void MyOrders_SortAndStatus_AreChecked()
        {
            var validator = new StoreMyOrderQueryDTOValidator();

            Assert.True(validator.Validate(new StoreMyOrderQueryDTO()).IsValid);
            foreach (string sort in new[] { StoreLimits.SortByDate, StoreLimits.SortByNumber, StoreLimits.SortByTotal })
            {
                Assert.True(validator.Validate(new StoreMyOrderQueryDTO { SortBy = sort, OrderStatus = StoreLimits.OrderStatusPacked }).IsValid);
            }

            Assert.Equal([ValidationMessages.SortByInvalid], Messages(validator.Validate(new StoreMyOrderQueryDTO { SortBy = StoreLimits.SortByExpires })));
            Assert.Equal([ParishMessages.StoreOrderStatusInvalid], Messages(validator.Validate(new StoreMyOrderQueryDTO { OrderStatus = 0 })));
            Assert.True(validator.Validate(new StoreMyOrderQueryDTO { OrderStatus = StoreLimits.OrderStatusAwaitingPayment }).IsValid);
            Assert.Equal([ParishMessages.StoreOrderStatusInvalid], Messages(validator.Validate(new StoreMyOrderQueryDTO { OrderStatus = 13 })));
        }

        /// <summary>The My Receipts query takes the sorts date, receipt and total.</summary>
        [Fact]
        public void MyReceipts_Sort_IsChecked()
        {
            var validator = new StoreMyReceiptQueryDTOValidator();

            Assert.True(validator.Validate(new StoreMyReceiptQueryDTO()).IsValid);
            foreach (string sort in new[] { StoreLimits.SortByDate, StoreLimits.SortByReceipt, StoreLimits.SortByTotal })
            {
                Assert.True(validator.Validate(new StoreMyReceiptQueryDTO { SortBy = sort }).IsValid);
            }

            Assert.Equal([ValidationMessages.SortByInvalid], Messages(validator.Validate(new StoreMyReceiptQueryDTO { SortBy = StoreLimits.SortByNumber })));
        }

        /// <summary>The My Returns query takes the sorts date, number and amount.</summary>
        [Fact]
        public void MyReturns_Sort_IsChecked()
        {
            var validator = new StoreMyReturnQueryDTOValidator();

            Assert.True(validator.Validate(new StoreMyReturnQueryDTO()).IsValid);
            foreach (string sort in new[] { StoreLimits.SortByDate, StoreLimits.SortByNumber, StoreLimits.SortByAmount })
            {
                Assert.True(validator.Validate(new StoreMyReturnQueryDTO { SortBy = sort }).IsValid);
            }

            Assert.Equal([ValidationMessages.SortByInvalid], Messages(validator.Validate(new StoreMyReturnQueryDTO { SortBy = StoreLimits.SortByReceipt })));
        }

        /// <summary>The shared paging rules apply to the three queries: a page size above the maximum is refused.</summary>
        [Fact]
        public void Queries_PagingRulesApply()
        {
            int tooBig = Constant.Paging.MaxPageSize + 1;

            Assert.NotEmpty(new StoreMyOrderQueryDTOValidator().Validate(new StoreMyOrderQueryDTO { PageSize = tooBig }).Errors);
            Assert.NotEmpty(new StoreMyReceiptQueryDTOValidator().Validate(new StoreMyReceiptQueryDTO { PageSize = tooBig }).Errors);
            Assert.NotEmpty(new StoreMyReturnQueryDTOValidator().Validate(new StoreMyReturnQueryDTO { PageSize = tooBig }).Errors);
        }

        /// <summary>The fulfilment type must be Pickup or Delivery; a pickup ignores the address, even an invalid one.</summary>
        [Fact]
        public void PlaceOrder_FulfilmentType_IsChecked()
        {
            var validator = new StoreOrderPlaceDTOValidator();

            Assert.True(validator.Validate(new StoreOrderPlaceDTO { IdempotencyKey = "k1", FulfilmentType = StoreLimits.FulfilmentPickup }).IsValid);
            Assert.True(validator.Validate(new StoreOrderPlaceDTO { IdempotencyKey = "k1", FulfilmentType = StoreLimits.FulfilmentPickup, Address = new StoreDeliveryAddressDTO() }).IsValid);
            Assert.Equal([ParishMessages.StoreFulfilmentInvalid], Messages(validator.Validate(new StoreOrderPlaceDTO { IdempotencyKey = "k1", FulfilmentType = 0 })));
            Assert.Equal([ParishMessages.StoreFulfilmentInvalid], Messages(validator.Validate(new StoreOrderPlaceDTO { IdempotencyKey = "k1", FulfilmentType = 3 })));
        }

        /// <summary>A delivery order needs an address, and the address is validated field by field.</summary>
        [Fact]
        public void PlaceOrder_Delivery_NeedsAValidAddress()
        {
            var validator = new StoreOrderPlaceDTOValidator();
            var address = new StoreDeliveryAddressDTO { RecipientName = "Test Recipient", Phone = "555-0100", AddressLine1 = "1 Test Street", City = "Houston", State = "TX", Zip = "77001" };

            Assert.True(validator.Validate(new StoreOrderPlaceDTO { IdempotencyKey = "k1", FulfilmentType = StoreLimits.FulfilmentDelivery, Address = address }).IsValid);
            Assert.Equal([ParishMessages.StoreDeliveryAddressRequired], Messages(validator.Validate(new StoreOrderPlaceDTO { IdempotencyKey = "k1", FulfilmentType = StoreLimits.FulfilmentDelivery })));
            address.Zip = "7";
            Assert.Equal([ParishMessages.StoreZipInvalid], Messages(validator.Validate(new StoreOrderPlaceDTO { IdempotencyKey = "k1", FulfilmentType = StoreLimits.FulfilmentDelivery, Address = address })));
        }

        /// <summary>A gift order needs the name and a valid e-mail address of the person it is for, and the message is optional and within its column.</summary>
        [Fact]
        public void PlaceOrder_Gift_NeedsARecipient()
        {
            var validator = new StoreOrderPlaceDTOValidator();

            Assert.True(validator.Validate(new StoreOrderPlaceDTO { IdempotencyKey = "k1" }).IsValid);
            Assert.True(validator.Validate(new StoreOrderPlaceDTO { IdempotencyKey = "k1", Gift = new StoreOrderGiftDTO { RecipientName = "Test Friend", RecipientEmail = "friend@example.test", RecipientPhone = "(555) 123-4567", Message = "Happy Advent" } }).IsValid);
            Assert.Equal([ParishMessages.StoreGiftRecipientNameRequired], Messages(validator.Validate(new StoreOrderPlaceDTO { IdempotencyKey = "k1", Gift = new StoreOrderGiftDTO { RecipientEmail = "friend@example.test", RecipientPhone = "(555) 123-4567" } })));
            Assert.Equal([ParishMessages.StoreGiftRecipientNameTooLong], Messages(validator.Validate(new StoreOrderPlaceDTO { IdempotencyKey = "k1", Gift = new StoreOrderGiftDTO { RecipientName = new string('n', StoreLimits.GiftRecipientNameMaxLength + 1), RecipientEmail = "friend@example.test", RecipientPhone = "(555) 123-4567" } })));
            Assert.Equal([ParishMessages.StoreGiftRecipientEmailRequired], Messages(validator.Validate(new StoreOrderPlaceDTO { IdempotencyKey = "k1", Gift = new StoreOrderGiftDTO { RecipientName = "Test Friend", RecipientPhone = "(555) 123-4567" } })));
            Assert.Equal([ParishMessages.EmailInvalid], Messages(validator.Validate(new StoreOrderPlaceDTO { IdempotencyKey = "k1", Gift = new StoreOrderGiftDTO { RecipientName = "Test Friend", RecipientEmail = "not-an-email", RecipientPhone = "(555) 123-4567" } })));
            Assert.Equal([ParishMessages.StoreGiftRecipientPhoneInvalid], Messages(validator.Validate(new StoreOrderPlaceDTO { IdempotencyKey = "k1", Gift = new StoreOrderGiftDTO { RecipientName = "Test Friend", RecipientEmail = "friend@example.test", RecipientPhone = "abc" } })));
            Assert.Equal([ParishMessages.StoreGiftMessageTooLong], Messages(validator.Validate(new StoreOrderPlaceDTO { IdempotencyKey = "k1", Gift = new StoreOrderGiftDTO { RecipientName = "Test Friend", RecipientEmail = "friend@example.test", RecipientPhone = "(555) 123-4567", Message = new string('m', StoreLimits.GiftMessageMaxLength + 1) } })));
        }

        /// <summary>The My Orders query accepts the delivery statuses 7 to 11.</summary>
        [Fact]
        public void MyOrderQuery_DeliveryStatuses_Pass()
        {
            var validator = new StoreMyOrderQueryDTOValidator();

            Assert.True(validator.Validate(new StoreMyOrderQueryDTO { OrderStatus = StoreLimits.OrderStatusShipped }).IsValid);
            Assert.True(validator.Validate(new StoreMyOrderQueryDTO { OrderStatus = StoreLimits.OrderStatusReturnedToParish }).IsValid);
        }
    }
}
