namespace CatholicConnect.Parish.Application.Tests.Services.StoreShop
{
    /// <summary>
    /// Tests for <see cref="StoreShopService"/>: the reads (options, cart, my orders, my order, my receipts, my receipt, my returns) with the unauthenticated refusal without a database
    /// call, the not found order and receipt of another member and the logged exception path; the cart changes, the placing of an order and the cancellation with every refused
    /// outcome mapped to its status code and catalog message, the item that failed kept as data, the repeated submission that answers the first order, and the exact messages.
    /// </summary>
    public class StoreShopServiceTests
    {
        private readonly FakeStoreShopRepository _repository = new();
        private readonly FakeStoreRefundService _refunds = new();
        private readonly MessageLogger<StoreShopService> _logger = new();

        /// <summary>Gets users that are not signed in (no user, or a non-positive one).</summary>
        public static TheoryData<int> NoUsers { get; } = [0, -1];

        /// <summary>Gets every refused outcome of the shop procedure with the status code and message the mapping gives it.</summary>
        public static TheoryData<int, int, string> Refusals { get; } = new()
        {
            { (int)StoreSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound },
            { (int)StoreSaveStatus.QuantityInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.StoreQuantityOutOfRange },
            { (int)StoreSaleStatus.KeyConflict, ErrorCodes.Conflict, ParishMessages.StoreKeyConflict },
            { (int)StoreOrderRefusal.OrderingDisabled, ErrorCodes.UnprocessableEntity, ParishMessages.StoreOrderingDisabled },
            { (int)StoreOrderRefusal.NoMemberProfile, ErrorCodes.UnprocessableEntity, ParishMessages.StoreNoMemberProfile },
            { (int)StoreOrderRefusal.CartInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.StoreCartInvalid },
            { (int)StoreOrderRefusal.OrderStockShort, ErrorCodes.UnprocessableEntity, ParishMessages.StoreOrderStockShort },
            { (int)StoreOrderRefusal.ItemNotOrderable, ErrorCodes.UnprocessableEntity, ParishMessages.StoreItemNotOrderable },
            { (int)StoreOrderRefusal.StatusMoveInvalid, ErrorCodes.Conflict, ParishMessages.StoreOrderStatusMoveInvalid },
            { (int)StoreOrderRefusal.TooManyOpenOrders, ErrorCodes.UnprocessableEntity, ParishMessages.StoreTooManyOpenOrders },
            { (int)StoreOrderRefusal.OrderClosed, ErrorCodes.Conflict, ParishMessages.StoreOrderClosed }
        };

        /// <summary>Gets every refused outcome of placing an order or asking the delivery fee with the status code and message the mapping gives it: a value out of range (-11) is a delivery value here, and the delivery codes -39, -40 and -45 are added.</summary>
        public static TheoryData<int, int, string> PlaceRefusals { get; } = new()
        {
            { (int)StoreSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound },
            { (int)StoreSaveStatus.QuantityInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.StoreDeliveryValuesInvalid },
            { (int)StoreSaleStatus.KeyConflict, ErrorCodes.Conflict, ParishMessages.StoreKeyConflict },
            { (int)StoreOrderRefusal.OrderingDisabled, ErrorCodes.UnprocessableEntity, ParishMessages.StoreOrderingDisabled },
            { (int)StoreOrderRefusal.NoMemberProfile, ErrorCodes.UnprocessableEntity, ParishMessages.StoreNoMemberProfile },
            { (int)StoreOrderRefusal.CartInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.StoreCartInvalid },
            { (int)StoreOrderRefusal.OrderStockShort, ErrorCodes.UnprocessableEntity, ParishMessages.StoreOrderStockShort },
            { (int)StoreOrderRefusal.ItemNotOrderable, ErrorCodes.UnprocessableEntity, ParishMessages.StoreItemNotOrderable },
            { (int)StoreOrderRefusal.TooManyOpenOrders, ErrorCodes.UnprocessableEntity, ParishMessages.StoreTooManyOpenOrders },
            { (int)StoreOrderRefusal.DeliveryDisabled, ErrorCodes.UnprocessableEntity, ParishMessages.StoreDeliveryDisabled },
            { (int)StoreOrderRefusal.NoZoneForZip, ErrorCodes.UnprocessableEntity, ParishMessages.StoreDeliveryNoZone },
            { (int)StoreOrderRefusal.CashOnDeliveryNotAllowed, ErrorCodes.UnprocessableEntity, ParishMessages.StoreCashOnDeliveryNotAllowed }
        };

