namespace CatholicConnect.Parish.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of IStoreDeliveryRepository: every read answers a configured result and every write a configured outcome; it records the calls and the arguments and can throw
    /// on every call.
    /// </summary>
    public sealed class FakeStoreDeliveryRepository: IStoreDeliveryRepository
    {
        /// <summary>Gets or sets the page answered by GetZonesAsync.</summary>
        public PagedResult<StoreDeliveryZoneRowResult> ZonePage { get; set; } = new() { Items = [new StoreDeliveryZoneRowResult { ZoneId = 3, Name = "Local", ZipPrefixes = "770,771", Fee = 5m, IsActive = true, OpenOrders = 1 }], TotalCount = 1, PageNumber = 1, PageSize = 10 };

        /// <summary>Gets or sets the zone answered by GetZoneAsync, or null for a zone the parish does not have.</summary>
        public StoreDeliveryZoneResult? Zone { get; set; } = new() { ZoneId = 3, Name = "Local", ZipPrefixes = "770,771", Fee = 5m, IsActive = true };

        /// <summary>Gets or sets the queue answered by GetDeliveriesAsync.</summary>
        public StoreDeliveryQueueResult Queue { get; set; } = new() { Items = [new StoreDeliveryRowResult { OrderId = 7, OrderNumber = "O-000007", Status = 3, StatusName = "Packed", RecipientName = "Test Recipient", City = "Houston", Zip = "77001" }], TotalCount = 1, PageNumber = 1, PageSize = 10, Cards = new StoreDeliveryCardsResult { PackedCount = 1, OpenCount = 1 } };

        /// <summary>Gets or sets the delivery answered by GetDeliveryAsync, or null when it is not a delivery order of the parish.</summary>
        public StoreDeliveryDetailResult? Delivery { get; set; } = new() { Header = new StoreDeliveryHeaderResult { OrderId = 7, OrderNumber = "O-000007", Status = 3, RecipientName = "Test Recipient", City = "Houston", Zip = "77001" } };

        /// <summary>Gets or sets the report answered by GetReportAsync.</summary>
        public StoreDeliveryReportResult Report { get; set; } = new() { Totals = new StoreDeliveryReportTotalsResult { OrdersCount = 4, DeliveredCount = 2, DeliveredAmount = 40m, DeliveryFeeAmount = 10m }, Zones = [new StoreDeliveryReportZoneResult { ZoneId = 3, ZoneName = "Local", OrdersCount = 4, DeliveredCount = 2 }], Carriers = [new StoreDeliveryReportCarrierResult { Carrier = "Post", ShippedCount = 3, DeliveredCount = 2 }] };

        /// <summary>Gets or sets the outcome answered by SaveZoneAsync and DeleteZoneAsync.</summary>
        public StoreDeliveryZoneOutcomeResult ZoneOutcome { get; set; } = new() { Result = (int)StoreSaveStatus.Done, ZoneId = 3 };

        /// <summary>Gets or sets the outcome answered by PackAsync, ShipAsync, OutForDeliveryAsync and FailedAsync.</summary>
        public StoreDeliveryStepOutcomeResult StepOutcome { get; set; } = new() { Result = (int)StoreSaveStatus.Done, OrderId = 7, OrderNumber = "O-000007", MemberId = 4, MemberUserId = 40, Status = 3 };

        /// <summary>Gets or sets the outcome answered by DeliveredAsync.</summary>
        public StoreDeliveryDeliveredOutcomeResult DeliveredOutcome { get; set; } = new() { Result = (int)StoreSaveStatus.Done, OrderId = 7, SaleId = 9, ReceiptNumber = "R-000009", Total = 26.65m, ChangeDue = 0m, MemberId = 4, MemberUserId = 40, OrderNumber = "O-000007", Status = 9 };

        /// <summary>Gets or sets the outcome answered by ReturnAsync.</summary>
        public StoreDeliveryReturnOutcomeResult ReturnOutcome { get; set; } = new() { Result = (int)StoreSaveStatus.Done, OrderId = 7, OrderNumber = "O-000007", Status = 11, RestockedUnits = 2 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Records a call, throws when asked to, and keeps the argument.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="argument">The argument received.</param>
        public void Record(string name, object? argument)
        {
            Calls.Add(name);
            ReceivedArgument = argument;
            if (Throws)
            {
                throw new InvalidOperationException("database down");
            }
        }

        /// <summary>Records GetZonesAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<StoreDeliveryZoneRowResult>> GetZonesAsync(StoreDeliveryZoneQueryDTO query)
        {
            Record(nameof(GetZonesAsync), query);
            return Task.FromResult(ZonePage);
        }

        /// <summary>Records GetZoneAsync.</summary>
        /// <param name="input">The zone identifier.</param>
        /// <returns>The configured zone.</returns>
        public Task<StoreDeliveryZoneResult?> GetZoneAsync(StoreDeliveryZoneIdDTO input)
        {
            Record(nameof(GetZoneAsync), input);
            return Task.FromResult(Zone);
        }

        /// <summary>Records GetDeliveriesAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured queue.</returns>
        public Task<StoreDeliveryQueueResult> GetDeliveriesAsync(StoreDeliveryQueryDTO query)
        {
            Record(nameof(GetDeliveriesAsync), query);
            return Task.FromResult(Queue);
        }

        /// <summary>Records GetDeliveryAsync.</summary>
        /// <param name="input">The order identifier.</param>
        /// <returns>The configured delivery.</returns>
        public Task<StoreDeliveryDetailResult?> GetDeliveryAsync(StoreOrderIdDTO input)
        {
            Record(nameof(GetDeliveryAsync), input);
            return Task.FromResult(Delivery);
        }

        /// <summary>Records GetReportAsync.</summary>
        /// <param name="query">The days.</param>
        /// <returns>The configured report.</returns>
        public Task<StoreDeliveryReportResult> GetReportAsync(StoreDeliveryReportQueryDTO query)
        {
            Record(nameof(GetReportAsync), query);
            return Task.FromResult(Report);
        }

        /// <summary>Records SaveZoneAsync.</summary>
        /// <param name="input">The zone.</param>
        /// <returns>The configured outcome.</returns>
        public Task<StoreDeliveryZoneOutcomeResult> SaveZoneAsync(StoreDeliveryZoneSaveDTO input)
        {
            Record(nameof(SaveZoneAsync), input);
            return Task.FromResult(ZoneOutcome);
        }

        /// <summary>Records PackAsync.</summary>
        /// <param name="input">The step.</param>
        /// <returns>The configured outcome.</returns>
        public Task<StoreDeliveryStepOutcomeResult> PackAsync(StoreDeliveryStepDTO input)
        {
            Record(nameof(PackAsync), input);
            return Task.FromResult(StepOutcome);
        }

        /// <summary>Records ShipAsync.</summary>
        /// <param name="input">The shipment.</param>
        /// <returns>The configured outcome.</returns>
        public Task<StoreDeliveryStepOutcomeResult> ShipAsync(StoreDeliveryShipDTO input)
        {
            Record(nameof(ShipAsync), input);
            return Task.FromResult(StepOutcome);
        }

        /// <summary>Records OutForDeliveryAsync.</summary>
        /// <param name="input">The step.</param>
        /// <returns>The configured outcome.</returns>
        public Task<StoreDeliveryStepOutcomeResult> OutForDeliveryAsync(StoreDeliveryStepDTO input)
        {
            Record(nameof(OutForDeliveryAsync), input);
            return Task.FromResult(StepOutcome);
        }

        /// <summary>Records DeliveredAsync.</summary>
        /// <param name="input">The hand-over.</param>
        /// <returns>The configured outcome.</returns>
        public Task<StoreDeliveryDeliveredOutcomeResult> DeliveredAsync(StoreDeliveryDeliveredDTO input)
        {
            Record(nameof(DeliveredAsync), input);
            return Task.FromResult(DeliveredOutcome);
        }

        /// <summary>Records FailedAsync.</summary>
        /// <param name="input">The failure.</param>
        /// <returns>The configured outcome.</returns>
        public Task<StoreDeliveryStepOutcomeResult> FailedAsync(StoreDeliveryFailedDTO input)
        {
            Record(nameof(FailedAsync), input);
            return Task.FromResult(StepOutcome);
        }

        /// <summary>Records ReturnAsync.</summary>
        /// <param name="input">The return.</param>
        /// <returns>The configured outcome.</returns>
        public Task<StoreDeliveryReturnOutcomeResult> ReturnAsync(StoreDeliveryReturnDTO input)
        {
            Record(nameof(ReturnAsync), input);
            return Task.FromResult(ReturnOutcome);
        }

        /// <summary>Records DeleteZoneAsync.</summary>
        /// <param name="input">The zone identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<StoreDeliveryZoneOutcomeResult> DeleteZoneAsync(StoreDeliveryZoneIdDTO input)
        {
            Record(nameof(DeleteZoneAsync), input);
            return Task.FromResult(ZoneOutcome);
        }
    }
}
