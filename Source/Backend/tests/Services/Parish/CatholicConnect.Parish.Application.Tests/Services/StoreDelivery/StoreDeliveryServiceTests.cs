namespace CatholicConnect.Parish.Application.Tests.Services.StoreDelivery
{
    /// <summary>
    /// Tests for <see cref="StoreDeliveryService"/>: the reads (zones, one zone, the queue, one delivery) with the unauthenticated refusal without a database call, the not found zone and
    /// delivery and the logged exception path; the save and the delete of a zone, and the steps pack, ship, out for delivery, delivered, delivery failed and return to the parish with every
    /// result code of the procedure (0, -11, -13, -22, -27, -29, -30, -34, -36, -38 and -39 to -46) mapped to its status code and catalog message, the item of a stock refusal kept as data,
    /// the notifications to the member that never change the answer when they fail, and the log texts that never hold the address or the phone number.
    /// </summary>
    public class StoreDeliveryServiceTests
    {
        private readonly FakeStoreDeliveryRepository _repository = new();
        private readonly FakeStoreOrderRepository _orders = new();
        private readonly MessageLogger<StoreDeliveryService> _logger = new();

        /// <summary>Gets users that are not signed in (no user, or a non-positive one).</summary>
        public static TheoryData<int> NoUsers { get; } = [0, -1];

        /// <summary>Gets every refused outcome of the delivery procedure with the status code and message the mapping gives it.</summary>
        public static TheoryData<int, int, string> Refusals { get; } = new()
        {
            { (int)StoreSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound },
            { (int)StoreSaveStatus.QuantityInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.StoreDeliveryValuesInvalid },
            { (int)StoreSaveStatus.ReasonRequired, ErrorCodes.UnprocessableEntity, ParishMessages.StoreReasonRequired },
            { (int)StoreSaleStatus.PaymentInsufficient, ErrorCodes.UnprocessableEntity, ParishMessages.StorePaymentInsufficient },
            { (int)StoreSaleStatus.MethodInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.StoreMethodInvalid },
            { (int)StoreSaleStatus.KeyConflict, ErrorCodes.Conflict, ParishMessages.StoreKeyConflict },
            { (int)StoreSaleStatus.ReferenceInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.StoreReferenceLooksLikeCard },
            { (int)StoreOrderRefusal.OrderStockShort, ErrorCodes.UnprocessableEntity, ParishMessages.StoreOrderStockShort },
            { (int)StoreOrderRefusal.StatusMoveInvalid, ErrorCodes.Conflict, ParishMessages.StoreOrderStatusMoveInvalid },
            { (int)StoreOrderRefusal.OrderClosed, ErrorCodes.Conflict, ParishMessages.StoreOrderClosed },
            { (int)StoreOrderRefusal.DeliveryDisabled, ErrorCodes.UnprocessableEntity, ParishMessages.StoreDeliveryDisabled },
            { (int)StoreOrderRefusal.NoZoneForZip, ErrorCodes.UnprocessableEntity, ParishMessages.StoreDeliveryNoZone },
            { (int)StoreOrderRefusal.DeliveryOrderPickupStep, ErrorCodes.Conflict, ParishMessages.StoreDeliveryOrderPickupStep },
            { (int)StoreOrderRefusal.NotADeliveryOrder, ErrorCodes.Conflict, ParishMessages.StoreNotADeliveryOrder },
            { (int)StoreOrderRefusal.ZonePrefixConflict, ErrorCodes.Conflict, ParishMessages.StoreZonePrefixConflict },
            { (int)StoreOrderRefusal.ZoneInUse, ErrorCodes.Conflict, ParishMessages.StoreZoneInUse },
            { (int)StoreOrderRefusal.CashOnDeliveryNotAllowed, ErrorCodes.UnprocessableEntity, ParishMessages.StoreCashOnDeliveryNotAllowed },
            { (int)StoreOrderRefusal.ZoneNameExists, ErrorCodes.Conflict, ParishMessages.StoreZoneNameExists }
        };

        /// <summary>Creates the service over the fakes.</summary>
        /// <param name="user">The user, or null for the signed-in test user.</param>
        /// <returns>The service.</returns>
        private StoreDeliveryService Service(UserContextData? user = null)
        {
            return new StoreDeliveryService(_repository, _orders, user ?? TestUsers.SignedIn(), _logger);
        }

        #region Reads

        /// <summary>Each read answers Success with "Data retrieved successfully." and the repository data.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Reads_ReturnTheRepositoryData()
        {
            var zones = await Service().GetDeliveryZonesAsync(new StoreDeliveryZoneQueryDTO());
            var zone = await Service().GetDeliveryZoneAsync(new StoreDeliveryZoneIdDTO { ZoneId = 3 });
            var queue = await Service().GetDeliveriesAsync(new StoreDeliveryQueryDTO());
            var delivery = await Service().GetDeliveryAsync(new StoreOrderIdDTO { OrderId = 7 });

            Assert.All([zones, zone, queue, delivery], result =>
            {
                Assert.Equal(ErrorCodes.Success, result.StatusCode);
                Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            });
            Assert.Same(_repository.ZonePage, zones.ResultData);
            Assert.Same(_repository.Zone, zone.ResultData);
            Assert.Same(_repository.Queue, queue.ResultData);
            Assert.Same(_repository.Delivery, delivery.ResultData);
        }

        /// <summary>The queries are passed to the repository as they arrived: the service does not clamp, truncate or whitelist them.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Reads_PassTheQueryOn()
        {
            var zones = new StoreDeliveryZoneQueryDTO { PageNumber = 2, PageSize = 25, Search = "Lo", SortBy = "fee", IsActive = true };
            var queue = new StoreDeliveryQueryDTO { PageNumber = 3, PageSize = 15, Search = "O-0", SortBy = "status", OrderStatus = StoreLimits.OrderStatusShipped, ZoneId = 3 };

            await Service().GetDeliveryZonesAsync(zones);
            Assert.Same(zones, _repository.ReceivedArgument);
            await Service().GetDeliveriesAsync(queue);
            Assert.Same(queue, _repository.ReceivedArgument);
        }

        /// <summary>A zone or a delivery that the parish does not have answers 404 with "No record found." and no data.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Reads_NothingFound_NotFound()
        {
            _repository.Zone = null;
            _repository.Delivery = null;

            var zone = await Service().GetDeliveryZoneAsync(new StoreDeliveryZoneIdDTO { ZoneId = 99 });
            var delivery = await Service().GetDeliveryAsync(new StoreOrderIdDTO { OrderId = 99 });

            Assert.All([zone, delivery], result =>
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
                await service.GetDeliveryZonesAsync(new StoreDeliveryZoneQueryDTO()), await service.GetDeliveryZoneAsync(new StoreDeliveryZoneIdDTO()), await service.GetDeliveriesAsync(new StoreDeliveryQueryDTO()),
                await service.GetDeliveryAsync(new StoreOrderIdDTO()), await service.SaveDeliveryZoneAsync(new StoreDeliveryZoneSaveDTO()), await service.PackDeliveryAsync(new StoreDeliveryStepDTO()),
                await service.ShipDeliveryAsync(new StoreDeliveryShipDTO()), await service.MarkOutForDeliveryAsync(new StoreDeliveryStepDTO()), await service.MarkDeliveredAsync(new StoreDeliveryDeliveredDTO()),
                await service.MarkDeliveryFailedAsync(new StoreDeliveryFailedDTO()), await service.ReturnDeliveryToParishAsync(new StoreDeliveryReturnDTO()), await service.DeleteDeliveryZoneAsync(new StoreDeliveryZoneIdDTO())
            ];

            Assert.All(results, result =>
            {
                Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
                Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            });
            Assert.Empty(_repository.Calls);
            Assert.Empty(_orders.Calls);
        }

        /// <summary>A failing read answers InternalServerError with the standard text and logs the failure with the parish.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Reads_RepositoryThrows_Answer500AndLog()
        {
            _repository.Throws = true;

            var result = await Service().GetDeliveriesAsync(new StoreDeliveryQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Equal("Error while reading the Virtual Store deliveries of parish 12", Assert.Single(_logger.Entries).Message);
            Assert.DoesNotContain("database", result.StatusMessage, StringComparison.OrdinalIgnoreCase);
        }

        #endregion Reads

        #region Zones

        /// <summary>A new zone answers Created with "Saved successfully." and the outcome; a change answers Success with "Updated successfully.".</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task SaveDeliveryZoneAsync_NewAndChanged()
        {
            var added = new StoreDeliveryZoneSaveDTO { Name = "Local", ZipPrefixes = "770", Fee = 5m };
            var created = await Service().SaveDeliveryZoneAsync(added);
            Assert.Equal(ErrorCodes.Created, created.StatusCode);
            Assert.Equal("Saved successfully.", created.StatusMessage);
            Assert.Same(_repository.ZoneOutcome, created.ResultData);
            Assert.Same(added, _repository.ReceivedArgument);

            var updated = await Service().SaveDeliveryZoneAsync(new StoreDeliveryZoneSaveDTO { ZoneId = 3, Name = "Local", ZipPrefixes = "770", Fee = 6m });
            Assert.Equal(ErrorCodes.Success, updated.StatusCode);
            Assert.Equal("Updated successfully.", updated.StatusMessage);
        }

        /// <summary>Every refused outcome of the zone save becomes its status code and message and carries no data.</summary>
        /// <param name="outcome">The procedure outcome.</param>
        /// <param name="statusCode">The status code the mapping gives it.</param>
        /// <param name="message">The catalog message the mapping gives it.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Refusals))]
        public async Task SaveDeliveryZoneAsync_Refusals_AreMapped(int outcome, int statusCode, string message)
        {
            _repository.ZoneOutcome = new StoreDeliveryZoneOutcomeResult { Result = outcome };

            var result = await Service().SaveDeliveryZoneAsync(new StoreDeliveryZoneSaveDTO());

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        /// <summary>A prefix conflict answers 409 with the message and keeps the outcome as data so the screen can show the conflicting zone.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task SaveDeliveryZoneAsync_PrefixConflict_KeepsTheConflictingZone()
        {
            _repository.ZoneOutcome = new StoreDeliveryZoneOutcomeResult { Result = (int)StoreOrderRefusal.ZonePrefixConflict, ConflictZoneId = 8 };

            var result = await Service().SaveDeliveryZoneAsync(new StoreDeliveryZoneSaveDTO());

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal("A ZIP Prefix Already Belongs To Another Delivery Zone.", result.StatusMessage);
            Assert.Equal(8, Assert.IsType<StoreDeliveryZoneOutcomeResult>(result.ResultData).ConflictZoneId);
        }

        /// <summary>The delete answers Success with "Deleted successfully." and refuses a zone that an open delivery order uses with 409.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task DeleteDeliveryZoneAsync_DoneAndInUse()
        {
            var input = new StoreDeliveryZoneIdDTO { ZoneId = 3 };
            var done = await Service().DeleteDeliveryZoneAsync(input);
            Assert.Equal(ErrorCodes.Success, done.StatusCode);
            Assert.Equal("Deleted successfully.", done.StatusMessage);
            Assert.Same(input, _repository.ReceivedArgument);

            _repository.ZoneOutcome = new StoreDeliveryZoneOutcomeResult { Result = (int)StoreOrderRefusal.ZoneInUse };
            var refused = await Service().DeleteDeliveryZoneAsync(input);
            Assert.Equal(ErrorCodes.Conflict, refused.StatusCode);
            Assert.Equal("The Delivery Zone Is Used By An Open Delivery Order.", refused.StatusMessage);
        }

        /// <summary>A failing zone change answers 500 with the standard text and logs the parish and the user.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Zones_RepositoryThrows_Answer500AndLog()
        {
            _repository.Throws = true;

            var result = await Service().SaveDeliveryZoneAsync(new StoreDeliveryZoneSaveDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Equal("Error while changing a Virtual Store delivery of parish 12 by user 7", Assert.Single(_logger.Entries).Message);
        }

        #endregion Zones

        #region Steps

        /// <summary>Pack, Out For Delivery and Delivery Failed answer Success with their messages and the outcome, and pass the request to the repository.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Steps_Done_AnswerTheirMessages()
        {
            var pack = new StoreDeliveryStepDTO { OrderId = 7, Note = "Boxed" };
            var packed = await Service().PackDeliveryAsync(pack);
            Assert.Same(pack, _repository.ReceivedArgument);
            var outForDelivery = await Service().MarkOutForDeliveryAsync(new StoreDeliveryStepDTO { OrderId = 7 });
            var failed = await Service().MarkDeliveryFailedAsync(new StoreDeliveryFailedDTO { OrderId = 7, Reason = "Nobody Home" });

            Assert.All([packed, outForDelivery, failed], result =>
            {
                Assert.Equal(ErrorCodes.Success, result.StatusCode);
                Assert.Same(_repository.StepOutcome, result.ResultData);
            });
            Assert.Equal("Delivery Order Packed Successfully.", packed.StatusMessage);
            Assert.Equal("Delivery Order Is Out For Delivery.", outForDelivery.StatusMessage);
            Assert.Equal("Delivery Failure Recorded Successfully.", failed.StatusMessage);
            Assert.Empty(_orders.Notifications);
        }

        /// <summary>Every refused outcome of a step becomes its status code and message and carries no data.</summary>
        /// <param name="outcome">The procedure outcome.</param>
        /// <param name="statusCode">The status code the mapping gives it.</param>
        /// <param name="message">The catalog message the mapping gives it.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Refusals))]
        public async Task Steps_Refusals_AreMapped(int outcome, int statusCode, string message)
        {
            _repository.StepOutcome = new StoreDeliveryStepOutcomeResult { Result = outcome };
            _repository.DeliveredOutcome = new StoreDeliveryDeliveredOutcomeResult { Result = outcome };
            _repository.ReturnOutcome = new StoreDeliveryReturnOutcomeResult { Result = outcome };

            ResultArgs[] results =
            [
                await Service().PackDeliveryAsync(new StoreDeliveryStepDTO()), await Service().ShipDeliveryAsync(new StoreDeliveryShipDTO()), await Service().MarkOutForDeliveryAsync(new StoreDeliveryStepDTO()),
                await Service().MarkDeliveredAsync(new StoreDeliveryDeliveredDTO()), await Service().MarkDeliveryFailedAsync(new StoreDeliveryFailedDTO()), await Service().ReturnDeliveryToParishAsync(new StoreDeliveryReturnDTO())
            ];

            Assert.All(results, result =>
            {
                Assert.Equal(statusCode, result.StatusCode);
                Assert.Equal(message, result.StatusMessage);
                Assert.Null(result.ResultData);
            });
            Assert.Empty(_orders.Notifications);
        }

        /// <summary>The shipping answers Success with "Delivery Order Shipped Successfully." and tells the member the order number.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task ShipDeliveryAsync_Done_NotifiesTheMember()
        {
            var input = new StoreDeliveryShipDTO { OrderId = 7, Carrier = "Test Carrier", TrackingNumber = "TRK-1" };

            var result = await Service().ShipDeliveryAsync(input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal("Delivery Order Shipped Successfully.", result.StatusMessage);
            Assert.Same(input, _repository.ReceivedArgument);
            var notification = Assert.Single(_orders.Notifications);
            Assert.Equal(40, notification.ToUserId);
            Assert.Equal(12, notification.ParishId);
            Assert.Equal("Order Shipped", notification.Title);
            Assert.Contains("O-000007", notification.Content, StringComparison.Ordinal);
        }

        /// <summary>A stock refusal of the shipping answers 422 and keeps the outcome as data so the screen can mark the item; a failing notification never changes a done shipping.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task ShipDeliveryAsync_StockShortAndNotifyFailure()
        {
            _repository.StepOutcome = new StoreDeliveryStepOutcomeResult { Result = (int)StoreOrderRefusal.OrderStockShort, FailedItemId = 5 };
            var refused = await Service().ShipDeliveryAsync(new StoreDeliveryShipDTO());
            Assert.Equal(ErrorCodes.UnprocessableEntity, refused.StatusCode);
            Assert.Equal("There Is Not Enough Available Stock For One Of The Items.", refused.StatusMessage);
            Assert.Equal(5, Assert.IsType<StoreDeliveryStepOutcomeResult>(refused.ResultData).FailedItemId);
            Assert.Empty(_orders.Notifications);

            _repository.StepOutcome = new StoreDeliveryStepOutcomeResult { Result = (int)StoreSaveStatus.Done, OrderNumber = "O-000007", MemberUserId = 40 };
            _orders.NotifyThrows = true;
            var done = await Service().ShipDeliveryAsync(new StoreDeliveryShipDTO());
            Assert.Equal(ErrorCodes.Success, done.StatusCode);
            Assert.Equal("Delivery Order Shipped Successfully.", done.StatusMessage);
            Assert.Equal(1, _logger.Entries.Count(entry => entry.Level == LogLevel.Warning));
        }

        /// <summary>The hand-over answers Created with "Delivery Order Delivered Successfully." and the receipt, and tells the member once.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task MarkDeliveredAsync_Done_ReturnsTheReceiptAndNotifies()
        {
            var input = new StoreDeliveryDeliveredDTO { OrderId = 7, IdempotencyKey = "k1", Payments = [new StoreSalePaymentDTO { Method = StoreLimits.PaymentMethodCash, Amount = 30m }] };

            var result = await Service().MarkDeliveredAsync(input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal("Delivery Order Delivered Successfully.", result.StatusMessage);
            Assert.Same(_repository.DeliveredOutcome, result.ResultData);
            Assert.Same(input, _repository.ReceivedArgument);
            var notification = Assert.Single(_orders.Notifications);
            Assert.Equal("Order Delivered", notification.Title);
        }

        /// <summary>A repeated submission key answers Created with the first receipt and tells nobody again; a failing notification never changes the answer.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task MarkDeliveredAsync_ReplayedOrNotifyFailure()
        {
            _repository.DeliveredOutcome = new StoreDeliveryDeliveredOutcomeResult { Result = (int)StoreSaveStatus.Done, SaleId = 9, ReceiptNumber = "R-000009", Replayed = true, MemberUserId = 40, OrderNumber = "O-000007" };
            var replayed = await Service().MarkDeliveredAsync(new StoreDeliveryDeliveredDTO { OrderId = 7, IdempotencyKey = "k1" });
            Assert.Equal(ErrorCodes.Created, replayed.StatusCode);
            Assert.True(Assert.IsType<StoreDeliveryDeliveredOutcomeResult>(replayed.ResultData).Replayed);
            Assert.Empty(_orders.Notifications);

            _repository.DeliveredOutcome = new StoreDeliveryDeliveredOutcomeResult { Result = (int)StoreSaveStatus.Done, MemberUserId = 40, OrderNumber = "O-000007" };
            _orders.NotifyThrows = true;
            var done = await Service().MarkDeliveredAsync(new StoreDeliveryDeliveredDTO { OrderId = 7, IdempotencyKey = "k2" });
            Assert.Equal(ErrorCodes.Created, done.StatusCode);
            Assert.Equal("Delivery Order Delivered Successfully.", done.StatusMessage);
        }

        /// <summary>The return to the parish answers Success with "Delivery Order Returned To The Parish Successfully." and the units, and passes the damaged items on.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task ReturnDeliveryToParishAsync_Done_ReturnsTheUnits()
        {
            var input = new StoreDeliveryReturnDTO { OrderId = 7, DamagedItemIds = [5], Note = "Crushed Box" };

            var result = await Service().ReturnDeliveryToParishAsync(input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal("Delivery Order Returned To The Parish Successfully.", result.StatusMessage);
            Assert.Same(_repository.ReturnOutcome, result.ResultData);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        /// <summary>A failing step answers 500 with the standard text and logs the parish and the user, never the address, the phone number or the reason.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Steps_RepositoryThrows_Answer500AndLogNoPersonalData()
        {
            _repository.Throws = true;

            var shipped = await Service().ShipDeliveryAsync(new StoreDeliveryShipDTO { OrderId = 7, Carrier = "Test Carrier", TrackingNumber = "TRK-1" });
            var failed = await Service().MarkDeliveryFailedAsync(new StoreDeliveryFailedDTO { OrderId = 7, Reason = "Gate Code 4321" });

            Assert.All([shipped, failed], result =>
            {
                Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
                Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            });
            Assert.All(_logger.Entries, entry =>
            {
                Assert.Equal("Error while changing a Virtual Store delivery of parish 12 by user 7", entry.Message);
                Assert.DoesNotContain("4321", entry.Message, StringComparison.Ordinal);
            });
            Assert.Equal(2, _logger.Entries.Count);
        }

        #endregion Steps

        /// <summary>The delivery report answers Success with the repository report, passing the days on as given.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetDeliveryReportAsync_ReturnsTheRepositoryReport()
        {
            var query = new StoreDeliveryReportQueryDTO { DateFrom = new DateTime(2026, 11, 1), DateTo = new DateTime(2026, 11, 20) };

            var result = await Service().GetDeliveryReportAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Report, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        /// <summary>The delivery report of a request without a user is refused with UnAuthorized and no database call.</summary>
        /// <param name="userId">The non-positive user.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(NoUsers))]
        public async Task GetDeliveryReportAsync_NoUser_IsUnauthorizedWithoutACall(int userId)
        {
            var result = await Service(new UserContextData { UserId = userId, ParishId = 12 }).GetDeliveryReportAsync(new StoreDeliveryReportQueryDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Empty(_repository.Calls);
        }

        /// <summary>A failing repository answers InternalServerError with the standard text and logs the failure.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetDeliveryReportAsync_RepositoryThrows_Answer500AndLog()
        {
            _repository.Throws = true;

            var result = await Service().GetDeliveryReportAsync(new StoreDeliveryReportQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Single(_logger.Entries, entry => entry.Level == LogLevel.Error);
        }
    }
}