        /// <summary>Creates the service over the fakes.</summary>
        /// <param name="user">The user, or null for the signed-in test user.</param>
        /// <returns>The service.</returns>
        private StoreShopService Service(UserContextData? user = null)
        {
            return new StoreShopService(_repository, _refunds, user ?? TestUsers.SignedIn(), _logger);
        }

        #region Reads

        /// <summary>Each read answers Success with "Data retrieved successfully." and the repository data.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Reads_ReturnTheRepositoryData()
        {
            var options = await Service().GetShopOptionsAsync();
            var cart = await Service().GetCartAsync();
            var orders = await Service().GetMyOrdersAsync(new StoreMyOrderQueryDTO());
            var order = await Service().GetMyOrderAsync(new StoreOrderIdDTO { OrderId = 7 });
            var receipts = await Service().GetMyReceiptsAsync(new StoreMyReceiptQueryDTO());
            var receipt = await Service().GetMyReceiptAsync(new StoreSaleLookupDTO { SaleId = 3 });
            var returns = await Service().GetMyReturnsAsync(new StoreMyReturnQueryDTO());

            Assert.All([options, cart, orders, order, receipts, receipt, returns], result =>
            {
                Assert.Equal(ErrorCodes.Success, result.StatusCode);
                Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            });
            Assert.Same(_repository.Options, options.ResultData);
            Assert.Same(_repository.Cart, cart.ResultData);
            Assert.Same(_repository.OrderPage, orders.ResultData);
            Assert.Same(_repository.Order, order.ResultData);
            Assert.Same(_repository.ReceiptPage, receipts.ResultData);
            Assert.Same(_repository.Receipt, receipt.ResultData);
            Assert.Same(_repository.ReturnPage, returns.ResultData);
        }

        /// <summary>The query is passed to the repository as it arrived: the service does not clamp, truncate or whitelist it.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Reads_PassTheQueryOn()
        {
            var query = new StoreMyOrderQueryDTO { PageNumber = 3, PageSize = 25, Search = "O-0", SortBy = "total", OrderStatus = StoreLimits.OrderStatusReady };

            await Service().GetMyOrdersAsync(query);

            Assert.Same(query, _repository.ReceivedArgument);
        }

        /// <summary>An order or a receipt that is not the member's answers 404 with "No record found." and no data.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetMyOrderAndReceipt_NotTheMembers_NotFound()
        {
            _repository.Order = null;
            _repository.Receipt = null;

            var order = await Service().GetMyOrderAsync(new StoreOrderIdDTO { OrderId = 99 });
            var receipt = await Service().GetMyReceiptAsync(new StoreSaleLookupDTO { ReceiptNumber = "R-999999" });

            Assert.All([order, receipt], result =>
            {
                Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
                Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
                Assert.Null(result.ResultData);
            });
        }

