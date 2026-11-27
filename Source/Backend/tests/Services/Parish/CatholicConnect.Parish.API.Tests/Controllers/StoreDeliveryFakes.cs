namespace CatholicConnect.Parish.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of IStoreDeliveryService: every method answers with the same configured ResultArgs and records its name and its argument.
    /// </summary>
    public sealed class FakeStoreDeliveryService: IStoreDeliveryService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received, or null for the methods that take none.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Records a call and returns the configured answer.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="argument">The argument received.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> Record(string name, object? argument)
        {
            Calls.Add(name);
            LastArgument = argument;
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetDeliveryZonesAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetDeliveryZonesAsync(StoreDeliveryZoneQueryDTO query)
        {
            return Record(nameof(GetDeliveryZonesAsync), query);
        }

        /// <summary>Records GetDeliveryZoneAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetDeliveryZoneAsync(StoreDeliveryZoneIdDTO input)
        {
            return Record(nameof(GetDeliveryZoneAsync), input);
        }

        /// <summary>Records GetDeliveriesAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetDeliveriesAsync(StoreDeliveryQueryDTO query)
        {
            return Record(nameof(GetDeliveriesAsync), query);
        }

        /// <summary>Records GetDeliveryAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetDeliveryAsync(StoreOrderIdDTO input)
        {
            return Record(nameof(GetDeliveryAsync), input);
        }

        /// <summary>Records GetDeliveryReportAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetDeliveryReportAsync(StoreDeliveryReportQueryDTO query)
        {
            return Record(nameof(GetDeliveryReportAsync), query);
        }

        /// <summary>Records SaveDeliveryZoneAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveDeliveryZoneAsync(StoreDeliveryZoneSaveDTO input)
        {
            return Record(nameof(SaveDeliveryZoneAsync), input);
        }

        /// <summary>Records PackDeliveryAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> PackDeliveryAsync(StoreDeliveryStepDTO input)
        {
            return Record(nameof(PackDeliveryAsync), input);
        }

        /// <summary>Records ShipDeliveryAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ShipDeliveryAsync(StoreDeliveryShipDTO input)
        {
            return Record(nameof(ShipDeliveryAsync), input);
        }

        /// <summary>Records MarkOutForDeliveryAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> MarkOutForDeliveryAsync(StoreDeliveryStepDTO input)
        {
            return Record(nameof(MarkOutForDeliveryAsync), input);
        }

        /// <summary>Records MarkDeliveredAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> MarkDeliveredAsync(StoreDeliveryDeliveredDTO input)
        {
            return Record(nameof(MarkDeliveredAsync), input);
        }

        /// <summary>Records MarkDeliveryFailedAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> MarkDeliveryFailedAsync(StoreDeliveryFailedDTO input)
        {
            return Record(nameof(MarkDeliveryFailedAsync), input);
        }

        /// <summary>Records ReturnDeliveryToParishAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ReturnDeliveryToParishAsync(StoreDeliveryReturnDTO input)
        {
            return Record(nameof(ReturnDeliveryToParishAsync), input);
        }

        /// <summary>Records DeleteDeliveryZoneAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteDeliveryZoneAsync(StoreDeliveryZoneIdDTO input)
        {
            return Record(nameof(DeleteDeliveryZoneAsync), input);
        }
    }
}