        /// <summary>A request without a user is refused with UnAuthorized and no database call, for every action.</summary>
        /// <param name="userId">The non-positive user.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(NoUsers))]
        public async Task Actions_NoUser_AreUnauthorizedWithoutACall(int userId)
        {
            var user = new UserContextData { UserId = userId, ParishId = 12 };
            var service = Service(user);

            ResultArgs[] results =
            [
                await service.GetShopOptionsAsync(), await service.GetCartAsync(), await service.GetMyOrdersAsync(new StoreMyOrderQueryDTO()), await service.GetMyOrderAsync(new StoreOrderIdDTO()),
                await service.GetMyReceiptsAsync(new StoreMyReceiptQueryDTO()), await service.GetMyReceiptAsync(new StoreSaleLookupDTO()), await service.GetMyReturnsAsync(new StoreMyReturnQueryDTO()),
                await service.SaveCartLineAsync(new StoreCartLineDTO()), await service.ClearCartAsync(), await service.PlaceOrderAsync(new StoreOrderPlaceDTO()), await service.CancelMyOrderAsync(new StoreMyOrderCancelDTO()),
                await service.GetDeliveryFeeAsync(new StoreDeliveryFeeQueryDTO()), await service.GetDeliveryZonesAsync()
            ];

            Assert.All(results, result =>
            {
                Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
                Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            });
            Assert.Empty(_repository.Calls);
        }

        /// <summary>A failing read answers InternalServerError with the standard text and logs the failure with the parish and the user.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Reads_RepositoryThrows_Answer500AndLog()
        {
            _repository.Throws = true;

            var result = await Service().GetCartAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Equal("Error while reading the Virtual Store shop of parish 12 for user 7", Assert.Single(_logger.Entries).Message);
            Assert.DoesNotContain("database", result.StatusMessage, StringComparison.OrdinalIgnoreCase);
        }

        #endregion Reads

        #region Cart

        /// <summary>A cart change answers Success with "Cart Updated Successfully." and the outcome, and clearing it "Cart Cleared Successfully.".</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Cart_Done_ReturnsSuccess()
        {
            var line = new StoreCartLineDTO { ItemId = 5, Quantity = 2 };

            var saved = await Service().SaveCartLineAsync(line);
            var cleared = await Service().ClearCartAsync();

            Assert.Equal(ErrorCodes.Success, saved.StatusCode);
            Assert.Equal("Cart Updated Successfully.", saved.StatusMessage);
            Assert.Same(_repository.CartOutcome, saved.ResultData);
            Assert.Equal(ErrorCodes.Success, cleared.StatusCode);
            Assert.Equal("Cart Cleared Successfully.", cleared.StatusMessage);
            Assert.Equal([nameof(FakeStoreShopRepository.SaveCartLineAsync), nameof(FakeStoreShopRepository.ClearCartAsync)], _repository.Calls);
        }

        /// <summary>Every refused outcome of a cart change becomes its status code and catalog message, and carries no data.</summary>
        /// <param name="outcome">The procedure outcome.</param>
        /// <param name="statusCode">The status code the mapping gives it.</param>
        /// <param name="message">The catalog message the mapping gives it.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Refusals))]
        public async Task Cart_Refusals_AreMapped(int outcome, int statusCode, string message)
        {
            _repository.CartOutcome = new StoreCartOutcomeResult { Result = outcome };
            _repository.Outcome = new StoreOutcomeResult { Result = outcome };

            var saved = await Service().SaveCartLineAsync(new StoreCartLineDTO());
            var cleared = await Service().ClearCartAsync();

            Assert.All([saved, cleared], result =>
            {
                Assert.Equal(statusCode, result.StatusCode);
                Assert.Equal(message, result.StatusMessage);
                Assert.Null(result.ResultData);
            });
        }

        /// <summary>A failing cart change answers 500 with the standard text and logs the failure with the parish and the user.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Cart_RepositoryThrows_Answer500AndLog()
        {
            _repository.Throws = true;

            var result = await Service().SaveCartLineAsync(new StoreCartLineDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Equal("Error while saving a Virtual Store cart or order of parish 12 by user 7", Assert.Single(_logger.Entries).Message);
        }

        #endregion Cart

        #region Order

        /// <summary>Placing an order answers Created with "Order Placed Successfully." and the outcome.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task PlaceOrderAsync_Done_ReturnsCreated()
        {
            var input = new StoreOrderPlaceDTO { IdempotencyKey = "k1", Notes = "After Mass" };

            var result = await Service().PlaceOrderAsync(input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal("Order Placed Successfully.", result.StatusMessage);
            Assert.Same(_repository.PlaceOutcome, result.ResultData);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        /// <summary>A repeated submission answers the first order as Created with the same order number.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task PlaceOrderAsync_Replayed_AnswersTheFirstOrder()
        {
            _repository.PlaceOutcome = new StoreOrderPlaceOutcomeResult { Result = (int)StoreSaveStatus.Done, OrderId = 7, OrderNumber = "O-000007", Replayed = true };

            var result = await Service().PlaceOrderAsync(new StoreOrderPlaceDTO { IdempotencyKey = "k1" });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal("O-000007", Assert.IsType<StoreOrderPlaceOutcomeResult>(result.ResultData).OrderNumber);
            Assert.True(Assert.IsType<StoreOrderPlaceOutcomeResult>(result.ResultData).Replayed);
        }

        /// <summary>Every refused outcome of the placing becomes its status code and catalog message, and carries no data.</summary>
        /// <param name="outcome">The procedure outcome.</param>
        /// <param name="statusCode">The status code the mapping gives it.</param>
        /// <param name="message">The catalog message the mapping gives it.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(PlaceRefusals))]
        public async Task PlaceOrderAsync_Refusals_AreMapped(int outcome, int statusCode, string message)
        {
            _repository.PlaceOutcome = new StoreOrderPlaceOutcomeResult { Result = outcome };

            var result = await Service().PlaceOrderAsync(new StoreOrderPlaceDTO());

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        /// <summary>A refusal about one item keeps the outcome as data so the screen can mark the item.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task PlaceOrderAsync_StockShort_KeepsTheFailedItem()
        {
            _repository.PlaceOutcome = new StoreOrderPlaceOutcomeResult { Result = (int)StoreOrderRefusal.OrderStockShort, FailedItemId = 5 };

            var result = await Service().PlaceOrderAsync(new StoreOrderPlaceDTO());

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal("There Is Not Enough Available Stock For One Of The Items.", result.StatusMessage);
            Assert.Equal(5, Assert.IsType<StoreOrderPlaceOutcomeResult>(result.ResultData).FailedItemId);
        }

        /// <summary>The cancellation of an own order answers Success with "Order Cancelled Successfully.", and refuses an order that cannot be cancelled any more.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task CancelMyOrderAsync_DoneAndRefused()
        {
            var input = new StoreMyOrderCancelDTO { OrderId = 7, Reason = "Changed My Mind" };

            var done = await Service().CancelMyOrderAsync(input);
            Assert.Equal(ErrorCodes.Success, done.StatusCode);
            Assert.Equal("Order Cancelled Successfully.", done.StatusMessage);
            Assert.Same(input, _repository.ReceivedArgument);

            _repository.Outcome = new StoreOutcomeResult { Result = (int)StoreOrderRefusal.StatusMoveInvalid };
            var refused = await Service().CancelMyOrderAsync(input);
            Assert.Equal(ErrorCodes.Conflict, refused.StatusCode);
            Assert.Equal("The Order Cannot Move To That Status.", refused.StatusMessage);

            _repository.Outcome = new StoreOutcomeResult { Result = (int)StoreSaveStatus.NotFound };
            var missing = await Service().CancelMyOrderAsync(input);
            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, missing.StatusMessage);
        }

        /// <summary>A failing placing answers 500 with the standard text and logs the failure with the parish and the user, without the exception text.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task PlaceOrderAsync_RepositoryThrows_Answer500AndLog()
        {
            _repository.Throws = true;

            var result = await Service().PlaceOrderAsync(new StoreOrderPlaceDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Equal("Error while saving a Virtual Store cart or order of parish 12 by user 7", Assert.Single(_logger.Entries).Message);
        }

        /// <summary>Placing a delivery order passes the fulfilment type and the address to the repository as given, answers Created, and logs nothing.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task PlaceOrderAsync_Delivery_PassesTheAddressOn()
        {
            var input = new StoreOrderPlaceDTO { IdempotencyKey = "k1", FulfilmentType = StoreLimits.FulfilmentDelivery, Address = new StoreDeliveryAddressDTO { RecipientName = "Test Recipient", Phone = "555-0100", AddressLine1 = "1 Test Street", City = "Houston", State = "TX", Zip = "77001" } };

            var result = await Service().PlaceOrderAsync(input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal("Order Placed Successfully.", result.StatusMessage);
            Assert.Same(input, _repository.ReceivedArgument);
            Assert.Empty(_logger.Entries);
        }

        /// <summary>A failing placing of a delivery order logs the parish and the user only: the log text never holds the address or the phone number.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task PlaceOrderAsync_DeliveryFailure_LogsNoPersonalData()
        {
            _repository.Throws = true;
            var input = new StoreOrderPlaceDTO { FulfilmentType = StoreLimits.FulfilmentDelivery, Address = new StoreDeliveryAddressDTO { RecipientName = "Test Recipient", Phone = "555-0100", AddressLine1 = "1 Test Street", City = "Houston", State = "TX", Zip = "77001" } };

            await Service().PlaceOrderAsync(input);

            string logged = Assert.Single(_logger.Entries).Message;
            Assert.DoesNotContain("Test Street", logged, StringComparison.Ordinal);
            Assert.DoesNotContain("555-0100", logged, StringComparison.Ordinal);
            Assert.DoesNotContain("77001", logged, StringComparison.Ordinal);
            Assert.DoesNotContain("Test Recipient", logged, StringComparison.Ordinal);
        }

        #endregion Order

        #region Delivery

        /// <summary>The fee answers Success with "Data retrieved successfully." and the fee, passing the ZIP code on.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetDeliveryFeeAsync_Done_ReturnsTheFee()
        {
            var query = new StoreDeliveryFeeQueryDTO { Zip = "77001" };

            var result = await Service().GetDeliveryFeeAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Fee, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        /// <summary>Every refused outcome of the fee becomes its status code and catalog message and carries no data.</summary>
        /// <param name="outcome">The procedure outcome.</param>
        /// <param name="statusCode">The status code the mapping gives it.</param>
        /// <param name="message">The catalog message the mapping gives it.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(PlaceRefusals))]
        public async Task GetDeliveryFeeAsync_Refusals_AreMapped(int outcome, int statusCode, string message)
        {
            _repository.Fee = new StoreDeliveryFeeResult { Result = outcome };

            var result = await Service().GetDeliveryFeeAsync(new StoreDeliveryFeeQueryDTO { Zip = "77001" });

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        /// <summary>The zones answer Success with the repository list.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetDeliveryZonesAsync_ReturnsTheZones()
        {
            var result = await Service().GetDeliveryZonesAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Zones, result.ResultData);
        }

        /// <summary>A failing fee or zone read answers 500 with the standard text and logs the parish and the user, never the ZIP code.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task DeliveryReads_RepositoryThrows_Answer500AndLogNoZip()
        {
            _repository.Throws = true;

            var fee = await Service().GetDeliveryFeeAsync(new StoreDeliveryFeeQueryDTO { Zip = "77001" });
            var zones = await Service().GetDeliveryZonesAsync();

            Assert.All([fee, zones], result =>
            {
                Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
                Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            });
            Assert.All(_logger.Entries, entry => Assert.DoesNotContain("77001", entry.Message, StringComparison.Ordinal));
            Assert.Equal(2, _logger.Entries.Count);
        }

        #endregion Delivery
    }
}
